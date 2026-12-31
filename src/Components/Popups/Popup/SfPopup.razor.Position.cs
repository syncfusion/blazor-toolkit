using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Positioning

        /// <exclude />
        private ElementReference _rootElement;

        /// <exclude />
        private DotNetObjectReference<PopupInterop>? _interop;

        /// <exclude />
        /// <summary>Whether popup.js holds observers for this popup.</summary>
        private bool _attached;

        /// <exclude />
        /// <summary>Whether the first position of the current open has been written.</summary>
        private bool _positioned;

        /// <exclude />
        private bool _focusResetPending;

        /// <exclude />
        private bool _focusAfterRenderPending;

        /// <exclude />
        /// <summary>The last request sent, so a render with unchanged geometry inputs sends nothing.</summary>
        private string? _lastRequest;

        /// <exclude />
        private bool _selectorRetried;

        /// <exclude />
        /// <summary>
        /// Set when an open commits while popup.js still holds the previous open, because a close and the reopen fell
        /// between two after-render passes; the next pass detaches first, so the new surface is attached and positioned.
        /// </summary>
        private bool _reattach;

        /// <exclude />
        /// <summary>Whether <see cref="OnLocationChanged"/> is subscribed; a never-rendered instance has no injected services.</summary>
        private bool _navigationSubscribed;

        /// <exclude />
        private bool _anchorLostLogged;

        /// <exclude />
        private PopupPlacement? _reportedRequested;

        /// <exclude />
        private PopupPlacement? _reportedResolved;

        /// <exclude />
        /// <summary>The newest engine placement sequence seen, from a position result or a frame report.</summary>
        private int _placementSequence;

        /// <exclude />
        /// <summary>Whether an open surface still waits for its first position (Spec §8.1, first frame).</summary>
        private bool AwaitingPosition => _isOpen && !_positioned && !IsStatic;

        /// <exclude />
        /// <summary>
        /// Runs one positioning pass when the popup is open and a geometry input changed, or detaches the engine after a
        /// close. Placement and collision are computed by popup.js; this method sends the request and applies the result.
        /// </summary>
        private async Task SyncPositionAsync()
        {
            if (!_isOpen)
            {
                bool restoreFocus = _finalReason is not PopupCloseReason.ParentClosed and not PopupCloseReason.Navigation;
                await DetachAsync(restoreFocus).ConfigureAwait(true);
                return;
            }

            if (_reattach)
            {
                _reattach = false;
                await DetachAsync().ConfigureAwait(true);
            }

            if (!PopupGeometry.IsValid(Anchor))
            {
                await FailAsync("invalidRectangle").ConfigureAwait(true);
                return;
            }

            string request = BuildPositionRequest();

            // The anchor element is passed beside the JSON, so its identity is part of the change check.
            string requestKey = Anchor?.Element?.Id + "|" + request;
            if (requestKey == _lastRequest && !_focusResetPending)
            {
                return;
            }

            _lastRequest = requestKey;
            if (_popupJsModule is null && _popupInProcessModule is null)
            {
                await LoadPopupScriptAsync().ConfigureAwait(true);
            }

            if (!_attached)
            {
                _interop ??= DotNetObjectReference.Create(new PopupInterop(this));
                await InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "attach", _resolvedId, _rootElement, _interop).ConfigureAwait(true);
                _attached = true;
            }

            if (_focusResetPending)
            {
                await InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "beginOpen", _resolvedId).ConfigureAwait(true);
                _focusResetPending = false;
            }

            // A null anchor element reaches popup.js as null; only Element anchors carry one.
            object anchorElement = Anchor?.Element!;
            string? json = await InvokeAsync<string>(_popupJsModule!, _popupInProcessModule!, "position", _resolvedId, anchorElement, request, PrepareShowMotion()!).ConfigureAwait(true);
            PopupPositionResult? result = string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize(json, PopupInteropJsonContext.Default.PopupPositionResult);

            if (result?.Status == "ok" && TryParseResolved(result.Placement, out PopupPlacement resolved))
            {
                _placementSequence = Math.Max(_placementSequence, result.Sequence);
                await OnPositionedAsync(resolved).ConfigureAwait(true);
                return;
            }

            await FailAsync(result?.Status).ConfigureAwait(true);
        }

        /// <exclude />
        private static bool TryParseResolved(string? value, out PopupPlacement placement)
        {
            return Enum.TryParse(value, ignoreCase: false, out placement)
                && Enum.IsDefined(placement)
                && placement != PopupPlacement.Auto;
        }

        /// <exclude />
        private async Task OnPositionedAsync(PopupPlacement resolved)
        {
            _focusAfterRenderPending = true;
            if (!_positioned)
            {
                _positioned = true;
                BuildRenderState();
                StateHasChanged();
            }

            await ReportPlacementAsync(resolved).ConfigureAwait(true);
        }

        /// <exclude />
        /// <summary>
        /// Raises <see cref="PositionChanged"/> after the first successful pass and whenever the requested or resolved
        /// placement changes. Pixel-only movement raises nothing (Spec §8).
        /// </summary>
        private async Task ReportPlacementAsync(PopupPlacement resolved)
        {
            PopupPlacement requested = Placement;
            if (_reportedResolved == resolved && _reportedRequested == requested)
            {
                return;
            }

            _reportedRequested = requested;
            _reportedResolved = resolved;
            await PositionChanged.InvokeAsync(new PopupPositionChangedEventArgs
            {
                RequestedPlacement = requested,
                ResolvedPlacement = resolved,
            }).ConfigureAwait(true);
        }

        /// <exclude />
        /// <summary>
        /// Handles a failed pass. Before the first position the open is rolled back: the surface closes, no
        /// <see cref="Opened"/> is raised and a bound <see cref="VisibleChanged"/> receives <see langword="false"/> once.
        /// After it, the popup keeps its last position. A selector with no match, or a disconnected element anchor, is retried once after the next render.
        /// </summary>
        private async Task FailAsync(string? status)
        {
            if (status is "hidden")
            {
                if (!_positioned)
                {
                    _positioned = true;
                    BuildRenderState();
                    StateHasChanged();
                }
                return;
            }

            if (_positioned)
            {
                if (status == "anchorNotFound")
                {
                    await HandleAnchorLostAsync().ConfigureAwait(true);
                }
                else
                {
                    PopupLog.Write(Logger, PopupLog.Id.PositionFailed, _resolvedId, Anchor, RenderMode);
                }

                return;
            }

            // A selector that matches nothing yet, or an element reference not yet connected, is deferred to the next
            // render once (PU-ANC-020).
            if (status == "anchorNotFound" && Anchor?.Kind is PopupAnchorKind.Selector or PopupAnchorKind.Element && !_selectorRetried)
            {
                _selectorRetried = true;
                _lastRequest = null;
                StateHasChanged();
                return;
            }

            PopupLog.Write(Logger, DiagnosticFor(status), _resolvedId, Anchor, RenderMode);
            await RollBackOpenAsync().ConfigureAwait(true);
        }

        /// <exclude />
        /// <summary>
        /// Rolls back a failed open: the popup closes without <see cref="Opened"/> or <see cref="Closed"/>, and a bound
        /// <see cref="VisibleChanged"/> receives <see langword="false"/> once (D11, D12).
        /// </summary>
        private async Task RollBackOpenAsync()
        {
            await DetachAsync().ConfigureAwait(true);
            _isOpen = false;
            _finalEventPending = false;
            UnmountForClose();
            BuildRenderState();
            StateHasChanged();
            if (VisibleChanged.HasDelegate && _lastParentVisible)
            {
                await VisibleChanged.InvokeAsync(false).ConfigureAwait(true);
            }
        }

        /// <exclude />
        private static PopupLog.Id DiagnosticFor(string? status)
        {
            return status switch
            {
                "anchorNotFound" => PopupLog.Id.AnchorNotFound,
                "anchorAmbiguous" => PopupLog.Id.AnchorAmbiguous,
                "invalidSelector" => PopupLog.Id.InvalidSelector,
                "invalidRectangle" => PopupLog.Id.InvalidRectangle,
                _ => PopupLog.Id.PositionFailed,
            };
        }

        /// <exclude />
        private async Task DetachAsync(bool restoreFocus = false)
        {
            // Reset before the interop await: a reopen that commits while detach is in flight must start from a clean
            // state, hidden until its own pass places it.
            bool attached = _attached;
            _attached = false;
            _positioned = false;
            _lastRequest = null;
            _selectorRetried = false;
            _anchorLostLogged = false;
            _reportedRequested = null;
            _reportedResolved = null;
            _placementSequence = 0;
            _focusResetPending = false;
            _focusAfterRenderPending = false;
            if (attached)
            {
                _motionStateHeld = false;
                await InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "detach", _resolvedId, restoreFocus).ConfigureAwait(true);
            }
        }

        /// <exclude />
        private string BuildPositionRequest()
        {
            PopupAnchor? anchor = Anchor;
            PopupRectangle? rectangle = anchor?.Rectangle;
            PopupCollision collision = DefinedOrLogged(Collision, PopupCollision.FlipFit);
            PopupPositionRequest request = new()
            {
                AnchorKind = anchor?.Kind ?? PopupAnchorKind.Viewport,
                Selector = anchor?.Selector,
                X = anchor?.ClientX ?? rectangle?.X,
                Y = anchor?.ClientY ?? rectangle?.Y,
                Width = rectangle?.Width,
                Height = rectangle?.Height,
                Placement = ResolveRequestedPlacement(anchor),
                Collision = collision,
                Boundary = DefinedOrLogged(CollisionBoundary, PopupCollisionBoundary.Viewport),
                Distance = Distance,
                OffsetX = OffsetX,
                OffsetY = OffsetY,
                ZIndex = ZIndex,
                WidthMode = DefinedOrLogged(WidthMode, PopupWidthMode.Intrinsic),
                HasWidth = IsSafeSize(Width),
                MaxWidth = IsSafeSize(MaxWidth) ? MaxWidth!.Trim() : null,
                MaxHeight = IsSafeSize(MaxHeight) ? MaxHeight!.Trim() : null,
                Style = _rootStyle,
                ShowBackdrop = ShowBackdrop,
                CloseOnEscape = CloseOnEscape,
                DismissOnOutsideClick = DismissOnOutsideClick,
                ParentId = ParentPopup?._resolvedId,
            };
            return JsonSerializer.Serialize(request, PopupInteropJsonContext.Default.PopupPositionRequest);
        }

        /// <exclude />
        /// <summary><see cref="PopupPlacement.Auto"/> is <see cref="PopupPlacement.BottomStart"/> with an anchor and <see cref="PopupPlacement.Center"/> without one.</summary>
        private PopupPlacement ResolveRequestedPlacement(PopupAnchor? anchor)
        {
            PopupPlacement placement = DefinedOrLogged(Placement, PopupPlacement.Auto);
            return placement != PopupPlacement.Auto
                ? placement
                : anchor is null || anchor.Kind == PopupAnchorKind.Viewport ? PopupPlacement.Center : PopupPlacement.BottomStart;
        }

        /// <exclude />
        private TEnum DefinedOrLogged<TEnum>(TEnum value, TEnum fallback)
            where TEnum : struct, Enum
        {
            TEnum result = PopupGeometry.Defined(value, fallback, out bool fellBack);
            if (fellBack)
            {
                PopupLog.Write(Logger, PopupLog.Id.UnknownEnumValue, _resolvedId, Anchor, RenderMode);
            }

            return result;
        }

        /// <exclude />
        /// <summary>
        /// A frame-pass report can arrive after a synchronous <c>position</c> call that the engine ran later, so a report
        /// whose sequence is not newer than the last one seen is stale and ignored.
        /// </summary>
        internal Task HandleEnginePlacementAsync(string placement, int sequence)
        {
            return InvokeAsync(async () =>
            {
                if (sequence <= _placementSequence)
                {
                    return;
                }

                _placementSequence = sequence;
                if (_isOpen && _positioned && TryParseResolved(placement, out PopupPlacement resolved))
                {
                    await ReportPlacementAsync(resolved).ConfigureAwait(true);
                }
            });
        }

        /// <exclude />
        internal Task HandleAnchorLostAsync()
        {
            if (!_anchorLostLogged)
            {
                _anchorLostLogged = true;
                PopupLog.Write(Logger, PopupLog.Id.AnchorNotFound, _resolvedId, Anchor, RenderMode);
            }

            return Task.CompletedTask;
        }

        /// <exclude />
        internal Task HandleLaterFailureAsync()
        {
            PopupLog.Write(Logger, PopupLog.Id.PositionFailed, _resolvedId, Anchor, RenderMode);
            return Task.CompletedTask;
        }

        /// <exclude />
        private ValueTask SchedulePositionAsync()
        {
            return _attached
                ? new ValueTask(InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "update", _resolvedId))
                : ValueTask.CompletedTask;
        }

        /// <exclude />
        protected override async ValueTask DisposeAsyncCore()
        {
            if (_navigationSubscribed)
            {
                _navigationSubscribed = false;
                Navigation.LocationChanged -= OnLocationChanged;
            }

            if (_hostSubscribed)
            {
                _hostSubscribed = false;
                PopupService.HostRegistered -= OnHostRegistered;
            }

            _generation++;
            _waitingTicket++;
            if (ParentPopup is not null)
            {
                _ = ParentPopup._openChildren.Remove(this);
            }

            _interop?.Value.Dispose();
            if (_attached)
            {
                _attached = false;
                try
                {
                    await InvokeVoidAsync(_popupJsModule, _popupInProcessModule, "detach", _resolvedId, false).ConfigureAwait(true);
                }
                catch (JSDisconnectedException)
                {
                    // The circuit is gone; the browser has already released the listeners.
                }
            }

            _interop?.Dispose();
            _interop = null;
            await base.DisposeAsyncCore().ConfigureAwait(true);
        }

        #endregion
    }
}
