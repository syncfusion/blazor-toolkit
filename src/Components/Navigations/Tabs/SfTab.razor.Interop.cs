using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        private const string ModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/tab.js";

        private IJSObjectReference? _tabModule;
        private DotNetObjectReference<TabInteropCallback>? _callbackReference;
        private ElementReference _rootElement;
        private ElementReference _headerElement;
        private ElementReference _contentElement;
        private TabOverflowMode? _effectiveMode;
        private HashSet<string> _overflowed = new(StringComparer.Ordinal);
        private (double InlineSize, double TriggerSize, double[] Sizes)? _lastMeasurement;
        private bool _scrollOverflow;
        private bool _canScrollStart;
        private bool _canScrollEnd;
        private string? _forcedVisibleKey;
        private string _measuredSignature = string.Empty;
        private string? _scrollIntoViewKey;
        private string? _panelSyncedKey;
        private bool _navigationSubscribed;
        private bool _coreDisposed;
        private bool _urlInvalidOnInit;
        private bool _urlAppliedOnInit;

        internal bool ShowScrollButtons => _effectiveMode == TabOverflowMode.Scroll && _scrollOverflow;

        internal bool ShowOverflowTrigger => _effectiveMode == TabOverflowMode.Popup && _overflowed.Count > 0;

        internal bool IsOverflowed(string key)
        {
            return _overflowed.Contains(key);
        }

        #region measurement

        /// <summary>Resolves <see cref="TabOverflowMode.Auto"/>: Scroll at 256 CSS px and above, Popup below.</summary>
        internal static TabOverflowMode ResolveAutoMode(double inlineSize)
        {
            return inlineSize >= AutoScrollThreshold ? TabOverflowMode.Scroll : TabOverflowMode.Popup;
        }

        /// <summary>
        /// Returns the indexes that do not fit in the strip. The reserved indexes (the selected tab and a
        /// tab brought into view) always stay in the strip; once one header does not fit, all later
        /// headers overflow so the strip keeps logical order.
        /// </summary>
        internal static HashSet<int> ComputePopupOverflow(double available, double triggerSize, IReadOnlyList<double> sizes, params int[] reserved)
        {
            HashSet<int> overflow = [];
            if (sizes.Sum() <= available)
            {
                return overflow;
            }
            double budget = available - triggerSize;
            double used = reserved.Where(index => index >= 0 && index < sizes.Count).Distinct().Sum(index => sizes[index]);
            bool full = false;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (Array.IndexOf(reserved, i) >= 0)
                {
                    continue;
                }
                if (!full && used + sizes[i] <= budget)
                {
                    used += sizes[i];
                }
                else
                {
                    full = true;
                    _ = overflow.Add(i);
                }
            }
            return overflow;
        }

        internal void ApplyMeasurement(double inlineSize, double triggerSize, double[] sizes, bool rtl)
        {
            _isRtl = rtl;
            TabOverflowMode mode = OverflowMode == TabOverflowMode.Auto ? ResolveAutoMode(inlineSize) : OverflowMode;
            _effectiveMode = mode;
            bool overflowing = sizes.Sum() > inlineSize + 0.5;
            if (mode == TabOverflowMode.Scroll)
            {
                _overflowed.Clear();
                if (overflowing && !_scrollOverflow)
                {
                    _canScrollStart = false;
                    _canScrollEnd = true;
                }
                _scrollOverflow = overflowing;
            }
            else
            {
                _scrollOverflow = false;
                _lastMeasurement = (inlineSize, triggerSize, sizes);
                RecomputePopupOverflow();
            }
            StateHasChanged();
        }

        private void RecomputePopupOverflow()
        {
            if (_lastMeasurement is not (double inlineSize, double triggerSize, double[] sizes) || sizes.Length != _view.Count)
            {
                return;
            }
            HashSet<int> hidden = ComputePopupOverflow(inlineSize, triggerSize, sizes, CurrentIndex, ViewIndex(_forcedVisibleKey));
            _overflowed = new HashSet<string>(hidden.Select(index => _view[index].Key), StringComparer.Ordinal);
        }

        internal void ApplyScrollState(bool canStart, bool canEnd)
        {
            _canScrollStart = canStart;
            _canScrollEnd = canEnd;
            StateHasChanged();
        }

        private async Task EnsureSelectedVisibleAsync()
        {
            _scrollIntoViewKey = _selectedKey;
            if (_effectiveMode == TabOverflowMode.Popup)
            {
                // Keep the new selection in the strip now; the script re-measures after render.
                _measuredSignature = string.Empty;
                RecomputePopupOverflow();
            }
            await Task.CompletedTask.ConfigureAwait(true);
        }

        /// <summary>
        /// Brings the item with the specified stable ID into the visible overflow range.
        /// </summary>
        /// <param name="itemId">The stable ID of the tab.</param>
        /// <returns>A task that completes when the scroll has been requested.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="itemId"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="itemId"/> is not a rendered tab.</exception>
        public ValueTask ScrollToAsync(string itemId)
        {
            ArgumentNullException.ThrowIfNull(itemId);
            if (FindView(itemId) is null)
            {
                throw new ArgumentException($"No rendered tab has the ID '{itemId}'.", nameof(itemId));
            }
            _forcedVisibleKey = itemId;
            _scrollIntoViewKey = itemId;
            _measuredSignature = string.Empty;
            StateHasChanged();
            return ValueTask.CompletedTask;
        }

        internal async Task ScrollPageAsync(int direction)
        {
            if (_tabModule is not null)
            {
                await GuardJsAsync(() => _tabModule.InvokeVoidAsync("scrollPage", _rootElement, direction).AsTask()).ConfigureAwait(true);
            }
        }

        #endregion

        #region swipe

        /// <summary>
        /// Applies a completed panel swipe. Accepts only a gesture of at least 48 CSS px whose horizontal
        /// movement is at least 1.5 times the vertical movement; moves exactly one enabled tab, never wraps.
        /// </summary>
        internal async Task ApplySwipeAsync(double deltaX, double deltaY)
        {
            if (!EnableSwipe || Disabled)
            {
                return;
            }
            double horizontal = Math.Abs(deltaX);
            if (horizontal < SwipeMinDistance || horizontal < SwipeRatio * Math.Abs(deltaY))
            {
                return;
            }
            bool forward = _isRtl ? deltaX > 0 : deltaX < 0;
            int index = CurrentIndex;
            if (index < 0)
            {
                return;
            }
            int step = forward ? 1 : -1;
            for (int i = index + step; i >= 0 && i < _view.Count; i += step)
            {
                if (!_view[i].Disabled)
                {
                    _ = await RequestSelectAsync(_view[i].Key, focus: false, writeUrl: true).ConfigureAwait(true);
                    return;
                }
            }
        }

        #endregion

        #region url

        private string? ReadUrlValue()
        {
            Uri uri = new(Navigation.Uri);
            if (UrlBinding == TabUrlBindingMode.Hash)
            {
                return uri.Fragment.Length > 1 ? Uri.UnescapeDataString(uri.Fragment[1..]) : null;
            }
            if (UrlBinding == TabUrlBindingMode.Query)
            {
                foreach (string part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    int separator = part.IndexOf('=', StringComparison.Ordinal);
                    string name = Uri.UnescapeDataString(separator < 0 ? part : part[..separator]);
                    if (string.Equals(name, UrlParameterName, StringComparison.Ordinal))
                    {
                        return separator < 0 ? string.Empty : Uri.UnescapeDataString(part[(separator + 1)..].Replace('+', ' '));
                    }
                }
            }
            return null;
        }

        private TabEntry? ResolveUrlEntry(out bool invalid)
        {
            string? value = ReadUrlValue();
            if (string.IsNullOrEmpty(value))
            {
                invalid = false;
                return null;
            }
            TabEntry? entry = FindView(value);
            invalid = !IsSelectable(entry);
            return entry;
        }

        /// <summary>Builds the URL that carries the stable ID of the entry.</summary>
        internal string BuildUrl(string id)
        {
            Uri uri = new(Navigation.Uri);
            if (UrlBinding == TabUrlBindingMode.Hash)
            {
                return uri.GetLeftPart(UriPartial.Query) + "#" + Uri.EscapeDataString(id);
            }
            List<string> parts = [.. uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Where(part =>
                {
                    int separator = part.IndexOf('=', StringComparison.Ordinal);
                    return !string.Equals(Uri.UnescapeDataString(separator < 0 ? part : part[..separator]), UrlParameterName, StringComparison.Ordinal);
                })];
            parts.Add(Uri.EscapeDataString(UrlParameterName!) + "=" + Uri.EscapeDataString(id));
            return uri.GetLeftPart(UriPartial.Path) + "?" + string.Join('&', parts) + uri.Fragment;
        }

        private void WriteUrl(TabEntry entry)
        {
            if (UrlBinding == TabUrlBindingMode.None || IsControlled || !IsRendered)
            {
                return;
            }
            string target = BuildUrl(entry.Key);
            if (string.Equals(target, Navigation.Uri, StringComparison.Ordinal))
            {
                return;
            }
            Navigation.NavigateTo(target, new NavigationOptions { ReplaceHistoryEntry = UrlUpdateMode == TabUrlUpdateMode.Replace });
        }

        private void OnLocationChanged(object? sender, LocationChangedEventArgs args)
        {
            _ = InvokeAsync(async () =>
            {
                if (IsDisposed || IsControlled)
                {
                    return;
                }
                TabEntry? entry = ResolveUrlEntry(out bool invalid);
                if (entry is not null && !invalid && !string.Equals(entry.Key, _selectedKey, StringComparison.Ordinal))
                {
                    _ = await RequestSelectAsync(entry.Key, focus: false, writeUrl: false).ConfigureAwait(true);
                }
            });
        }

        #endregion

        #region persistence

        private string StorageArea => StatePersistence == TabStatePersistence.Local ? "local" : "session";

        private string StorageKey => "sftab:" + PersistenceKey;

        private async Task ReadPersistedAsync()
        {
            if (StatePersistence == TabStatePersistence.None || IsControlled || _tabModule is null)
            {
                return;
            }
            string? stored;
            try
            {
                stored = await _tabModule.InvokeAsync<string?>("storageGet", StorageArea, StorageKey).ConfigureAwait(true);
            }
            catch (JSException ex)
            {
                await PersistenceFailed.InvokeAsync(new TabPersistenceFailedEventArgs(ex, "read")).ConfigureAwait(true);
                return;
            }
            TabEntry? entry = FindView(stored);
            if (!_urlAppliedOnInit && !_selectionCommitted && IsSelectable(entry) && !string.Equals(entry!.Key, _selectedKey, StringComparison.Ordinal))
            {
                SetSelectedSilently(entry.Key);
                _focusedKey = entry.Key;
                StateHasChanged();
            }
        }

        private async Task WritePersistedAsync(TabEntry entry)
        {
            if (StatePersistence == TabStatePersistence.None || IsControlled || _tabModule is null)
            {
                return;
            }
            try
            {
                await _tabModule.InvokeVoidAsync("storageSet", StorageArea, StorageKey, entry.Key).ConfigureAwait(true);
            }
            catch (JSException ex)
            {
                await PersistenceFailed.InvokeAsync(new TabPersistenceFailedEventArgs(ex, "write")).ConfigureAwait(true);
            }
        }

        #endregion

        #region interop helpers

        private string ViewSignature()
        {
            // OverflowMode decides scroll or popup, HeaderStyle changes tab widths and Orientation changes the
            // measured axis, so all three re-measure.
            // The selection is not part of the signature: a scroll-mode selection does not change tab sizes.
            return string.Join('\u001f', _view.Select(entry => entry.Key))
                + "|" + _forcedVisibleKey + "|" + _isRtl + "|" + OverflowMode + "|" + HeaderStyle + "|" + EffectiveOrientation;
        }

        private static async Task GuardJsAsync(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone; there is nothing left to update.
            }
            catch (JSException)
            {
                // The element left the DOM between render and interop.
            }
            catch (TaskCanceledException)
            {
                // The interop call was cancelled by the renderer shutting down.
            }
        }

        #endregion

        /// <summary>
        /// The JavaScript callback target. Its invokable methods are not part of the public API.
        /// </summary>
        internal sealed class TabInteropCallback(SfTab<TItem> owner)
        {
            /// <summary>Receives the header measurement.</summary>
            [JSInvokable]
            public Task OnMeasured(double inlineSize, double triggerSize, double[] sizes, bool rtl)
            {
                return owner.InvokeAsync(() => owner.ApplyMeasurement(inlineSize, triggerSize, sizes, rtl));
            }

            /// <summary>Receives the scroll button state.</summary>
            [JSInvokable]
            public Task OnScrollState(bool canStart, bool canEnd)
            {
                return owner.InvokeAsync(() => owner.ApplyScrollState(canStart, canEnd));
            }

            /// <summary>Receives a completed panel swipe.</summary>
            [JSInvokable]
            public Task OnSwipe(double deltaX, double deltaY)
            {
                return owner.InvokeAsync(() => owner.ApplySwipeAsync(deltaX, deltaY));
            }
        }
    }
}
