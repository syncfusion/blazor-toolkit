using System.ComponentModel;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        #region Activation

        /// <summary>
        /// Runs the activation contract: OnItemClick, then ActiveItemChanged for a different item, then built-in navigation
        /// (TBC-NAV-010–TBC-NAV-014, TBC-ACTIVE-007). A callback failure stops the later steps and is not caught.
        /// </summary>
        private async Task OnItemActivatedAsync(int index, MouseEventArgs e, bool fromMenu)
        {
            if (IsDisposed || index < 0 || index >= _items.Count)
            {
                return;
            }
            // Modified or non-primary activation stays native: no callback, no state change, no NavigateTo (TBC-NAV-014).
            if (e.Button != 0 || e.CtrlKey || e.MetaKey || e.ShiftKey || e.AltKey)
            {
                return;
            }
            if (IsItemDisabled(index))
            {
                return;
            }

            BreadcrumbItem item = _items[index];
            bool wasActive = index == _activeIndex;
            BreadcrumbItemClickEventArgs args = new() { Item = item, Index = index, IsActiveItem = wasActive };
            await OnItemClick.InvokeAsync(args).ConfigureAwait(true);

            bool navigated = false;
            if (!args.Cancel)
            {
                if (!wasActive)
                {
                    if (ActiveItemChanged.HasDelegate)
                    {
                        await ActiveItemChanged.InvokeAsync(BreadcrumbActiveResolver.ValueOf(item)).ConfigureAwait(true);
                    }
                    else
                    {
                        _internalActiveIndex = index;
                        ComputeLayout();
                    }
                }
                if (EnableNavigation && !string.IsNullOrEmpty(item.Url) && (!wasActive || EnableActiveItemNavigation))
                {
                    // An invalid consumer URL throws here and is not caught (TBC-RM-004).
                    Navigation.NavigateTo(item.Url);
                    navigated = true;
                }
            }

            if (fromMenu && _open)
            {
                FocusIntent focus = navigated
                    ? FocusIntent.None
                    : _layout.Control == BreadcrumbOverflowControl.None
                        ? FocusIntent.PreviousVisibleInteractive
                        : FocusIntent.Trigger;
                await RequestAsync(false, BreadcrumbOverflowCloseReason.ItemActivated, focus).ConfigureAwait(true);
            }
        }

        #endregion

        #region Overflow interaction

        private async Task OnTriggerClickAsync(MouseEventArgs e)
        {
            if (IsDisposed || _disabled)
            {
                return;
            }
            if (_open)
            {
                await RequestAsync(false, BreadcrumbOverflowCloseReason.TriggerClick, FocusIntent.None).ConfigureAwait(true);
            }
            else
            {
                FocusIntent focus = _mode == BreadcrumbOverflowMode.Menu ? FocusIntent.FirstMenuItem : FocusIntent.FirstRevealed;
                await RequestAsync(true, BreadcrumbOverflowCloseReason.TriggerClick, focus).ConfigureAwait(true);
            }
        }

        private async Task OnTriggerKeyDownAsync(KeyboardEventArgs e)
        {
            if (IsDisposed || _disabled)
            {
                return;
            }
            // Enter and Space reach the click handler natively; the arrows open the menu (TBC-KBD-008).
            if (e.Key is "ArrowDown" or "ArrowUp")
            {
                bool last = e.Key == "ArrowUp";
                if (_open)
                {
                    _menuFocusPosition = last ? LastEnabledPosition() : FirstEnabledPosition();
                    RequestRender();
                    await FocusMenuItemAsync().ConfigureAwait(true);
                }
                else
                {
                    await RequestAsync(true, BreadcrumbOverflowCloseReason.Programmatic, last ? FocusIntent.LastMenuItem : FocusIntent.FirstMenuItem).ConfigureAwait(true);
                }
            }
        }

        private Task OnRootKeyDownAsync(KeyboardEventArgs e)
        {
            return e.Key == "Escape" ? OnEscapeAsync() : Task.CompletedTask;
        }

        /// <summary>
        /// Called by the browser for Escape while overflow is open; the script also stops the key so an enclosing Dialog
        /// stays open (TBC-OVF-021).
        /// </summary>
        /// <returns>A task that completes when the close request has run.</returns>
        /// <exclude />
        [JSInvokable]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Task OnEscapeFromScriptAsync()
        {
            return IsDisposed ? Task.CompletedTask : InvokeAsync(OnEscapeAsync);
        }

        private async Task OnEscapeAsync()
        {
            if (IsDisposed || !_open)
            {
                return;
            }
            if (_mode == BreadcrumbOverflowMode.Menu)
            {
                await RequestAsync(false, BreadcrumbOverflowCloseReason.Escape, FocusIntent.Trigger).ConfigureAwait(true);
                return;
            }
            // Collapsed: move focus off a middle item before it is hidden; otherwise keep focus (TBC-OVF-007, TBC-KBD-005).
            bool focusInRevealedItem = _focusInOverflow;
            await RequestAsync(false, BreadcrumbOverflowCloseReason.Escape, focusInRevealedItem ? FocusIntent.Trigger : FocusIntent.None).ConfigureAwait(true);
        }

        private async Task OnMenuKeyDownAsync(KeyboardEventArgs e)
        {
            if (IsDisposed || !_open)
            {
                return;
            }
            switch (e.Key)
            {
                case "ArrowDown":
                    _menuFocusPosition = NextEnabledPosition(_menuFocusPosition, 1);
                    break;
                case "ArrowUp":
                    _menuFocusPosition = NextEnabledPosition(_menuFocusPosition, -1);
                    break;
                case "Home":
                    _menuFocusPosition = FirstEnabledPosition();
                    break;
                case "End":
                    _menuFocusPosition = LastEnabledPosition();
                    break;
                case "Tab":
                    // Focus is never trapped: the browser moves on from the menu's place after the trigger (TBC-KBD-010).
                    await RequestAsync(false, BreadcrumbOverflowCloseReason.Tab, FocusIntent.None).ConfigureAwait(true);
                    return;
                case "Escape":
                    await OnEscapeAsync().ConfigureAwait(true);
                    return;
                default:
                    return;
            }
            RequestRender();
            await FocusMenuItemAsync().ConfigureAwait(true);
        }

        private int FirstEnabledPosition()
        {
            for (int i = 0; i < _layout.Hidden.Count; i++)
            {
                if (!IsItemDisabled(_layout.Hidden[i]))
                {
                    return i;
                }
            }
            return 0;
        }

        private int LastEnabledPosition()
        {
            for (int i = _layout.Hidden.Count - 1; i >= 0; i--)
            {
                if (!IsItemDisabled(_layout.Hidden[i]))
                {
                    return i;
                }
            }
            return 0;
        }

        /// <summary>The next enabled menu position in <paramref name="step"/> direction, wrapping (TBC-KBD-009).</summary>
        private int NextEnabledPosition(int from, int step)
        {
            int count = _layout.Hidden.Count;
            for (int n = 1; n <= count; n++)
            {
                int candidate = (((from + (step * n)) % count) + count) % count;
                if (!IsItemDisabled(_layout.Hidden[candidate]))
                {
                    return candidate;
                }
            }
            return from;
        }

        private Task FocusMenuItemAsync()
        {
            return _menuFocusPosition < _layout.Hidden.Count
                ? FocusByIdAsync(MenuItemId(_layout.Hidden[_menuFocusPosition]))
                : Task.CompletedTask;
        }

        private async Task FocusFirstRevealedAsync()
        {
            if (_interactive)
            {
                await InvokeModuleAsync("focusFirstRevealed", _rootElement).ConfigureAwait(true);
            }
        }

        private async Task FocusPreviousVisibleInteractiveAsync()
        {
            for (int position = _layout.Visible.Count - 1; position >= 0; position--)
            {
                int index = _layout.Visible[position];
                if (index >= _activeIndex)
                {
                    continue;
                }

                BreadcrumbElement element = ElementFor(index);
                if (element is BreadcrumbElement.Link or BreadcrumbElement.Button)
                {
                    await FocusByIdAsync(ElementId(index)).ConfigureAwait(true);
                    return;
                }
            }
        }

        private Task FocusByIdAsync(string id)
        {
            return _interactive ? InvokeModuleAsync("focusById", id) : Task.CompletedTask;
        }

        #endregion
    }
}
