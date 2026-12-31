using System.Text;
using Microsoft.AspNetCore.Components.Routing;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region LifeCycle Methods

        /// <exclude />
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync().ConfigureAwait(true);
            _generatedId = PopupService.NextId();
            Navigation.LocationChanged += OnLocationChanged;
            _navigationSubscribed = true;
            PopupService.HostRegistered += OnHostRegistered;
            _hostSubscribed = true;
        }

        /// <exclude />
        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync().ConfigureAwait(true);
            bool first = !_parametersApplied;
            _parametersApplied = true;
            ApplyParentVisible();
            if (first)
            {
                MountInitial();
            }

            _resolvedId = string.IsNullOrWhiteSpace(Id) ? _generatedId : Id;
            _rootStyle = BuildStyle();
            BuildRenderState();
        }

        /// <exclude />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
#if NET9_0_OR_GREATER
            // A non-interactive render (static SSR or prerender) makes no script call and raises no event (R3.11).
            if (!RendererInfo.IsInteractive)
            {
                return;
            }
#endif
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
#if !NET9_0_OR_GREATER
            if (!_interactive)
            {
                // The first interactive render on .NET 8 drops the static class and the body fallback.
                _interactive = true;
                if (_mounted)
                {
                    ResolveDestination();
                    BuildRenderState();
                    StateHasChanged();
                }
            }
#else
            _interactive = true;
