using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        internal enum MenuKind
        {
            None,
            Overflow,
            Actions,
        }

        internal sealed class MenuEntry
        {
            internal string Label { get; set; } = string.Empty;

            internal string Command { get; set; } = string.Empty;

            internal string? TabKey { get; set; }
        }

        private MenuKind _menuKind;
        private string? _menuTabKey;
        private bool _menuFocusPending;
        private bool _overflowTriggerFocusPending;
        private string? _dragKey;
        private string? _dropKey;
        private readonly Dictionary<int, ElementReference> _menuRefs = [];
        private SfButton? _overflowButton;
        private ElementReference _overflowHost;
        private TabOrientation _lastOrientation;
        private bool _overflowPopupShown;
        private EventCallback<bool> _overflowPopupVisibleChanged;
        private EventCallback<PopupOpenedEventArgs> _overflowPopupOpened;

        /// <summary>
        /// Gets where the "More tabs" menu opens relative to its trigger: away from the panels' edge of the header,
        /// toward the panels. Left and Right are physical, so they are mirrored in RTL, where the header sits on the
        /// other side.
        /// </summary>
        internal PopupPlacement OverflowPlacement => EffectiveOrientation switch
        {
            TabOrientation.Bottom => PopupPlacement.TopEnd,
            TabOrientation.Left => _isRtl ? PopupPlacement.LeftStart : PopupPlacement.RightStart,
            TabOrientation.Right => _isRtl ? PopupPlacement.RightStart : PopupPlacement.LeftStart,
            TabOrientation.Top => PopupPlacement.BottomEnd,
            _ => PopupPlacement.BottomEnd,
        };

        /// <summary>Handles a close requested by the shared popup: an outside press. Escape is handled by the menu keys.</summary>
        private void HandleOverflowPopupVisibleChanged(bool visible)
        {
            if (!visible && _menuKind == MenuKind.Overflow)
            {
                CloseMenu(returnFocus: true);
            }
        }

        /// <summary>The popup surface is hidden and inert until it is positioned, so menu focus waits for Opened.</summary>
        private void HandleOverflowPopupOpened(PopupOpenedEventArgs _)
        {
            if (_menuKind == MenuKind.Overflow)
            {
                _overflowPopupShown = true;
                StateHasChanged();
            }
        }

        private bool HasActions => AllowClose || AllowPin || AllowReorder;

        internal bool IsClosable(TabEntry entry)
        {
            return AllowClose && entry.Closable && !entry.Disabled && !Disabled;
        }

        #region close

        /// <summary>
        /// Requests a close through the same cancellable Closing event rules used by the UI.
        /// </summary>
        /// <param name="index">The zero-based rendered index of the tab.</param>
        /// <returns>A task that completes when the close flow has finished.</returns>
        /// <exception cref="InvalidOperationException">Close is not enabled.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the rendered range.</exception>
        public async ValueTask CloseAsync(int index)
        {
            EnsureEnabled(AllowClose, nameof(AllowClose));
            if (index < 0 || index >= _view.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "The index is outside the rendered tab range.");
            }
            await RequestCloseAsync(_view[index].Key, fromUi: false).ConfigureAwait(true);
        }

        /// <summary>
        /// Requests that the data-bound tab associated with the specified item close through the
        /// normal cancellable close flow.
        /// </summary>
        /// <param name="item">The data item.</param>
        /// <returns>A task that completes when the close flow has finished.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="item"/> is not a rendered item.</exception>
        /// <exception cref="InvalidOperationException">Close is not enabled.</exception>
        public async ValueTask CloseItemAsync(TItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            EnsureEnabled(AllowClose, nameof(AllowClose));
            TabEntry entry = FindView(KeyOfOrNull(item)) ?? throw new ArgumentException("The item is not present in the rendered data-bound tabs.", nameof(item));
            await RequestCloseAsync(entry.Key, fromUi: false).ConfigureAwait(true);
        }

        /// <summary>
        /// Reopens a supplied item by clearing its locally suppressed closed state.
        /// </summary>
        /// <param name="itemId">The stable ID of the tab.</param>
        /// <returns>A task that completes when the tab is rendered again.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="itemId"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="itemId"/> is not a supplied tab.</exception>
        public ValueTask ReopenAsync(string itemId)
        {
            ArgumentNullException.ThrowIfNull(itemId);
            if (!_entries.Exists(entry => string.Equals(entry.Key, itemId, StringComparison.Ordinal)))
            {
                throw new ArgumentException($"No tab with the ID '{itemId}' is supplied.", nameof(itemId));
            }
            if (_closed.Remove(itemId))
            {
                List<string> previous = _view.ConvertAll(entry => entry.Key);
                ComputeView();
                ReconcileSelection(previous);
                StateHasChanged();
            }
            return ValueTask.CompletedTask;
        }

        internal async Task RequestCloseAsync(string key, bool fromUi)
        {
            TabEntry? entry = FindView(key);
            if (entry is null || !IsClosable(entry))
            {
                return;
            }
            int index = ViewIndex(key);
            TabClosingEventArgs<TItem> closing = new(index, entry.Item);
            await Closing.InvokeAsync(closing).ConfigureAwait(true);
            if (closing.Cancel || IsDisposed)
            {
                return;
            }

            bool wasSelected = string.Equals(key, _selectedKey, StringComparison.Ordinal);
            TabEntry? replacement = null;
            TItem? previousItem = wasSelected ? entry.Item : default;
            if (wasSelected)
            {
                replacement = _view.Skip(index + 1).FirstOrDefault(candidate => !candidate.Disabled)
                    ?? _view.Take(index).LastOrDefault(candidate => !candidate.Disabled);
                if (replacement is not null)
                {
                    int replacementIndex = ViewIndex(replacement.Key);
                    int indexAfterRemoval = replacementIndex > index ? replacementIndex - 1 : replacementIndex;
                    TabSelectingEventArgs<TItem> selecting = new(indexAfterRemoval, replacement.Item, index, previousItem);
                    await Selecting.InvokeAsync(selecting).ConfigureAwait(true);
                    if (selecting.Cancel || IsDisposed)
                    {
                        return;
                    }
                }
            }

            int selectedBefore = CurrentIndex;
            _ = _closed.Add(key);
            _ = _activated.Remove(key);
            ComputeView();

            if (wasSelected)
            {
                if (replacement is not null)
                {
                    SetSelectedSilently(replacement.Key);
                    _selectionCommitted = true;
                    _focusedKey = replacement.Key;
                    await NotifyBindingAsync(onlyWhenChanged: false).ConfigureAwait(true);
                    await Selected.InvokeAsync(new TabSelectedEventArgs<TItem>(CurrentIndex, replacement.Item, index, previousItem)).ConfigureAwait(true);
                    if (!IsControlled)
                    {
                        WriteUrl(replacement);
                        await WritePersistedAsync(replacement).ConfigureAwait(true);
                    }
                }
                else
                {
                    SetSelectedSilently(null);
                    _focusedKey = null;
                    await NotifyBindingAsync(onlyWhenChanged: false).ConfigureAwait(true);
                }
            }
            else if (selectedBefore != CurrentIndex && SelectedIndexChanged.HasDelegate)
            {
                await SelectedIndexChanged.InvokeAsync(CurrentIndex).ConfigureAwait(true);
            }

            await Closed.InvokeAsync(new TabClosedEventArgs<TItem>(index, entry.Item)).ConfigureAwait(true);
            if (fromUi)
            {
                string? focus = wasSelected ? replacement?.Key : RovingKey;
                if (focus is null)
                {
                    RequestListFocus();
                }
                else
                {
                    RequestFocus(focus);
                }
            }
            StateHasChanged();
        }

        #endregion

        #region pin

        /// <summary>
        /// Requests pinning or unpinning of the item through the normal cancellable pin flow.
        /// </summary>
        /// <param name="itemId">The stable ID of the tab.</param>
        /// <param name="isPinned"><see langword="true"/> to pin; <see langword="false"/> to unpin.</param>
        /// <returns>A task that completes when the pin flow has finished.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="itemId"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="itemId"/> is not a rendered tab.</exception>
        /// <exception cref="InvalidOperationException">Pinning is not enabled.</exception>
        public async ValueTask PinAsync(string itemId, bool isPinned)
        {
            ArgumentNullException.ThrowIfNull(itemId);
            EnsureEnabled(AllowPin, nameof(AllowPin));
            TabEntry entry = FindView(itemId) ?? throw new ArgumentException($"No rendered tab has the ID '{itemId}'.", nameof(itemId));
            await RequestPinAsync(entry, isPinned).ConfigureAwait(true);
        }

        internal async Task RequestPinAsync(TabEntry entry, bool isPinned)
        {
            if (IsPinned(entry) == isPinned)
            {
                return;
            }
            TabPinningEventArgs pinning = new(entry.Key, isPinned);
            await PinChanging.InvokeAsync(pinning).ConfigureAwait(true);
            if (pinning.Cancel || IsDisposed)
            {
                return;
            }
            int selectedBefore = CurrentIndex;
            _pinOverrides[entry.Key] = isPinned;
            ComputeView();
            if (selectedBefore != CurrentIndex && SelectedIndexChanged.HasDelegate)
            {
                await SelectedIndexChanged.InvokeAsync(CurrentIndex).ConfigureAwait(true);
            }
            await PinnedChanged.InvokeAsync(new TabPinnedEventArgs(entry.Key, isPinned)).ConfigureAwait(true);
            StateHasChanged();
        }

        #endregion

        #region reorder

        /// <summary>
        /// Requests a reorder to the specified zero-based visible index through the normal cancellable
        /// reorder flow. The index must remain in the same pinned or unpinned group.
        /// </summary>
        /// <param name="itemId">The stable ID of the tab.</param>
        /// <param name="newIndex">The zero-based rendered destination index.</param>
        /// <returns>A task that completes when the reorder flow has finished.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="itemId"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="itemId"/> is not a rendered tab.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="newIndex"/> is outside the item's pin group.</exception>
        /// <exception cref="InvalidOperationException">Reordering is not enabled.</exception>
        public async ValueTask ReorderAsync(string itemId, int newIndex)
        {
            ArgumentNullException.ThrowIfNull(itemId);
            EnsureEnabled(AllowReorder, nameof(AllowReorder));
            TabEntry entry = FindView(itemId) ?? throw new ArgumentException($"No rendered tab has the ID '{itemId}'.", nameof(itemId));
            (int start, int end) = GroupRange(entry);
            if (newIndex < start || newIndex > end)
            {
                throw new ArgumentOutOfRangeException(nameof(newIndex), newIndex, "The destination is outside the tab's pinned or unpinned group.");
            }
            await RequestReorderAsync(entry, newIndex).ConfigureAwait(true);
        }

        private (int Start, int End) GroupRange(TabEntry entry)
        {
            int pinnedCount = _view.Count(IsPinned);
            return IsPinned(entry) ? (0, pinnedCount - 1) : (pinnedCount, _view.Count - 1);
        }

        internal async Task RequestReorderAsync(TabEntry entry, int newIndex)
        {
            int oldIndex = ViewIndex(entry.Key);
            if (oldIndex == newIndex || oldIndex < 0)
            {
                return;
            }
            TabReorderingEventArgs reordering = new(entry.Key, oldIndex, newIndex);
            await Reordering.InvokeAsync(reordering).ConfigureAwait(true);
            if (reordering.Cancel || IsDisposed)
            {
                return;
            }
            int selectedBefore = CurrentIndex;
            List<string> order = _view.ConvertAll(item => item.Key);
            order.RemoveAt(oldIndex);
            order.Insert(newIndex, entry.Key);
            _order = order;
            ComputeView();
            if (selectedBefore != CurrentIndex && SelectedIndexChanged.HasDelegate)
            {
                await SelectedIndexChanged.InvokeAsync(CurrentIndex).ConfigureAwait(true);
            }
            await Reordered.InvokeAsync(new TabReorderedEventArgs(order.AsReadOnly(), entry.Key, oldIndex, newIndex)).ConfigureAwait(true);
            StateHasChanged();
        }

        private async Task MoveByKeyboardAsync(string key, int step)
        {
            TabEntry? entry = FindView(key);
            if (entry is null)
            {
                return;
            }
            (int start, int end) = GroupRange(entry);
            int target = ViewIndex(key) + step;
            if (target < start || target > end)
            {
                return;
            }
            await RequestReorderAsync(entry, target).ConfigureAwait(true);
            RequestFocus(key);
            StateHasChanged();
        }

        internal void OnDragStart(string key)
        {
            _dragKey = key;
        }

        internal void OnDragEnter(string key)
        {
            _dropKey = key;
        }

        internal void OnDragEnd()
        {
            _dragKey = null;
            _dropKey = null;
        }

        /// <summary>Returns whether dropping the dragged tab on the entry stays inside its pin group.</summary>
        internal bool IsValidDrop(TabEntry target)
        {
            TabEntry? dragged = FindView(_dragKey);
            return dragged is not null && IsPinned(dragged) == IsPinned(target);
        }

        internal async Task OnDropAsync(string key)
        {
            TabEntry? dragged = FindView(_dragKey);
            TabEntry? target = FindView(key);
            _dragKey = null;
            _dropKey = null;
            if (dragged is null || target is null || !AllowReorder || IsPinned(dragged) != IsPinned(target))
            {
                StateHasChanged();
                return;
            }
            await RequestReorderAsync(dragged, ViewIndex(target.Key)).ConfigureAwait(true);
            RequestFocus(dragged.Key);
            StateHasChanged();
        }

        #endregion

        #region menus

        internal List<MenuEntry> MenuEntries()
        {
            List<MenuEntry> entries = [];
            if (_menuKind == MenuKind.Overflow)
            {
                foreach (TabEntry entry in _view.Where(item => IsOverflowed(item.Key)))
                {
                    entries.Add(new MenuEntry { Label = entry.HeaderText, Command = "select", TabKey = entry.Key });
                }
                return entries;
            }
            TabEntry? tab = FindView(_menuTabKey);
            if (_menuKind != MenuKind.Actions || tab is null)
            {
                return entries;
            }
            if (AllowPin && !tab.Disabled)
            {
                entries.Add(IsPinned(tab)
                    ? new MenuEntry { Label = Format("Tab_Unpin", "Unpin {0}", tab.HeaderText), Command = "unpin", TabKey = tab.Key }
                    : new MenuEntry { Label = Format("Tab_Pin", "Pin {0}", tab.HeaderText), Command = "pin", TabKey = tab.Key });
            }
            if (AllowReorder)
            {
                (int start, int end) = GroupRange(tab);
                int index = ViewIndex(tab.Key);
                if (index > start)
                {
                    entries.Add(new MenuEntry { Label = GetString("Tab_MoveBackward", "Move backward"), Command = "back", TabKey = tab.Key });
                }
                if (index < end)
                {
                    entries.Add(new MenuEntry { Label = GetString("Tab_MoveForward", "Move forward"), Command = "forward", TabKey = tab.Key });
                }
            }
            if (IsClosable(tab))
            {
                entries.Add(new MenuEntry { Label = Format("Tab_Close", "Close {0}", tab.HeaderText), Command = "close", TabKey = tab.Key });
            }
            return entries;
        }

        internal void OpenActionsMenu(string key)
        {
            _menuKind = MenuKind.Actions;
            _menuTabKey = key;
            MenuFocusIndex = 0;
            _menuFocusPending = MenuEntries().Count > 0;
            if (!_menuFocusPending)
            {
                _menuKind = MenuKind.None;
                _menuTabKey = null;
            }
            StateHasChanged();
        }

        internal void ToggleOverflowMenu()
        {
            if (_menuKind == MenuKind.Overflow)
            {
                CloseMenu(returnFocus: false);
                return;
            }
            OpenOverflowMenu(first: true);
        }

        private void OpenOverflowMenu(bool first)
        {
            _menuKind = MenuKind.Overflow;
            _menuTabKey = null;
            int count = MenuEntries().Count;
            MenuFocusIndex = first ? 0 : Math.Max(0, count - 1);
            _menuFocusPending = count > 0;
            StateHasChanged();
        }

        internal void OnOverflowTriggerKeyDown(KeyboardEventArgs args)
        {
            if (args.Key == "ArrowDown")
            {
                OpenOverflowMenu(first: true);
            }
            else if (args.Key == "ArrowUp")
            {
                OpenOverflowMenu(first: false);
            }
        }

        internal void CloseMenu(bool returnFocus)
        {
            MenuKind kind = _menuKind;
            string? tabKey = _menuTabKey;
            _menuKind = MenuKind.None;
            _menuTabKey = null;
            if (returnFocus)
            {
                if (kind == MenuKind.Overflow)
                {
                    _overflowTriggerFocusPending = true;
                }
                else if (tabKey is not null)
                {
                    RequestFocus(tabKey);
                }
            }
            StateHasChanged();
        }

        /// <remarks>Enter and Space reach <see cref="InvokeMenuAsync"/> through the native button click.</remarks>
        internal void OnMenuKeyDown(KeyboardEventArgs args, int index)
        {
            int count = MenuEntries().Count;
            switch (args.Key)
            {
                case "ArrowDown":
                    FocusMenuItem((index + 1) % count);
                    break;
                case "ArrowUp":
                    FocusMenuItem((index - 1 + count) % count);
                    break;
                case "Home":
                    FocusMenuItem(0);
                    break;
                case "End":
                    FocusMenuItem(count - 1);
                    break;
                case "Escape":
                    CloseMenu(returnFocus: true);
                    break;
                case "Tab":
                    CloseMenu(returnFocus: false);
                    break;
                default:
                    break;
            }
        }

        /// <summary>Index of the menu item that receives focus after the next render.</summary>
        internal int MenuFocusIndex { get; private set; }

        private void FocusMenuItem(int index)
        {
            MenuFocusIndex = index;
            _menuFocusPending = true;
            StateHasChanged();
        }

        internal async Task InvokeMenuAsync(int index)
        {
            List<MenuEntry> entries = MenuEntries();
            if (index < 0 || index >= entries.Count)
            {
                return;
            }
            MenuEntry chosen = entries[index];
            MenuKind kind = _menuKind;
            _menuKind = MenuKind.None;
            _menuTabKey = null;
            TabEntry? tab = FindView(chosen.TabKey);
            if (tab is null)
            {
                StateHasChanged();
                return;
            }
            switch (chosen.Command)
            {
                case "select":
                    bool accepted = await RequestSelectAsync(tab.Key, focus: true, writeUrl: true).ConfigureAwait(true);
                    if (!accepted && kind == MenuKind.Overflow && tab.Key != _selectedKey)
                    {
                        _overflowTriggerFocusPending = true;
                    }
                    break;
                case "pin":
                case "unpin":
                    await RequestPinAsync(tab, chosen.Command == "pin").ConfigureAwait(true);
                    RequestFocus(tab.Key);
                    break;
                case "back":
                    await MoveByKeyboardAsync(tab.Key, -1).ConfigureAwait(true);
                    break;
                case "forward":
                    await MoveByKeyboardAsync(tab.Key, 1).ConfigureAwait(true);
                    break;
                case "close":
                    await RequestCloseAsync(tab.Key, fromUi: true).ConfigureAwait(true);
                    break;
                default:
                    break;
            }
            StateHasChanged();
        }

        private async Task ApplyMenuFocusAsync()
        {
            if (_menuKind != MenuKind.Overflow)
            {
                _overflowPopupShown = false;
            }
            if (_menuFocusPending && _menuKind != MenuKind.None && (_menuKind != MenuKind.Overflow || _overflowPopupShown))
            {
                _menuFocusPending = false;
                if (_menuRefs.TryGetValue(MenuFocusIndex, out ElementReference element))
                {
                    await FocusElementAsync(element).ConfigureAwait(true);
                }
            }
            if (_overflowTriggerFocusPending)
            {
                _overflowTriggerFocusPending = false;
                if (_overflowButton is not null)
                {
                    await FocusElementAsync(_overflowButton.ButtonElement).ConfigureAwait(true);
                }
            }
        }

        #endregion

        private static void EnsureEnabled(bool enabled, string parameter)
        {
            if (!enabled)
            {
                throw new InvalidOperationException($"This operation requires {parameter} to be true.");
            }
        }
    }
}
