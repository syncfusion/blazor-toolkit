using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfAppBar
    {
        #region LifeCycle Methods

        /// <exclude />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            _overflowPopupVisibleChanged = EventCallback.Factory.Create<bool>(this, HandleOverflowPopupVisibleChangedAsync);
            _overflowPopupOpened = EventCallback.Factory.Create<PopupOpenedEventArgs>(this, HandleOverflowPopupOpenedAsync);
        }

        /// <exclude />
        protected override async Task OnParametersSetAsync()
        {
            if (IsDisposed)
            {
                return;
            }

            await base.OnParametersSetAsync().ConfigureAwait(false);
            _isRtl = SyncfusionService?._options?.EnableRtl ?? false;
            _resolvedId = ResolveId();
            _backLabel = ResolveBackLabel();
            _overflowLabel = ResolveText("AppBar_More", "More actions");
            _overflowMenuLabel = ResolveText("AppBar_Actions", "AppBar actions");
            _overflowItemFallbackLabel = ResolveText("AppBar_Action", "AppBar action");
            _resolvedElevation = ResolveElevation();
            _showBackButton = ShowBack && LeadingContent is null;
            _showTitle = TitleContent is not null || !string.IsNullOrWhiteSpace(Title);
            _showContextual = Contextual && ContextualRegistry.TryGetActive(this, out SfAppBarContextual? _);
            bool scrollEffectsActive = (LiftOnScroll || HideOnScroll)
                && Placement is AppBarPlacement.Sticky or AppBarPlacement.Fixed;
            if (!scrollEffectsActive)
            {
                _scrollLifted = false;
                _scrollHidden = false;
            }
            _labelledBy = ResolveLabelledBy();
            _class = BuildClass();
            _style = BuildStyle();
            _attributes = BuildAttributes();
            WarnParameterConflicts();
        }

        /// <exclude />
        protected override bool ShouldRender()
        {
            // Parameter sets after dispose are no-ops: no render and no script call.
            return !IsDisposed;
        }

        /// <exclude />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(false);

            // After-render runs only interactively. The first render matches the prerendered markup; the next one
            // moves the overflow menu into SfPopup.
            if (_overflowHosted)
            {
                _overflowHostRendered = true;
            }
            else if (!IsDisposed)
            {
                _overflowHosted = true;
                await InvokeAsync(StateHasChanged).ConfigureAwait(false);
            }

            // After-render runs only in an interactive render mode, so a prerendered or static page never registers
            // a contextual host and never shows contextual content.
            if (Contextual && !_registered && !IsDisposed)
            {
                RegistrationSequenceValue = ContextualRegistry.Register(this);
                _registered = true;
                if (RefreshContextual())
                {
                    RequestRender();
                }
            }

            if (firstRender && !_createdInvoked)
            {
                _createdInvoked = true;
                if (Created.HasDelegate)
                {
                    await Created.InvokeAsync(null).ConfigureAwait(false);
                }
            }

            await SyncScriptAsync().ConfigureAwait(false);
            if (Contextual)
            {
                ContextualRegistry.NotifyHostRendered(this);
            }

            await SyncContextualFocusAsync().ConfigureAwait(false);
        }

        /// <exclude />
        protected override async ValueTask DisposeAsyncCore()
        {
            if (_disposedInvoked)
            {
                return;
            }

            _disposedInvoked = true;

            // Destroyed is raised before the listener, the registry entry and the JS references are released.
            if (_createdInvoked && Destroyed.HasDelegate)
            {
                try
                {
                    await Destroyed.InvokeAsync(null).ConfigureAwait(false);
                }
                catch (JSDisconnectedException)
                {
                }
            }

            if (_registered)
            {
                ContextualRegistry.Unregister(this);
                _registered = false;
            }

            await DetachScriptAsync().ConfigureAwait(false);
            if (_interactionsElement is ElementReference element)
            {
                await ReleaseElementAsync(element).ConfigureAwait(false);
                _interactionsElement = null;
            }

            _dotNetRef?.Dispose();
            _dotNetRef = null;
            _overflowInteropRef?.Dispose();
            _overflowInteropRef = null;
            if (_module is not null)
            {
                try
                {
                    await _module.DisposeAsync().ConfigureAwait(false);
                }
                catch (JSDisconnectedException)
                {
                }
                catch (OperationCanceledException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                _module = null;
            }

            await base.DisposeAsyncCore().ConfigureAwait(false);
        }

        #endregion
    }
}