#endif
            if (await FailDestinationAsync().ConfigureAwait(true))
            {
                return;
            }

            if (await RunHideMotionAsync().ConfigureAwait(true))
            {
                return;
            }

            bool positionedBeforePass = _positioned;
            await SyncPositionAsync().ConfigureAwait(true);
            if (positionedBeforePass && _isOpen && _positioned && _focusAfterRenderPending)
            {
                _focusAfterRenderPending = false;
                await InvokeVoidAsync(
                    _popupJsModule,
                    _popupInProcessModule,
                    "focusInitial",
                    _resolvedId,
                    InitialFocusTarget,
                    InitialFocusBehavior == InitialFocusBehavior.Automatic,
                    ShowBackdrop).ConfigureAwait(true);
            }

            await RaiseFinalEventAsync().ConfigureAwait(true);
        }

        #endregion

        #region Private Methods

        /// <exclude />
        /// <summary>
        /// Applies a changed parent <see cref="Visible"/> (Spec §7.1). An unchanged value acknowledges nothing; a value
        /// that matches the pending target commits it with the request's reason; any other change supersedes the
        /// pending request and is applied without pre-events.
        /// </summary>
        private void ApplyParentVisible()
        {
            if (Visible == _lastParentVisible)
            {
                return;
            }

            _lastParentVisible = Visible;
            if (_pendingTarget == Visible)
            {
                _pendingTarget = null;
                Commit(Visible, _pendingReason);
                return;
            }

            if (_pendingTarget is not null)
            {
                _pendingTarget = null;
                _generation++;
            }

            if (Visible != _isOpen)
            {
                Commit(Visible, PopupCloseReason.Programmatic);
            }
        }

        /// <exclude />
        private void Commit(bool open, PopupCloseReason reason, bool motion = true)
        {
            _motionTicket++;
            bool wasHiding = _hiding;
            _hiding = false;
            _hideMotion = null;

            // Before the first parameters are applied, MountInitial handles the mount.
            if (_parametersApplied)
            {
                if (open)
                {
                    MountForOpen();
                    _focusResetPending = true;
                    _focusAfterRenderPending = false;

                    // The previous open was never detached: keep the new surface hidden until a fresh pass places it.
                    // A reopen during the hide motion keeps the surface that is still shown.
                    if (_attached && !wasHiding)
                    {
                        _reattach = true;
                        _positioned = false;
                    }
                }
                else if (motion && _attached && _positioned && ActiveMotion(HideAnimation) is { } hide)
                {
                    // The surface stays shown until the hide motion ends; then RunHideMotionAsync unmounts it.
                    _hideMotion = hide;
                    _hiding = true;
                }
                else
                {
                    UnmountForClose();
                }
            }

            _isOpen = open;
            TrackInParent(open);
            if (!open)
            {
                _childrenClosed = CloseOpenChildren();
            }

            _finalEventPending = true;
            _finalReason = reason;
        }

        /// <exclude />
        /// <summary>Raises the <see cref="Opened"/> or <see cref="Closed"/> event a commit owes, once.</summary>
        private async Task RaiseFinalEventAsync()
        {
            if (!_finalEventPending || AwaitingPosition || IsDisposed || _hiding)
            {
                return;
            }

            _finalEventPending = false;
            if (_isOpen)
            {
                // Opened follows the show motion; a newer request committed meanwhile owns the events (Spec §10).
                if (!await RunShowMotionAsync().ConfigureAwait(true))
                {
                    return;
                }

                _everOpened = true;
                await Opened.InvokeAsync(new PopupOpenedEventArgs()).ConfigureAwait(true);
            }
            else
            {
                // Children closed by this close raise their Closed first (Spec §9).
                await _childrenClosed.ConfigureAwait(true);
                await Closed.InvokeAsync(new PopupClosedEventArgs { Reason = _finalReason }).ConfigureAwait(true);
            }
        }

        /// <exclude />
        private void BuildRenderState()
        {
            BuildDestinationState();
            _renderBackdrop = ShowBackdrop && ((_isOpen && _positioned) || _hiding) && !IsStatic;
            _rootClass = BuildClass();
            _hiddenAttribute = Shown ? null : true;
            _attributes = BuildAttributes();
        }

        /// <exclude />
        /// <summary>Component class, then <see cref="CssClass"/>, then a <c>class</c> entry of <see cref="HtmlAttributes"/>.</summary>
        private string BuildClass()
        {
            StringBuilder builder = new(RootClass);
            AppendClass(builder, Shown ? null : HiddenClass);
            AppendClass(builder, AwaitingPosition ? PositioningClass : null);
            AppendClass(builder, IsStatic ? StaticClass : null);
            AppendClass(builder, SyncfusionService?._options.EnableRtl == true ? RtlClass : null);
            AppendClass(builder, CssClass);
            AppendClass(builder, GetAttributeText("class"));
            return builder.ToString();
        }

        /// <exclude />
        private static void AppendClass(StringBuilder builder, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _ = builder.Append(' ').Append(value.Trim());
            }
        }

        /// <exclude />
        /// <summary>
        /// <see cref="Style"/>, then a <c>style</c> entry of <see cref="HtmlAttributes"/>, then the size parameters.
        /// A size value that is not safe as one declaration value is dropped and logged with 7110.
        /// </summary>
        private string? BuildStyle()
        {
            StringBuilder builder = new();
            AppendDeclarations(builder, Style);
            AppendDeclarations(builder, GetAttributeText("style"));
            AppendSize(builder, "width", Width);
            AppendSize(builder, "height", Height);
            AppendSize(builder, "min-width", MinWidth);
            AppendSize(builder, "min-height", MinHeight);
            AppendSize(builder, "max-width", MaxWidth);
            AppendSize(builder, "max-height", MaxHeight);
            return builder.Length == 0 ? null : builder.ToString();
        }

        /// <exclude />
        private static void AppendDeclarations(StringBuilder builder, string? declarations)
        {
            if (!string.IsNullOrWhiteSpace(declarations))
            {
                _ = builder.Append(declarations.Trim().TrimEnd(';')).Append("; ");
            }
        }

        /// <exclude />
        private void AppendSize(StringBuilder builder, string property, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (!IsSafeSize(value))
            {
                PopupLog.Write(Logger, PopupLog.Id.InvalidCssValue, _resolvedId, Anchor, RenderMode);
                return;
            }

            _ = builder.Append(property).Append(": ").Append(value.Trim()).Append("; ");
        }

        /// <exclude />
        /// <summary>Whether a size value is set and safe to write as one declaration value (PU-SEC-030).</summary>
        private static bool IsSafeSize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            foreach (string token in _unsafeSizeTokens)
            {
                if (value.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        /// <exclude />
        /// <summary>
        /// <see cref="HtmlAttributes"/> without the keys the component renders itself, then the typed id, role and
        /// ARIA parameters, which win over dictionary entries when they are set.
        /// </summary>
        private Dictionary<string, object> BuildAttributes()
        {
            Dictionary<string, object> attributes = new(StringComparer.OrdinalIgnoreCase);
            if (HtmlAttributes is not null)
            {
                foreach (KeyValuePair<string, object> pair in HtmlAttributes)
                {
                    if (!_reservedAttributes.Contains(pair.Key))
                    {
                        attributes[pair.Key] = pair.Value;
                    }
                }
            }

            attributes["id"] = _resolvedId;
            SetTyped(attributes, "role", string.IsNullOrWhiteSpace(Role) ? "dialog" : Role);
            SetTyped(attributes, "aria-label", AriaLabel);
            SetTyped(attributes, "aria-labelledby", AriaLabelledBy);
            SetTyped(attributes, "aria-describedby", AriaDescribedBy);
            if (ShowBackdrop)
            {
                attributes["aria-modal"] = "true";
            }
            return attributes;
        }

        /// <exclude />
        private static void SetTyped(Dictionary<string, object> attributes, string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                attributes[key] = value;
            }
        }

        /// <exclude />
        private string? GetAttributeText(string key)
        {
            if (HtmlAttributes is null)
            {
                return null;
            }

            foreach (KeyValuePair<string, object> pair in HtmlAttributes)
            {
                if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Value?.ToString();
                }
            }

            return null;
        }

        /// <exclude />
        /// <summary>
        /// Entry point of <see cref="ShowAsync"/>, <see cref="HideAsync"/> and <see cref="ToggleAsync"/>. Equal-state
        /// requests and repeats of the pending target are no-ops; an opposite request made while another runs waits
        /// for it, and only the latest waiting request runs.
        /// </summary>
        private ValueTask RequestAsync(bool open, PopupCloseReason reason, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return ValueTask.FromCanceled(cancellationToken);
            }

            if (_running is { IsCompleted: false } running)
            {
                return open == (_pendingTarget ?? _isOpen)
                    ? ValueTask.CompletedTask
                    : new ValueTask(WaitThenRequestAsync(running, ++_waitingTicket, open, reason, cancellationToken));
            }

            if (open == _isOpen)
            {
                return ValueTask.CompletedTask;
            }

            Task request = RunRequestAsync(open, reason, cancellationToken);
            _running = request;
            return new ValueTask(request);
        }

        /// <exclude />
        private void OnLocationChanged(object? sender, LocationChangedEventArgs args)
        {
            _ = InvokeAsync(() => ForceCloseAsync(PopupCloseReason.Navigation));
        }

        /// <exclude />
        /// <summary>
        /// Closes without <see cref="Closing"/> or a hide animation (R3.8, R2.16): invalidates the pending and waiting
        /// requests, notifies a bound parent with <see cref="VisibleChanged"/> without waiting, then raises
        /// <see cref="Closed"/> with <paramref name="reason"/> once, after the close render.
        /// </summary>
        internal Task ForceCloseAsync(PopupCloseReason reason)
        {
            if (IsDisposed)
            {
                return Task.CompletedTask;
            }

            _generation++;
            _waitingTicket++;
            _pendingTarget = null;
            if (!_isOpen)
            {
                return Task.CompletedTask;
            }

            Commit(false, reason, motion: false);
            BuildRenderState();
            StateHasChanged();
            if (VisibleChanged.HasDelegate)
            {
                // The parent is told, not asked: the close does not wait for its acknowledgement.
                _ = VisibleChanged.InvokeAsync(false);
            }

            return Task.CompletedTask;
        }

        /// <exclude />
        private async Task WaitThenRequestAsync(Task running, int ticket, bool open, PopupCloseReason reason, CancellationToken cancellationToken)
        {
            // WhenAny never throws: the running request's exception belongs to its own caller.
            _ = await Task.WhenAny(running).ConfigureAwait(true);
            if (ticket == _waitingTicket)
            {
                await RequestAsync(open, reason, cancellationToken).ConfigureAwait(true);
            }
        }

        /// <exclude />
        /// <summary>
        /// Raises the cancellable pre-event, then asks the parent through <see cref="VisibleChanged"/> or commits local
        /// state, then raises the final event once the change is rendered. A parent that does not apply the value
        /// leaves the popup unchanged; the pending acknowledgement ends when the callback returns.
        /// </summary>
        private async Task RunRequestAsync(bool open, PopupCloseReason reason, CancellationToken cancellationToken)
        {
            if (open)
            {
                PopupOpeningEventArgs opening = new();
                await Opening.InvokeAsync(opening).ConfigureAwait(true);
                if (opening.Cancel)
                {
                    return;
                }
            }
            else
            {
                PopupClosingEventArgs closing = new() { Reason = reason };
                await Closing.InvokeAsync(closing).ConfigureAwait(true);
                if (closing.Cancel)
                {
                    return;
                }
            }

            // A token cancelled while the pre-event ran stops the request before commit (R2.10).
            cancellationToken.ThrowIfCancellationRequested();
            int generation = ++_generation;
            _pendingTarget = open;
            _pendingReason = reason;
            if (VisibleChanged.HasDelegate)
            {
                try
                {
                    await VisibleChanged.InvokeAsync(open).ConfigureAwait(true);
                }
                finally
                {
                    if (generation == _generation)
                    {
                        _pendingTarget = null;
                    }
                }

                if (IsDisposed || generation != _generation)
                {
                    // Disposed, or superseded by a parent change or a forced close while the callback ran.
                    return;
                }
            }
            else
            {
                _pendingTarget = null;
                Commit(open, reason);
                BuildRenderState();
                StateHasChanged();
            }

            await RaiseFinalEventAsync().ConfigureAwait(true);
        }

        #endregion
    }
}
