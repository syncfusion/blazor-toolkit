using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        private bool _isRtl;

        /// <summary>Gets the rendered index of the selected tab, or -1 when no tab is selected.</summary>
        internal int CurrentIndex => ViewIndex(_selectedKey);

        internal string? RovingKey
        {
            get
            {
                TabEntry? focused = FindView(_focusedKey);
                if (IsSelectable(focused) && !IsOverflowed(focused!.Key))
                {
                    return focused.Key;
                }
                TabEntry? selected = FindView(_selectedKey);
                return selected is not null && !selected.Disabled ? selected.Key : NavigableKeys().FirstOrDefault();
            }
        }

        #region reconciliation

        private void ReconcileSelection(List<string> previousView)
        {
            if (!_initialized && ChildContent is not null && _declared.Count == 0)
            {
                // Declarative children have not registered yet; resolve the initial selection once they have.
                return;
            }
            bool initial = !_initialized;
            _initialized = true;
            string? before = _selectedKey;
            int beforeIndex = ViewIndex(before);

            if (IsControlled)
            {
                TabEntry? requested = ItemAuthority
                    ? FindView(KeyOfOrNull(SelectedItem))
                    : SelectedIndex >= 0 && SelectedIndex < _view.Count ? _view[SelectedIndex] : null;
                if (IsSelectable(requested))
                {
                    SetSelectedSilently(requested!.Key);
                    return;
                }
                TabEntry? normalized = SuccessorOf(before, previousView) ?? FirstSelectable();
                SetSelectedSilently(normalized?.Key);
                // An unset bound item (null) is the normal starting state, not a caller error.
                bool unsetItem = ItemAuthority && SelectedItem is null;
                if (_view.Count > 0 && !unsetItem)
                {
                    LogDiagnostic($"SfTab '{ScopeId}': the controlled selection does not refer to an enabled visible tab; it was normalized to index {CurrentIndex}.");
                }
                _ = NotifyBindingAsync(onlyWhenChanged: true);
                return;
            }

            if (initial)
            {
                TabEntry? fromUrl = UrlBinding != TabUrlBindingMode.None ? ResolveUrlEntry(out _urlInvalidOnInit) : null;
                if (IsSelectable(fromUrl))
                {
                    SetSelectedSilently(fromUrl!.Key);
                    _urlAppliedOnInit = true;
                    return;
                }
                TabEntry? fromIndex = SelectedIndex >= 0 && SelectedIndex < _view.Count ? _view[SelectedIndex] : null;
                if (!IsSelectable(fromIndex) && SelectedIndex != 0 && _view.Count > 0)
                {
                    LogDiagnostic($"SfTab '{ScopeId}': SelectedIndex {SelectedIndex} does not refer to an enabled visible tab.");
                }
                SetSelectedSilently(IsSelectable(fromIndex) ? fromIndex!.Key : FirstSelectable()?.Key);
                return;
            }

            if (SelectedIndex != _lastSelectedIndexParameter && SelectedIndex >= 0 && SelectedIndex < _view.Count && IsSelectable(_view[SelectedIndex]))
            {
                SetSelectedSilently(_view[SelectedIndex].Key);
                return;
            }
            TabEntry? current = FindView(before);
            if (IsSelectable(current))
            {
                return;
            }
            TabEntry? replacement = SuccessorOf(before, previousView) ?? FirstSelectable();
            SetSelectedSilently(replacement?.Key);
            if (beforeIndex != CurrentIndex || before != _selectedKey)
            {
                _ = NotifyBindingAsync(onlyWhenChanged: false);
            }
        }

        /// <summary>
        /// Finds the replacement for a selected tab that left the view: the next selectable tab of the
        /// previous order, then the previous one.
        /// </summary>
        private TabEntry? SuccessorOf(string? key, List<string> previousView)
        {
            int position = key is null ? -1 : previousView.IndexOf(key);
            if (position < 0)
            {
                return null;
            }
            for (int i = position + 1; i < previousView.Count; i++)
            {
                TabEntry? candidate = FindView(previousView[i]);
                if (IsSelectable(candidate))
                {
                    return candidate;
                }
            }
            for (int i = position - 1; i >= 0; i--)
            {
                TabEntry? candidate = FindView(previousView[i]);
                if (IsSelectable(candidate))
                {
                    return candidate;
                }
            }
            return null;
        }

        private void SetSelectedSilently(string? key)
        {
            _selectedKey = key;
            if (key is not null)
            {
                _ = _activated.Add(key);
            }
        }

        private async Task NotifyBindingAsync(bool onlyWhenChanged)
        {
            int index = CurrentIndex;
            TItem? item = FindView(_selectedKey) is TabEntry entry ? entry.Item : default;
            if (SelectedIndexChanged.HasDelegate && (!onlyWhenChanged || index != SelectedIndex))
            {
                await SelectedIndexChanged.InvokeAsync(index).ConfigureAwait(true);
            }
            if (SelectedItemChanged.HasDelegate && IsDataBound && (!onlyWhenChanged || !EqualityComparer<TItem?>.Default.Equals(item, SelectedItem)))
            {
                await SelectedItemChanged.InvokeAsync(item).ConfigureAwait(true);
            }
        }

        #endregion

        #region selection flow

        /// <summary>
        /// Requests selection of the enabled visible tab at the specified index through the normal
        /// cancellable selection flow.
        /// </summary>
        /// <param name="index">The zero-based rendered index.</param>
        /// <returns>A task that completes when the selection flow has finished.</returns>
        /// <remarks>An index outside the rendered range, or a disabled tab, is ignored.</remarks>
        public async ValueTask SelectAsync(int index)
        {
            if (index < 0 || index >= _view.Count)
            {
                return;
            }
            _ = await RequestSelectAsync(_view[index].Key, focus: false, writeUrl: true).ConfigureAwait(true);
        }

        /// <summary>
        /// Runs Selecting, applies the state, notifies the binding, then raises Selected.
        /// </summary>
        /// <returns><see langword="true"/> when the selection was accepted.</returns>
        internal async Task<bool> RequestSelectAsync(string key, bool focus, bool writeUrl)
        {
            TabEntry? target = FindView(key);
            if (!IsSelectable(target) || Disabled || string.Equals(key, _selectedKey, StringComparison.Ordinal))
            {
                if (focus && target is not null)
                {
                    RequestFocus(target.Key);
                }
                return false;
            }
            int previousIndex = CurrentIndex;
            TItem? previousItem = FindView(_selectedKey) is TabEntry previous ? previous.Item : default;
            int index = ViewIndex(key);
            TabSelectingEventArgs<TItem> selecting = new(index, target!.Item, previousIndex, previousItem);
            await Selecting.InvokeAsync(selecting).ConfigureAwait(true);
            if (selecting.Cancel || IsDisposed)
            {
                return false;
            }
            await ApplySelectionAsync(target, previousIndex, previousItem, writeUrl).ConfigureAwait(true);
            if (focus)
            {
                RequestFocus(key);
            }
            await EnsureSelectedVisibleAsync().ConfigureAwait(true);
            StateHasChanged();
            return true;
        }

        private async Task ApplySelectionAsync(TabEntry target, int previousIndex, TItem? previousItem, bool writeUrl)
        {
            SetSelectedSilently(target.Key);
            _selectionCommitted = true;
            _focusedKey = target.Key;
            await NotifyBindingAsync(onlyWhenChanged: false).ConfigureAwait(true);
            if (IsDisposed)
            {
                return;
            }
            await Selected.InvokeAsync(new TabSelectedEventArgs<TItem>(CurrentIndex, target.Item, previousIndex, previousItem)).ConfigureAwait(true);
            if (!IsControlled)
            {
                if (writeUrl)
                {
                    WriteUrl(target);
                }
                await WritePersistedAsync(target).ConfigureAwait(true);
            }
        }

        internal Task OnTabClickAsync(string key)
        {
            return RequestSelectAsync(key, focus: true, writeUrl: true);
        }

        #endregion

        #region panels

        /// <summary>Returns whether the panel content of the entry is mounted.</summary>
        internal bool IsPanelMounted(TabEntry entry)
        {
            return string.Equals(entry.Key, _selectedKey, StringComparison.Ordinal)
                || (!LoadOnDemand && (KeepAlive || !_selectionCommitted)) || (KeepAlive && _activated.Contains(entry.Key));
        }

        #endregion

        #region keyboard and focus

        /// <summary>
        /// Moves keyboard focus to the tab list (selected tab). Completes without throwing when the
        /// component is not rendered.
        /// </summary>
        /// <returns>A task that completes when focus has been requested.</returns>
        public async ValueTask FocusAsync()
        {
            if (!IsRendered || IsDisposed)
            {
                return;
            }
            string? key = RovingKey;
            if (key is not null && _tabRefs.TryGetValue(key, out ElementReference element))
            {
                await FocusElementAsync(element).ConfigureAwait(true);
            }
        }

        private static async Task FocusElementAsync(ElementReference element)
        {
            try
            {
                await element.FocusAsync().ConfigureAwait(true);
            }
            catch (InvalidOperationException)
            {
                // The element reference is not attached yet (for example, during prerender).
            }
            catch (Microsoft.JSInterop.JSException)
            {
                // The element left the DOM before focus could move.
            }
        }

        private void RequestFocus(string key)
        {
            _focusedKey = key;
            _pendingFocusKey = key;
        }

        private void RequestListFocus()
        {
            _focusListPending = true;
        }

        private async Task ApplyPendingFocusAsync()
        {
            if (_pendingFocusKey is not null)
            {
                string key = _pendingFocusKey;
                _pendingFocusKey = null;
                if (_tabRefs.TryGetValue(key, out ElementReference element))
                {
                    await FocusElementAsync(element).ConfigureAwait(true);
                }
            }
            else if (_focusListPending)
            {
                _focusListPending = false;
                await FocusElementAsync(_listElement).ConfigureAwait(true);
            }
        }

        internal void OnTabFocus(string key)
        {
            _focusedKey = key;
            _domFocusedKey = key;
        }

        // The tab that last reported DOM focus. tab.js moves focus for arrow keys, Home and End in
        // the browser, and its focus event reaches .NET before the key. Focusing that tab again
        // after the render would pull focus back if the user has already moved on (for example
        // with Tab), so keyboard moves only update the roving tab stop in that case.
        private string? _domFocusedKey;

        private List<string> NavigableKeys()
        {
            return [.. _view.Where(entry => !entry.Disabled && !IsOverflowed(entry.Key)).Select(entry => entry.Key)];
        }

        internal async Task OnTabKeyDownAsync(KeyboardEventArgs args, string key)
        {
            if (Disabled)
            {
                return;
            }
            // A vertical tablist (Left, Right) moves with ArrowUp/ArrowDown only, in either direction;
            // a horizontal one with ArrowLeft/ArrowRight, mirrored in RTL.
            bool vertical = IsVertical;
            bool next = vertical ? args.Key == "ArrowDown" : args.Key == "ArrowRight" ^ _isRtl;
            bool horizontal = vertical ? args.Key is "ArrowDown" or "ArrowUp" : args.Key is "ArrowRight" or "ArrowLeft";
            if (horizontal && args.AltKey && args.ShiftKey)
            {
                if (AllowReorder)
                {
                    await MoveByKeyboardAsync(key, next ? 1 : -1).ConfigureAwait(true);
                }
                return;
            }
            if (horizontal && !args.AltKey && !args.CtrlKey && !args.MetaKey)
            {
                MoveFocus(key, next ? 1 : -1);
                return;
            }
            switch (args.Key)
            {
                case "Home":
                    MoveFocusTo(NavigableKeys().FirstOrDefault());
                    break;
                case "End":
                    MoveFocusTo(NavigableKeys().LastOrDefault());
                    break;
                case "Delete":
                    if (AllowClose && FindView(key) is TabEntry entry && IsClosable(entry))
                    {
                        await RequestCloseAsync(key, fromUi: true).ConfigureAwait(true);
                    }
                    break;
                case "F10":
                    if (args.ShiftKey && HasActions)
                    {
                        OpenActionsMenu(key);
                    }
                    break;
                case "ContextMenu":
                    if (HasActions)
                    {
                        OpenActionsMenu(key);
                    }
                    break;
                default:
                    break;
            }
        }

        private void MoveFocus(string fromKey, int step)
        {
            List<string> keys = NavigableKeys();
            if (keys.Count == 0)
            {
                return;
            }
            int position = keys.IndexOf(fromKey);
            int target = position < 0 ? 0 : (((position + step) % keys.Count) + keys.Count) % keys.Count;
            MoveFocusTo(keys[target]);
        }

        private void MoveFocusTo(string? key)
        {
            if (key is null)
            {
                return;
            }
            if (string.Equals(key, _domFocusedKey, StringComparison.Ordinal))
            {
                _focusedKey = key;
            }
            else
            {
                RequestFocus(key);
            }
            StateHasChanged();
        }

        #endregion
    }
}
