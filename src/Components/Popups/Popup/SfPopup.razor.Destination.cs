using Microsoft.AspNetCore.Components.Rendering;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Destination Fields

        /// <exclude />
        /// <summary>Whether the surface subtree exists, open or hidden (Spec §5.2).</summary>
        private bool _mounted;

        /// <exclude />
        /// <summary>The content lifetime in effect; a <see cref="ContentMode"/> change takes effect at the next open or close.</summary>
        private PopupContentMode _activeContentMode;

        /// <exclude />
        /// <summary>Whether the popup has raised <see cref="Opened"/> at least once, which mounts a <see cref="PopupContentMode.Lazy"/> subtree for good.</summary>
        private bool _everOpened;

        /// <exclude />
        /// <summary>The host rendering the surface, or <see langword="null"/> inline.</summary>
        private SfPopupHost? _host;

        /// <exclude />
        /// <summary>The outcome of the last destination lookup; anything but Found renders no surface, except the static body fallback.</summary>
        private PopupService.HostLookup _destination = PopupService.HostLookup.Found;

        /// <exclude />
        private bool _renderInline;

        /// <exclude />
        private bool _renderAtHost;

        /// <exclude />
        private bool _hostSubscribed;

        /// <exclude />
        /// <summary>Whether the destination was checked after an interactive render, which fixes it for this open.</summary>
        private bool _destinationConfirmed;

        /// <exclude />
        /// <summary>Set by the first interactive OnAfterRenderAsync; the only signal on .NET 8, which has no RendererInfo.</summary>
        private bool _interactive;

        #endregion

        #region Destination Methods

        /// <exclude />
        /// <summary>Whether this render is static (Static SSR or prerender): no script, no positioning, no events (R16.7).</summary>
        private bool IsStatic => IsStaticRender();

        /// <exclude />
        private bool IsStaticRender()
        {
#if NET9_0_OR_GREATER
            if (RendererInfo.IsInteractive)
            {
                return false;
            }
#endif
            return !_interactive;
        }

        /// <exclude />
        /// <summary>Renders the internal <see cref="PopupPortal"/> that hands <see cref="Surface"/> to <see cref="_host"/>.</summary>
        private void RenderPortal(RenderTreeBuilder builder)
        {
            builder.OpenComponent<PopupPortal>(0);
            builder.AddComponentParameter(1, nameof(PopupPortal.Host), _host);
            builder.AddComponentParameter(2, nameof(PopupPortal.Owner), this);
            builder.AddComponentParameter(3, nameof(PopupPortal.Surface), Surface);
            builder.CloseComponent();
        }

        /// <exclude />
        /// <summary>
        /// Resolves <see cref="RenderMode"/> and <see cref="HostId"/> for one open lifetime (Spec §5.1). The result is
        /// kept until the popup closes, so a change while open applies on the next open.
        /// </summary>
        private void ResolveDestination()
        {
            _destinationConfirmed = false;
            PopupRenderMode mode = DefinedOrLogged(RenderMode, PopupRenderMode.Inline);
            _destination = mode switch
            {
                PopupRenderMode.Inline => PopupService.HostLookup.Found,
                PopupRenderMode.DocumentBody => PopupService.FindHost(body: true, null, out _host),
                PopupRenderMode.Host => PopupService.FindHost(body: false, HostId, out _host),
                _ => PopupService.HostLookup.Found,
            };
            if (mode == PopupRenderMode.Inline)
            {
                _host = null;
            }
        }

        /// <exclude />
        /// <summary>Mounts the surface for an open, at the destination resolved for it.</summary>
        private void MountForOpen()
        {
            _activeContentMode = DefinedOrLogged(ContentMode, PopupContentMode.DestroyOnClose);
            ResolveDestination();
            _mounted = true;
        }

        /// <exclude />
        /// <summary>Applies the content lifetime after a close or a rolled-back open.</summary>
        private void UnmountForClose()
        {
            _activeContentMode = DefinedOrLogged(ContentMode, PopupContentMode.DestroyOnClose);
            _mounted = _activeContentMode switch
            {
                PopupContentMode.KeepMounted => _mounted,
                PopupContentMode.Lazy => _mounted && _everOpened,
                PopupContentMode.DestroyOnClose => false,
                _ => false,
            };
        }

        /// <exclude />
        /// <summary>The initial mount: an open popup, or a closed <see cref="PopupContentMode.KeepMounted"/> one.</summary>
        private void MountInitial()
        {
            _activeContentMode = DefinedOrLogged(ContentMode, PopupContentMode.DestroyOnClose);
            if (_isOpen || _activeContentMode == PopupContentMode.KeepMounted)
            {
                ResolveDestination();
                _mounted = true;
            }
        }

        /// <exclude />
        /// <summary>Decides where the surface renders this pass.</summary>
        private void BuildDestinationState()
        {
            bool found = _destination == PopupService.HostLookup.Found;

            // Static SSR without a body host renders the visible content where it is declared (R16.7).
            bool staticBodyFallback = IsStatic && !found && RenderMode == PopupRenderMode.DocumentBody;
            _renderAtHost = _mounted && found && _host is not null;
            _renderInline = _mounted && ((found && _host is null) || staticBodyFallback);
        }

        /// <exclude />
        /// <summary>A host registered: a mounted popup that is still waiting for its destination resolves it again.</summary>
        private void OnHostRegistered()
        {
            // A Found destination is provisional until the render after the open: a host registered later in the same
            // render can still make it ambiguous.
            if (!_mounted || (_destinationConfirmed && _destination == PopupService.HostLookup.Found) || IsDisposed)
            {
                return;
            }

            ResolveDestination();
            BuildRenderState();
            StateHasChanged();
        }

        /// <exclude />
        /// <summary>
        /// Called by a disposing host. The popup force-closes (no <see cref="Closing"/>, <c>Closed(Programmatic)</c>,
        /// Spec §7.2) and its subtree is removed; the next open resolves the destination again.
        /// </summary>
        internal void OnHostRemoved(SfPopupHost host)
        {
            if (host != _host || IsDisposed)
            {
                return;
            }

            _host = null;
            _destination = PopupService.HostLookup.Missing;
            _mounted = false;
            if (_isOpen)
            {
                _ = ForceCloseAsync(PopupCloseReason.Programmatic);
                return;
            }

            BuildRenderState();
            StateHasChanged();
        }

        /// <exclude />
        /// <summary>
        /// After an interactive render, an open popup whose destination is missing, ambiguous or without a host id rolls
        /// the open back with 7102, 7103 or 7107 (Spec §5.1, D11). It never falls back to another destination.
        /// </summary>
        private async Task<bool> FailDestinationAsync()
        {
            if (_mounted)
            {
                _destinationConfirmed = true;
            }

            if (!_isOpen || _destination == PopupService.HostLookup.Found)
            {
                return false;
            }

            PopupLog.Id id = _destination switch
            {
                PopupService.HostLookup.Duplicate => PopupLog.Id.HostDuplicate,
                PopupService.HostLookup.IdRequired => PopupLog.Id.HostIdRequired,
                PopupService.HostLookup.Missing => PopupLog.Id.HostMissing,
                PopupService.HostLookup.Found => PopupLog.Id.HostMissing,
                _ => PopupLog.Id.HostMissing,
            };
            PopupLog.Write(Logger, id, _resolvedId, Anchor, RenderMode);
            await RollBackOpenAsync().ConfigureAwait(true);
            return true;
        }

        #endregion
    }
}
