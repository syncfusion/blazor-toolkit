using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        private IJSObjectReference? _module;
        private IJSInProcessObjectReference? _inProcessModule;
        private DotNetObjectReference<SfBreadcrumb>? _selfReference;

        private bool HasModule => _module is not null || _inProcessModule is not null;

        #region Overflow lifecycle

        /// <summary>
        /// Serializes open and close requests: while one runs, a later request waits and only the latest waiting request
        /// runs after it (Spec TBC-OVF-017).
        /// </summary>
        private async Task RequestAsync(bool open, BreadcrumbOverflowCloseReason reason, FocusIntent focus)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            int ticket = ++_requestTicket;
            while (_running is { IsCompleted: false } running)
            {
                // WhenAny never throws: the request that failed reports its own exception to its own caller.
                _ = await Task.WhenAny(running).ConfigureAwait(true);
                if (ticket != _requestTicket || IsDisposed)
                {
                    return;
                }
            }
            Task run = RunAsync(open, reason, focus);
            _running = run;
            await run.ConfigureAwait(true);
        }

        private async Task RunAsync(bool open, BreadcrumbOverflowCloseReason reason, FocusIntent focus)
        {
            // Requests for the current state, unsupported modes or no hidden items are no-ops (TBC-OVF-016).
            if (open == _open || (open && !CanOpen))
            {
                return;
            }
            if (!open)
            {
                _ = await CloseCoreAsync(reason, cancellable: true, focus).ConfigureAwait(true);
                return;
            }

            BreadcrumbOverflowOpeningEventArgs opening = new();
            await OverflowOpening.InvokeAsync(opening).ConfigureAwait(true);
            if (opening.Cancel || IsDisposed)
            {
                return;
            }
            _open = true;
            _menuFocusPosition = focus == FocusIntent.LastMenuItem ? LastEnabledPosition() : FirstEnabledPosition();
            _pendingFocus = focus;
            RequestRender();
            await OverflowOpenChanged.InvokeAsync(true).ConfigureAwait(true);
            // OverflowOpened follows OverflowOpenChanged and a completed render (TBC-OVF-014), so it is queued only now.
            if (_open && !IsDisposed)
            {
                _pendingOpened = true;
                RequestRender();
            }
        }

        /// <returns><see langword="true"/> when the overflow closed.</returns>
        private async Task<bool> CloseCoreAsync(BreadcrumbOverflowCloseReason reason, bool cancellable, FocusIntent focus)
        {
            BreadcrumbOverflowClosingEventArgs closing = new() { Reason = reason };
            await OverflowClosing.InvokeAsync(closing).ConfigureAwait(true);
            if ((cancellable && closing.Cancel) || IsDisposed)
            {
                return false;
            }
            _open = false;
            _pendingOpened = false;
            _pendingFocus = focus == FocusIntent.Trigger && _mode == BreadcrumbOverflowMode.Collapsed
                ? FocusIntent.Trigger
                : focus == FocusIntent.PreviousVisibleInteractive
                    ? FocusIntent.PreviousVisibleInteractive
                    : FocusIntent.None;
            _focusInOverflow = false;
            RequestRender();
            if (focus == FocusIntent.Trigger && _mode != BreadcrumbOverflowMode.Collapsed)
            {
                await FocusByIdAsync(TriggerId).ConfigureAwait(true);
            }
            await OverflowOpenChanged.InvokeAsync(false).ConfigureAwait(true);
            await OverflowClosed.InvokeAsync(new BreadcrumbOverflowClosedEventArgs { Reason = reason }).ConfigureAwait(true);
            return true;
        }

        /// <summary>
        /// Closes an open overflow that the new items, mode or disabled state no longer allow (TBC-PREC-008, TBC-NAV-008).
        /// These closes are not cancellable: the surface they would keep open no longer exists.
        /// </summary>
        private async Task ReconcileOpenStateAsync(bool identityChanged, bool modeChanged, bool becameDisabled)
        {
            if (!_open)
            {
                return;
            }
            bool focusInside = _focusInOverflow;
            if (becameDisabled)
            {
                _ = await CloseCoreAsync(BreadcrumbOverflowCloseReason.Programmatic, cancellable: false, focusInside ? FocusIntent.Trigger : FocusIntent.None).ConfigureAwait(true);
                return;
            }
            bool collapsedIdentity = _mode == BreadcrumbOverflowMode.Collapsed && identityChanged;
            if (modeChanged || collapsedIdentity || !_layout.HasHidden)
            {
                bool closed = await CloseCoreAsync(BreadcrumbOverflowCloseReason.Programmatic, cancellable: false, FocusIntent.None).ConfigureAwait(true);
                if (closed && focusInside && _interactive)
                {
                    await InvokeModuleAsync("focusFirst", _rootElement).ConfigureAwait(true);
                }
            }
        }

        /// <summary>
        /// Applies a parent change of <see cref="OverflowOpen"/> without the cancellable callbacks, raising only the
        /// notification (TBC-OVF-014, TBC-OVF-016).
        /// </summary>
        private async Task SyncOverflowParameterAsync()
        {
            if (OverflowOpen == _lastOverflowOpen)
            {
                return;
            }
            _lastOverflowOpen = OverflowOpen;
            if (OverflowOpen && !_open && CanOpen)
            {
                _open = true;
                _menuFocusPosition = FirstEnabledPosition();
                _pendingOpened = true;
            }
            else if (!OverflowOpen && _open)
            {
                _open = false;
                _pendingOpened = false;
                await OverflowClosed.InvokeAsync(new BreadcrumbOverflowClosedEventArgs { Reason = BreadcrumbOverflowCloseReason.Programmatic }).ConfigureAwait(true);
            }
        }

        #endregion

        #region SfPopup integration

        /// <summary>
        /// Routes an SfPopup dismissal through the cancellable Breadcrumb lifecycle. A cancel keeps both the Breadcrumb
        /// state and the popup open (TBC-OVF-021).
        /// </summary>
        private async Task OnPopupClosingAsync(PopupClosingEventArgs e)
        {
            if (!_open)
            {
                return;
            }
            BreadcrumbOverflowCloseReason reason = e.Reason == PopupCloseReason.OutsideClick
                ? BreadcrumbOverflowCloseReason.OutsideClick
                : BreadcrumbOverflowCloseReason.Programmatic;
            // Outside dismissal never moves focus.
            bool closed = await CloseCoreAsync(reason, cancellable: true, FocusIntent.None).ConfigureAwait(true);
            e.Cancel = !closed;
        }

        private async Task OnPopupOpenedAsync(PopupOpenedEventArgs e)
        {
            if (_pendingFocus is FocusIntent.FirstMenuItem or FocusIntent.LastMenuItem)
            {
                _pendingFocus = FocusIntent.None;
                await FocusMenuItemAsync().ConfigureAwait(true);
            }
        }

        #endregion

        #region Measurement and scrolling

        /// <exclude />
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties, typeof(BreadcrumbMeasurement))]
        internal override async Task OnAfterScriptRenderedAsync()
        {
            await base.OnAfterScriptRenderedAsync().ConfigureAwait(true);
            if (IsDisposed)
            {
                return;
            }
            JsModuleReference reference = await ImportModuleAsync(ModulePath, _module, _inProcessModule).ConfigureAwait(true);
            _module = reference.AsyncRef;
            _inProcessModule = reference.InProcessRef;
            _selfReference ??= DotNetObjectReference.Create(this);
            // One observer per instance (TBC-OVF-030, TBC-PERF-004).
            await InvokeModuleAsync("init", _rootElement, _selfReference).ConfigureAwait(true);

            _interactive = true;
            _needsMeasure = true;
            RequestRender();
        }

        private async Task<BreadcrumbMeasurement?> MeasureAsync()
        {
            return HasModule
                ? await InvokeAsync<BreadcrumbMeasurement>(_module!, _inProcessModule!, "measure", _rootElement).ConfigureAwait(true)
                : null;
        }

        /// <summary>
        /// Called by the root ResizeObserver, at most once per animation frame, and only when the available width changed.
        /// </summary>
        /// <returns>A task that completes when the new measurement has been applied.</returns>
        /// <exclude />
        [JSInvokable]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Task OnResizedAsync()
        {
            return IsDisposed ? Task.CompletedTask : InvokeAsync(async () =>
            {
                BreadcrumbMeasurement? measurement = await MeasureAsync().ConfigureAwait(true);
                if (measurement is not null && !IsDisposed)
                {
                    await ApplyMeasurementAsync(measurement).ConfigureAwait(true);
                }
            });
        }

        internal async Task ApplyMeasurementAsync(BreadcrumbMeasurement measurement)
        {
            bool overflowingChanged = measurement.Overflowing != _scrollOverflowing;
            _scrollOverflowing = measurement.Overflowing;
            _measurement = measurement;
            BreadcrumbLayout previous = _layout;
            ComputeLayout();
            bool layoutChanged = !previous.Visible.SequenceEqual(_layout.Visible) || !previous.Hidden.SequenceEqual(_layout.Hidden) || previous.Control != _layout.Control;
            if (layoutChanged)
            {
                await ReconcileOpenStateAsync(identityChanged: false, modeChanged: false, becameDisabled: false).ConfigureAwait(true);
            }
            if (layoutChanged || overflowingChanged)
            {
                // A pass that leaves the visible set unchanged does not render (TBC-PERF-002).
                RequestRender();
            }
        }

        private async Task OnScrollKeyDownAsync(KeyboardEventArgs e)
        {
            if (_scrollOverflowing && e.Key is "ArrowLeft" or "ArrowRight")
            {
                await InvokeModuleAsync("scrollBy", _scrollElement, e.Key).ConfigureAwait(true);
            }
        }

        private Task InvokeModuleAsync(string identifier, params object?[] args)
        {
            return HasModule ? InvokeVoidAsync(_module, _inProcessModule, identifier, args) : Task.CompletedTask;
        }

        #endregion
    }
}
