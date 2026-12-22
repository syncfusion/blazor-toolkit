using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit.Internal;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfList<TItem>
    {
        private void OnItemClickAsync(ListRow<TItem> row, MouseEventArgs args)
        {
            Activate(row, args);
        }

        private void OnItemFocus(ListRow<TItem> row)
        {
            if (CanActivate(row))
            {
                SetFocusedRow(row);
            }
        }

        private void OnItemBlur()
        {
            _hasItemFocus = false;
        }

        private void OnRootPointerDown(PointerEventArgs _)
        {
            _hasItemFocus = false;
        }

        private async Task OnTemplateClickAsync(ListRow<TItem> row, MouseEventArgs args)
        {
            if (!CanActivate(row) || await IsInteractiveTemplateClickAsync(row, args).ConfigureAwait(true))
            {
                return;
            }

            Activate(row, args);
        }

        private void Activate(ListRow<TItem> row, MouseEventArgs args)
        {
            if (!CanActivate(row))
            {
                return;
            }

            SetFocusedRow(row);
            if (SelectionMode != ListSelectionMode.None && !row.Disabled)
            {
                bool toggle = args.CtrlKey || args.MetaKey || (SelectionMode == ListSelectionMode.Multiple && !args.ShiftKey);
                CommitSelectionAsync(NextSelection(row, args.ShiftKey, toggle));
            }

            if (OnItemClick.HasDelegate)
            {
                OnItemClick.InvokeAsync(new ListItemClickEventArgs<TItem>
                {
                    Item = row.Item,
                    OriginalArgs = args,
                    IsSelected = State.IsSelected(row.Item),
                    IsChecked = State.IsChecked(row.Item)
                }).GetAwaiter().GetResult();
            }
        }

        private void OnCheckAsync(ListRow<TItem> row, Microsoft.AspNetCore.Components.ChangeEventArgs args)
        {
            if (!CanActivate(row) || row.Disabled || CheckMode == ListCheckMode.None)
            {
                return;
            }

            bool next = args.Value is bool boxed ? boxed : !State.IsChecked(row.Item);
            IReadOnlyList<TItem> checks = next
                ? [.. State.Checked, row.Item]
                : [.. State.Checked.Where(item => !_identity.KeysEqual(_identity.Key(item), row.Key))];
            State.ReplaceChecks(checks);
            _persistenceDirty = true;
            if (_checkControlled)
            {
                _checkSnapshot = checks;
            }
            if (CheckedValuesChanged.HasDelegate)
            {
                CheckedValuesChanged.InvokeAsync(checks).GetAwaiter().GetResult();
            }
        }

        private async Task OnExpandAsync(string expandKey)
        {
            ListRow<TItem>? row = _rows.FirstOrDefault(candidate => candidate.ExpandKey == expandKey);
            if (row is null || !CanActivate(row))
            {
                return;
            }

            bool expanding = !_expanded.Contains(expandKey);
            _ = expanding ? _expanded.Add(expandKey) : _expanded.Remove(expandKey);
            row.Expanded = expanding;
            await InvokeAsync(StateHasChanged).ConfigureAwait(false);
        }

        private async Task OnKeyDownAsync(KeyboardEventArgs args)
        {
            if (!ShowItems || Disabled || _rows.Count == 0)
            {
                return;
            }

            if (args.AltKey && (args.Key == "ArrowDown" || args.Key == "ArrowUp"))
            {
                if (DragEnabled)
                {
                    if (FocusedRow() is null && _rows.Count > 0)
                    {
                        SetFocusedRow(_rows.First(row => !row.Disabled));
                    }

                    await MoveFocusedAsync(args.Key == "ArrowDown" ? 1 : -1, reorder: true, args.ShiftKey).ConfigureAwait(false);
                }

                return;
            }

            switch (args.Key)
            {
                case "ArrowDown":
                    await MoveFocusedAsync(1, reorder: false, args.ShiftKey).ConfigureAwait(false);
                    break;
                case "ArrowUp":
                    await MoveFocusedAsync(-1, reorder: false, args.ShiftKey).ConfigureAwait(false);
                    break;
                case "ArrowRight":
                    if (HasNestedItems && _focusedKey is not null)
                    {
                        ListRow<TItem>? expandable = FocusedRow();
                        if (expandable is not null && expandable.HasChildren)
                        {
                            bool rtl = await IsRtlAsync().ConfigureAwait(true);
                            if ((!rtl && !expandable.Expanded) || (rtl && expandable.Expanded))
                            {
                                await OnExpandAsync(expandable.ExpandKey).ConfigureAwait(true);
                            }
                        }
                    }

                    break;
                case "ArrowLeft":
                    if (HasNestedItems && _focusedKey is not null)
                    {
                        ListRow<TItem>? collapsible = FocusedRow();
                        if (collapsible is not null && collapsible.HasChildren)
                        {
                            bool rtl = await IsRtlAsync().ConfigureAwait(true);
                            if ((rtl && !collapsible.Expanded) || (!rtl && collapsible.Expanded))
                            {
                                await OnExpandAsync(collapsible.ExpandKey).ConfigureAwait(true);
                            }
                        }
                    }

                    break;
                case "Home":
                    SetFocusedRow(KeyboardRows[0]);
                    break;
                case "End":
                    SetFocusedRow(KeyboardRows[^1]);
                    break;
                case "Enter":
                    ListRow<TItem>? current = FocusedRow();
                    if (current is not null)
                    {
                        Activate(current, new MouseEventArgs());
                    }

                    break;
                case " ":
                    ListRow<TItem>? checkedRow = FocusedRow();
                    if (checkedRow is not null)
                    {
                        if (CheckMode != ListCheckMode.None)
                        {
                            if (CanActivate(checkedRow))
                            {
                                bool next = !State.IsChecked(checkedRow.Item);
                                OnCheckAsync(checkedRow, new Microsoft.AspNetCore.Components.ChangeEventArgs
                                {
                                    Value = next
                                });
                                _announcement = $"{checkedRow.Text} {LocalizedText(next ? "Checked" : "Unchecked", next ? "checked" : "unchecked")}";
                            }
                        }
                        else
                        {
                            Activate(checkedRow, new MouseEventArgs());
                        }
                    }
                    break;
                case "Escape":
                    ClearSelectionAsync();
                    break;
                default:
                    break;
            }
        }

        internal Task HandleCheckboxKeyDownAsync(KeyboardEventArgs args)
        {
            return args.Key == " " ? Task.CompletedTask : OnKeyDownAsync(args);
        }

        private async Task MoveFocusedAsync(int delta, bool reorder, bool shift = false)
        {
            List<ListRow<TItem>> navigationRows = reorder ? _rows : KeyboardRows;
            ListRow<TItem>? current = FocusedRow() ?? navigationRows.FirstOrDefault(row => !row.Disabled);
            if (current is null)
            {
                return;
            }

            int index = navigationRows.IndexOf(current);
            int next = index;
            do
            {
                next = Math.Clamp(next + delta, 0, navigationRows.Count - 1);
            }
            while (next != index && navigationRows[next].Disabled && next != (delta > 0 ? navigationRows.Count - 1 : 0));

            if (navigationRows[next].Disabled)
            {
                return;
            }
            if (reorder)
            {
                await ReorderAsync(current, navigationRows[next]).ConfigureAwait(false);
                return;
            }

            ListRow<TItem> nextRow = navigationRows[next];
            SetFocusedRow(nextRow);
            if (SelectionMode == ListSelectionMode.Single)
            {
                bool wasSelected = State.IsSelected(nextRow.Item);
                CommitSelectionAsync(State.NextSingle(nextRow.Item));
                if (!wasSelected && State.IsSelected(nextRow.Item))
                {
                    _announcement = LocalizedText(
                        "List_ItemSelected",
                        "{0} selected, item {1}",
                        nextRow.Text,
                        nextRow.Position);
                }
            }
            else if (SelectionMode == ListSelectionMode.Multiple && shift)
            {
                IReadOnlyList<TItem> range = State.Extend(navigationRows, current.Item, navigationRows[next].Item);
                List<TItem> merged = [.. State.Selected];
                foreach (TItem item in range)
                {
                    if (!merged.Any(candidate => _identity.KeysEqual(_identity.Key(candidate), _identity.Key(item))))
                    {
                        merged.Add(item);
                    }
                }

                CommitSelectionAsync(merged);
            }

            _ = await InvokeListAsync("focus", RootId, RowKey(nextRow)).ConfigureAwait(false);
        }

        private void OnPointerDown(ListRow<TItem> row, PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                ClearPendingDrag();
                return;
            }

            if (!DragEnabled || !CanActivate(row) || args.Button != 0)
            {
                ClearPendingDrag();
                return;
            }

            _dragPendingKey = row.Key;
            _dragPendingRow = row;
            _dragPendingPointerX = args.ClientX;
            _dragPendingPointerY = args.ClientY;
            _dragSourceKey = null;
            _dragTargetKey = null;
            _dragPreviewRow = null;
        }

        private async Task UpdateDragPointerPositionAsync(PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await TryActivatePendingDragAsync(args.ClientX, args.ClientY).ConfigureAwait(false);
            DragCoordinator.UpdatePointer(args.ClientX, args.ClientY);
            if (_dragSourceKey is null)
            {
                return;
            }

            _dragPointerX = args.ClientX;
            _dragPointerY = args.ClientY;
        }

        private void OnCoordinatorChanged()
        {
            if (IsDisposed)
            {
                return;
            }

            if (DragCoordinator.Current is { IsTouch: true })
            {
                return;
            }

            _ = InvokeAsync(() =>
            {
                if (DragCoordinator.Current is null)
                {
                    ClearDragFeedback();
                }
                else
                {
                    if (_dragSourceKey is not null && ReferenceEquals(DragCoordinator.Current.Source, this))
                    {
                        _dragPointerX = DragCoordinator.Current.PointerX;
                        _dragPointerY = DragCoordinator.Current.PointerY;
                    }

                    StateHasChanged();
                }
            });
        }

        private ListDragSession? ExternalSession()
        {
            ListDragSession? session = DragCoordinator.Current;
            return session is not null
                && !ReferenceEquals(session.Source, this)
                && DragEnabled
                && !Disabled
                && ShowItems
                && DragCoordinator.TryGetItems<TItem>(out _)
                    ? session
                    : null;
        }

        private List<TItem> BuildDragBatch(ListRow<TItem> primary)
        {
            if (SelectionMode != ListSelectionMode.Multiple || !State.IsSelected(primary.Item))
            {
                return [primary.Item];
            }

            List<TItem> batch = [];
            foreach (ListRow<TItem> candidate in KeyboardRows)
            {
                if (ReferenceEquals(candidate, primary)
                    || _identity.KeysEqual(candidate.Key, primary.Key)
                    || (!candidate.Disabled && State.IsSelected(candidate.Item)))
                {
                    batch.Add(candidate.Item);
                }
            }

            return batch.Count == 0 ? [primary.Item] : batch;
        }

        private async Task TryActivatePendingDragAsync(double clientX, double clientY)
        {
            if (_dragPendingKey is null || _dragPendingRow is null)
            {
                return;
            }

            double deltaX = clientX - _dragPendingPointerX;
            double deltaY = clientY - _dragPendingPointerY;
            if (Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY)) < DragActivationThreshold)
            {
                return;
            }

            object? sourceKey = _dragPendingKey;
            ListRow<TItem> source = _dragPendingRow;
            _ = await ActivatePendingDragAsync(source, sourceKey, clientX, clientY, watchDocumentEnd: true).ConfigureAwait(false);
        }

        private async Task<bool> ActivatePendingDragAsync(
            ListRow<TItem> source,
            object? sourceKey,
            double clientX,
            double clientY,
            bool watchDocumentEnd,
            bool isTouch = false)
        {
            List<TItem> batch = BuildDragBatch(source);
            _dragSourceKey = sourceKey;
            _dragPreviewRow = source;
            _dragBatch = batch;
            _dragPointerX = clientX;
            _dragPointerY = clientY;
            ClearPendingDrag();
            if (DragStart.HasDelegate)
            {
                ListDragStartEventArgs<TItem> start = new() { Item = source.Item, Items = batch, Key = sourceKey };
                try
                {
                    await DragStart.InvokeAsync(start).ConfigureAwait(false);
                }
                catch
                {
                    ClearDragFeedback();
                    throw;
                }

                if (start.Cancel)
                {
                    ClearDragFeedback();
                    return false;
                }
            }

            List<object?> keys = [.. batch.Select(_identity.Key)];
            DragCoordinator.Begin(this, batch, keys, Math.Max(0, batch.IndexOf(source.Item)), clientX, clientY, isTouch);
            if (watchDocumentEnd)
            {
                await WatchDragEndAsync().ConfigureAwait(false);
            }
            else if (isTouch)
            {
                StateHasChanged();
            }

            return true;
        }

        /// <exclude />
        [JSInvokable]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public async Task<bool> OnTouchDragStartAsync(string key, double clientX, double clientY)
        {
            if (!DragEnabled)
            {
                return false;
            }

            ListRow<TItem>? source = _rows.FirstOrDefault(candidate =>
                string.Equals(RowKey(candidate), key, StringComparison.Ordinal));
            if (source is null || !CanActivate(source))
            {
                return false;
            }

            bool started = false;
            await InvokeAsync(async () =>
            {
                started = await ActivatePendingDragAsync(
                source,
                source.Key,
                clientX,
                clientY,
                watchDocumentEnd: false,
                isTouch: true).ConfigureAwait(false);
            }).ConfigureAwait(false);
            return started;
        }

        /// <exclude />
        [JSInvokable]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public async Task OnTouchDragEndAsync(string? key, double clientX, double clientY)
        {
            await InvokeAsync(async () =>
            {
                DragCoordinator.UpdatePointer(clientX, clientY, notify: false);
                if (_dragSourceKey is not null)
                {
                    ListRow<TItem>? source = _rows.FirstOrDefault(candidate =>
                        _identity.KeysEqual(candidate.Key, _dragSourceKey));
                    ListRow<TItem>? targetRow = string.IsNullOrEmpty(key)
                        ? null
                        : _rows.FirstOrDefault(candidate =>
                            string.Equals(RowKey(candidate), key, StringComparison.Ordinal));

                    if (source is not null)
                    {
                        if (targetRow is not null)
                        {
                            await ReorderBatchAsync(source, targetRow).ConfigureAwait(false);
                        }
                        else
                        {
                            ClearDragFeedback();
                        }
                    }
                    else
                    {
                        ClearDragFeedback();
                    }

                    return;
                }

                ListDragSession? session = ExternalSession();
                if (session is null)
                {
                    ClearDragFeedback();
                    return;
                }

                ListRow<TItem>? target = string.IsNullOrEmpty(key)
                    ? null
                    : _rows.FirstOrDefault(candidate =>
                        string.Equals(RowKey(candidate), key, StringComparison.Ordinal));
                await ExternalDropAsync(session, target).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <exclude />
        [JSInvokable]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public void OnDocumentPointerUp()
        {
            _ = InvokeAsync(() =>
            {
                if (DragCoordinator.Current is { } session && ReferenceEquals(session.Source, this))
                {
                    DragCoordinator.End();
                    ClearDragFeedback();
                }
            });
        }

        private async Task WatchDragEndAsync()
        {
            if (JSRuntime is null || IsStaticServerRendering() || DotnetObjectReference is null)
            {
                return;
            }

            try
            {
                await EnsureListModuleAsync().ConfigureAwait(false);
                if (_listJsInProcessModule is not null)
                {
                    _listJsInProcessModule.InvokeVoid("watchDragEnd", DotnetObjectReference);
                }
                else if (_listJsModule is not null)
                {
                    await _listJsModule.InvokeVoidAsync("watchDragEnd", DotnetObjectReference).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException or ObjectDisposedException)
            {
                // Releasing outside every list is best-effort without interop; the next pointer event clears the drag.
            }
        }

        private void ClearPendingDrag()
        {
            _dragPendingKey = null;
            _dragPendingRow = null;
            _dragPendingPointerX = 0;
            _dragPendingPointerY = 0;
        }

        private async Task OnPointerMoveAsync(ListRow<TItem> row, PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            await TryActivatePendingDragAsync(args.ClientX, args.ClientY).ConfigureAwait(false);
            if (_dragSourceKey is null)
            {
                if (ExternalSession() is not null)
                {
                    _dragTargetKey = CanActivate(row) ? row.Key : null;
                    _emptyDropTarget = false;
                }

                return;
            }

            if (!DragEnabled || !CanActivate(row))
            {
                _dragTargetKey = null;
                return;
            }

            object? targetKey = _identity.KeysEqual(_dragSourceKey, row.Key) ? null : row.Key;
            bool sameTarget = _dragTargetKey is null
                ? targetKey is null
                : targetKey is not null && _identity.KeysEqual(_dragTargetKey, targetKey);
            if (sameTarget)
            {
                return;
            }

            _dragTargetKey = targetKey;
            _dragPointerX = args.ClientX;
            _dragPointerY = args.ClientY;
        }

        private void OnPointerLeave(ListRow<TItem> row)
        {
            if (_dragTargetKey is null || !_identity.KeysEqual(_dragTargetKey, row.Key))
            {
                return;
            }

            _dragTargetKey = null;
        }

        private void ClearDragFeedback(bool render = true)
        {
            bool hadActiveFeedback = _dragSourceKey is not null || _dragTargetKey is not null || _dragPreviewRow is not null || _emptyDropTarget;
            if (DragCoordinator.Current is { } session && ReferenceEquals(session.Source, this))
            {
                DragCoordinator.End();
            }

            if (!hadActiveFeedback && _dragPendingKey is null)
            {
                return;
            }

            _dragSourceKey = null;
            ClearPendingDrag();
            _dragTargetKey = null;
            _emptyDropTarget = false;
            _dragBatch = [];
            _dragPreviewRow = null;
            _dragPointerX = 0;
            _dragPointerY = 0;
            if (hadActiveFeedback && render)
            {
                StateHasChanged();
            }
        }

        private async Task OnPointerUpAsync(ListRow<TItem> row, PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            object? sourceKey = _dragSourceKey;
            if (sourceKey is null)
            {
                ListDragSession? session = args.Button == 0 && CanActivate(row) ? ExternalSession() : null;
                if (session is null)
                {
                    DragCoordinator.End();
                    ClearDragFeedback(render: false);
                    return;
                }

                await ExternalDropAsync(session, row).ConfigureAwait(false);
                return;
            }

            if (!DragEnabled || args.Button != 0)
            {
                ClearDragFeedback();
                return;
            }

            _dragTargetKey = row.Key;
            StateHasChanged();
            ListRow<TItem>? source = _rows.FirstOrDefault(candidate => _identity.KeysEqual(candidate.Key, sourceKey))
                ?? _rows.FirstOrDefault(candidate => _identity.KeysEqual(_identity.Key(candidate.Item), sourceKey));
            if (source is null)
            {
                ClearDragFeedback();
                return;
            }

            await ReorderBatchAsync(source, row).ConfigureAwait(false);
        }

        private void OnPointerCancel()
        {
            DragCoordinator.End();
            ClearDragFeedback();
        }

        private void OnRootPointerUp(PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (_dragSourceKey is not null || DragCoordinator.Current is not null)
            {
                DragCoordinator.End();
                ClearDragFeedback();
            }
        }

        private void OnEmptyPointerMove(PointerEventArgs args)
        {
            if (ExternalSession() is null)
            {
                return;
            }

            DragCoordinator.UpdatePointer(args.ClientX, args.ClientY);
            _emptyDropTarget = true;
        }

        private void OnEmptyPointerLeave()
        {
            if (!_emptyDropTarget)
            {
                return;
            }

            _emptyDropTarget = false;
        }

        private async Task OnEmptyPointerUpAsync(PointerEventArgs args)
        {
            if (string.Equals(args.PointerType, "touch", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ListDragSession? session = args.Button == 0 && BuildVisible().Count == 0 ? ExternalSession() : null;
            if (session is null)
            {
                OnRootPointerUp(args);
                return;
            }

            await ExternalDropAsync(session, null).ConfigureAwait(false);
        }

        private async Task ExternalDropAsync(ListDragSession session, ListRow<TItem>? target)
        {
            try
            {
                if (!DragCoordinator.TryGetItems<TItem>(out IReadOnlyList<TItem> items) || items.Count == 0)
                {
                    return;
                }

                List<object?> keys = [.. _rows.Select(row => row.Key)];
                int index = 0;
                if (target is not null)
                {
                    index = _rows.IndexOf(target);
                    if (index < 0)
                    {
                        return;
                    }

                    index++;
                }

                keys.InsertRange(index, session.Keys);
                TItem primary = items[Math.Clamp(session.PrimaryIndex, 0, items.Count - 1)];
                if (OnDrop.HasDelegate)
                {
                    ListDropEventArgs<TItem> drop = new()
                    {
                        Item = primary,
                        Items = items,
                        Target = target is null ? default! : target.Item,
                        HasTarget = target is not null,
                        IsExternal = true,
                        OrderedKeys = keys
                    };
                    await OnDrop.InvokeAsync(drop).ConfigureAwait(false);
                    if (drop.Cancel)
                    {
                        return;
                    }
                }

                DragCoordinator.End();
                ClearDragFeedback();
                if (Dropped.HasDelegate)
                {
                    await Dropped.InvokeAsync(new ListDroppedEventArgs<TItem>
                    {
                        Item = primary,
                        Items = items,
                        IsExternal = true,
                        OrderedKeys = keys
                    }).ConfigureAwait(false);
                }
            }
            finally
            {
                DragCoordinator.End();
                ClearDragFeedback();
            }
        }

        private async Task ReorderBatchAsync(ListRow<TItem> source, ListRow<TItem> target)
        {
            if (ReferenceEquals(source, target) || _identity.KeysEqual(source.Key, target.Key) || target.Disabled)
            {
                ClearDragFeedback();
                return;
            }

            List<int> indexes = [];
            foreach (TItem item in _dragBatch)
            {
                int position = _rows.FindIndex(candidate => ReferenceEquals(candidate.Item, item) || _identity.KeysEqual(candidate.Key, _identity.Key(item)));
                if (position < 0 || _rows[position].Disabled || !string.Equals(_rows[position].Group, target.Group, StringComparison.Ordinal))
                {
                    ClearDragFeedback();
                    return;
                }

                indexes.Add(position);
            }

            int boundary = _rows.IndexOf(target) + 1;
            int removedBefore = indexes.Count(position => position < boundary);
            List<object?> keys = [.. _rows.Select(row => row.Key)];
            List<object?> moved = [.. indexes.Select(position => keys[position])];
            foreach (int position in indexes.OrderByDescending(position => position))
            {
                keys.RemoveAt(position);
            }

            keys.InsertRange(boundary - removedBefore, moved);
            await CommitReorderAsync(source.Item, [.. _dragBatch], target.Item, keys).ConfigureAwait(false);
        }

        private async Task ReorderAsync(ListRow<TItem> source, ListRow<TItem> target)
        {
            if (!DragEnabled
                || ReferenceEquals(source, target)
                || target.Disabled
                || source.Disabled
                || source.Depth != target.Depth
                || !string.Equals(source.ParentExpandKey, target.ParentExpandKey, StringComparison.Ordinal)
                || !string.Equals(source.Group, target.Group, StringComparison.Ordinal))
            {
                ClearDragFeedback();
                return;
            }

            if (DragStart.HasDelegate)
            {
                ListDragStartEventArgs<TItem> start = new() { Item = source.Item, Items = [source.Item], Key = source.Key };
                await DragStart.InvokeAsync(start).ConfigureAwait(false);
                if (start.Cancel)
                {
                    ClearDragFeedback();
                    return;
                }
            }

            List<object?> keys = [.. _rows.Select(row => row.Key)];
            int from = _rows.IndexOf(source);
            int to = _rows.IndexOf(target);
            if (from < 0 || to < 0)
            {
                ClearDragFeedback();
                return;
            }

            object? key = keys[from];
            keys.RemoveAt(from);
            keys.Insert(to, key);
            string announcement = LocalizedText(
                "List_ItemMoved",
                "{0} moved to position {1} of {2}",
                source.Text,
                to + 1,
                _rows.Count);
            await CommitReorderAsync(source.Item, [source.Item], target.Item, keys, announcement).ConfigureAwait(false);
        }

        private async Task CommitReorderAsync(
            TItem primary,
            IReadOnlyList<TItem> items,
            TItem target,
            List<object?> keys,
            string? announcement = null)
        {
            try
            {
                if (OnDrop.HasDelegate)
                {
                    ListDropEventArgs<TItem> drop = new()
                    {
                        Item = primary,
                        Items = items,
                        Target = target,
                        OrderedKeys = keys
                    };
                    await OnDrop.InvokeAsync(drop).ConfigureAwait(false);
                    if (drop.Cancel)
                    {
                        return;
                    }
                }

                _displayOrder.Clear();
                _displayOrder.AddRange(keys);
                ClearDragFeedback(render: false);
                RebuildWindow(reorderCommitted: true);
                if (announcement is not null)
                {
                    _announcement = announcement;
                }

                _persistenceDirty = true;
                StateHasChanged();
                if (Dropped.HasDelegate)
                {
                    await Dropped.InvokeAsync(new ListDroppedEventArgs<TItem>
                    {
                        Item = primary,
                        Items = items,
                        OrderedKeys = keys
                    }).ConfigureAwait(false);
                }
            }
            finally
            {
                ClearDragFeedback();
            }
        }

        /// <summary>Clears the selection through the public event pipeline. No-op when selection mode is <see cref="ListSelectionMode.None"/>.</summary>
        public void ClearSelection()
        {
            ClearSelectionAsync();
        }

        /// <summary>Selects every enabled item when the mode is multiple. No-op otherwise.</summary>
        public void SelectAll()
        {
            SelectAllAsync();
        }

        /// <summary>Moves keyboard focus to the active item, or to the list root when selection is disabled.</summary>
        public async ValueTask FocusAsync()
        {
            string key = string.Empty;
            if (SelectionMode != ListSelectionMode.None)
            {
                ListRow<TItem>? active = FocusedRow() ?? KeyboardRows.FirstOrDefault(row => !row.Disabled);
                if (active is not null)
                {
                    SetFocusedRow(active);
                    key = KeyString(active.Key);
                    StateHasChanged();
                }
            }

            _ = await InvokeListAsync("focus", RootId, key).ConfigureAwait(false);
        }

        /// <summary>Scrolls the specified item into view, including an item that virtualization has not yet realized.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
        public ValueTask ScrollIntoViewAsync(TItem item)
        {
            return item is null
                ? throw new ArgumentNullException(nameof(item))
                : ScrollIntoViewCoreAsync(item);
        }

        private async ValueTask ScrollIntoViewCoreAsync(TItem item)
        {
            object? targetKey = _identity.Key(item);
            ListRow<TItem>? row = _rows.FirstOrDefault(candidate => _identity.KeysEqual(candidate.Key, targetKey))
                ?? _rows.FirstOrDefault(candidate => _identity.KeysEqual(_identity.Key(candidate.Item), targetKey));
            string key = KeyString(targetKey);
            if (row is not null)
            {
                SetFocusedRow(row);
                StateHasChanged();
                key = RowKey(row);
            }

            _ = await InvokeListAsync("scrollIntoView", RootId, key).ConfigureAwait(false);
        }

        private async ValueTask<bool> InvokeListAsync(string identifier, params object?[] args)
        {
            if (JSRuntime is null)
            {
                return false;
            }

            try
            {
                await EnsureListModuleAsync().ConfigureAwait(false);

                if (_listJsInProcessModule is not null)
                {
                    _listJsInProcessModule.InvokeVoid(identifier, args);
                    return true;
                }

                if (_listJsModule is not null)
                {
                    await _listJsModule.InvokeVoidAsync(identifier, args).ConfigureAwait(false);
                    return true;
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException or ObjectDisposedException)
            {
                // Focus and scroll are best-effort when no interactive runtime is available.
            }

            return false;
        }

        private async Task<bool> IsRtlAsync()
        {
            if (JSRuntime is null || IsStaticServerRendering())
            {
                return false;
            }

            try
            {
                await EnsureListModuleAsync().ConfigureAwait(false);
                if (_listJsModule is not null)
                {
                    return await _listJsModule.InvokeAsync<bool>("isRtl", RootId).ConfigureAwait(false);
                }

                if (_listJsInProcessModule is not null)
                {
                    return await _listJsInProcessModule.InvokeAsync<bool>("isRtl", RootId).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException or ObjectDisposedException)
            {
                // Direction detection is best-effort; unavailable interop preserves LTR behavior.
            }

            return false;
        }

        private async Task<bool> IsInteractiveTemplateClickAsync(ListRow<TItem> row, MouseEventArgs args)
        {
            if (JSRuntime is null || IsStaticServerRendering())
            {
                return false;
            }

            await EnsureListModuleAsync().ConfigureAwait(false);
            return await (_listJsModule is { } module
                ? InvokeInteractiveTemplateClickAsync(module, row, args)
                : _listJsInProcessModule is { } inProcessModule
                    ? InvokeInteractiveTemplateClickAsync(inProcessModule, row, args)
                    : throw new InvalidOperationException("The List JavaScript module is unavailable for template click handling.")).ConfigureAwait(false);
        }

        private async Task<bool> InvokeInteractiveTemplateClickAsync(
            IJSObjectReference module,
            ListRow<TItem> row,
            MouseEventArgs args)
        {
            return await module.InvokeAsync<bool>(
                "isInteractiveTemplateClick",
                RootId,
                RowKey(row),
                args.ClientX,
                args.ClientY,
                args.Detail).ConfigureAwait(false);
        }

        private async Task<bool> InvokeInteractiveTemplateClickAsync(
            IJSInProcessObjectReference module,
            ListRow<TItem> row,
            MouseEventArgs args)
        {
            return await module.InvokeAsync<bool>(
                "isInteractiveTemplateClick",
                RootId,
                RowKey(row),
                args.ClientX,
                args.ClientY,
                args.Detail).ConfigureAwait(false);
        }

        private async Task EnsureListModuleAsync()
        {
            if (_listJsModule is not null || _listJsInProcessModule is not null)
            {
                return;
            }

            JsModuleReference module = await ImportModuleAsync(
                "./_content/Syncfusion.Blazor.Toolkit/scripts/list.js",
                _listJsModule,
                _listJsInProcessModule).ConfigureAwait(false);
            _listJsModule = module.AsyncRef;
            _listJsInProcessModule = module.InProcessRef;
        }

        private void ClearSelectionAsync()
        {
            if (SelectionMode == ListSelectionMode.None || State.Selected.Count == 0)
            {
                return;
            }

            _ = InvokeAsync(() => CommitSelectionAsync([]));
        }

        private void SelectAllAsync()
        {
            if (SelectionMode != ListSelectionMode.Multiple)
            {
                return;
            }

            TItem[] next = [.. EnabledItemsForSelectAll()];
            _ = InvokeAsync(() => CommitSelectionAsync(next));
        }

        private IEnumerable<TItem> EnabledItemsForSelectAll()
        {
            Stack<(TItem Item, int Depth)> pending = new();
            foreach (TItem item in CurrentSource().Reverse())
            {
                pending.Push((item, 0));
            }

            while (pending.Count > 0)
            {
                (TItem item, int depth) = pending.Pop();
                if (!_identity.Disabled(item))
                {
                    yield return item;
                }

                if (depth >= ListIdentity<TItem>.MaximumDepth)
                {
                    continue;
                }

                IEnumerable<TItem>? children = _identity.Children(item);
                if (children is null)
                {
                    continue;
                }

                foreach (TItem child in children.Reverse())
                {
                    pending.Push((child, depth + 1));
                }
            }
        }

        private IReadOnlyList<TItem> NextSelection(ListRow<TItem> row, bool shift, bool toggle)
        {
            if (SelectionMode == ListSelectionMode.Single)
            {
                return State.NextSingle(row.Item);
            }

            if (shift && _anchorKey is not null)
            {
                ListRow<TItem>? anchor = _rows.FirstOrDefault(candidate => KeyString(candidate.Key) == _anchorKey)
                    ?? _rows.FirstOrDefault(candidate => KeyString(_identity.Key(candidate.Item)) == _anchorKey);
                if (anchor is not null)
                {
                    return State.Extend(_rows, anchor.Item, row.Item);
                }
            }

            return toggle || SelectionMode == ListSelectionMode.Multiple
                ? State.Toggle(row.Item)
                : State.NextSingle(row.Item);
        }

        private void CommitSelectionAsync(IReadOnlyList<TItem> next)
        {
            if (ReferenceEquals(next, State.Selected) || SameKeys(next, State.Selected))
            {
                return;
            }

            TItem[] added = [.. next.Where(item => !State.IsSelected(item))];
            TItem[] removed = [.. State.Selected.Where(item => !next.Any(candidate => _identity.KeysEqual(_identity.Key(candidate), _identity.Key(item))))];
            if (SelectionChanging.HasDelegate)
            {
                ListSelectionChangingEventArgs<TItem> changing = new()
                {
                    AddedItems = added,
                    RemovedItems = removed,
                    SelectedItems = next
                };
                SelectionChanging.InvokeAsync(changing).GetAwaiter().GetResult();
                if (changing.Cancel)
                {
                    return;
                }
            }

            TItem[] committed = [.. next];
            State.ReplaceSelection(committed);
            RefreshRows();
            _persistenceDirty = true;
            if (_selectionControlled)
            {
                _selectionSnapshot = committed;
            }

            StateHasChanged();
            if (SelectionMode == ListSelectionMode.Single)
            {
                if (SelectedValueChanged.HasDelegate)
                {
                    SelectedValueChanged.InvokeAsync(next.Count == 0 ? default : next[0]).GetAwaiter().GetResult();
                }
            }
            else if (SelectedValuesChanged.HasDelegate)
            {
                SelectedValuesChanged.InvokeAsync([.. next]).GetAwaiter().GetResult();
            }

            if (SelectionChanged.HasDelegate)
            {
                SelectionChanged.InvokeAsync(new ListSelectionChangedEventArgs<TItem>
                {
                    AddedItems = added,
                    RemovedItems = removed,
                    SelectedItems = next
                }).GetAwaiter().GetResult();
            }
        }

        private bool CanActivate(ListRow<TItem> row)
        {
            return ShowItems && !Disabled && !row.Disabled;
        }

        private void SetFocusedRow(ListRow<TItem> row)
        {
            _focusedKey = KeyString(row.Key);
            _focusedRow = row;
            _hasItemFocus = true;
            _anchorKey ??= _focusedKey;
        }

        private ListRow<TItem>? RowByKey(string? key)
        {
            if (_focusedRow is not null)
            {
                ListRow<TItem>? retained = _rows.FirstOrDefault(candidate =>
                    _identity.KeysEqual(candidate.Key, _focusedRow.Key)
                    || _identity.KeysEqual(_identity.Key(candidate.Item), _identity.Key(_focusedRow.Item)));
                if (retained is not null)
                {
                    return retained;
                }
            }

            return string.IsNullOrEmpty(key)
                ? null
                : _rows.FirstOrDefault(candidate => KeyString(candidate.Key) == key
                    || KeyString(_identity.Key(candidate.Item)) == key);
        }

        private ListRow<TItem>? FocusedRow()
        {
            return RowByKey(_focusedKey)
                ?? _rows.FirstOrDefault(row => !row.Disabled);
        }

        private static string KeyString(object? key)
        {
            return key?.ToString() ?? string.Empty;
        }

        private bool SameKeys(IReadOnlyList<TItem> left, IReadOnlyList<TItem> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            foreach (TItem item in left)
            {
                if (!right.Any(candidate => _identity.KeysEqual(_identity.Key(candidate), _identity.Key(item))))
                {
                    return false;
                }
            }

            return true;
        }

        private async Task ApplyFilterAsync(string? query, IReadOnlyList<TItem> source, int version)
        {
            ListFilteringEventArgs<TItem> args = new() { Query = query };
            await Filtering.InvokeAsync(args).ConfigureAwait(false);
            if (version != _filterVersion || args.Cancel)
            {
                return;
            }

            IReadOnlyList<TItem> result;
            if (args.Result is null)
            {
                result = BuiltInFilter(source, query);
            }
            else
            {
                ClearNestedFilterProjection(restoreExpansion: true);
                result = ListPipeline<TItem>.IntersectSource(args.Result, source, _identity.Value, Equals);
            }
            if (version != _filterVersion)
            {
                return;
            }

            _window = SortWindow(result);
            await InvokeAsync(StateHasChanged).ConfigureAwait(false);
        }

        private string PersistenceStorageKey => "List:" + Id + (string.IsNullOrEmpty(PersistenceKey) ? string.Empty : ":" + PersistenceKey);

        private async Task RestorePersistenceAsync()
        {
            _lastPersistenceId = Id;
            _lastPersistenceKey = PersistenceKey;
            _persistenceKeyChanged = false;
            _persistenceDirty = false;
            if (string.IsNullOrWhiteSpace(Id) || JSRuntime is null || IsStaticServerRendering())
            {
                return;
            }

            if (_baseJsModule is null)
            {
                return;
            }

            string? payload = await InvokeAsync<string?>(_baseJsModule, _baseJsInProcessModule!, "getLocalStorageItem", PersistenceStorageKey).ConfigureAwait(false);
            if (string.IsNullOrEmpty(payload))
            {
                return;
            }

            ApplyRestored(payload);
            await InvokeAsync(StateHasChanged).ConfigureAwait(false);
        }

        private async Task SavePersistenceAsync()
        {
            if (string.IsNullOrWhiteSpace(Id) || JSRuntime is null || IsStaticServerRendering() || _persistenceKeyChanged)
            {
                return;
            }

            string payload = BuildPersistencePayload();
            if (_baseJsModule is null)
            {
                return;
            }

            await InvokeVoidAsync(_baseJsModule, _baseJsInProcessModule, "setLocalStorageItem", PersistenceStorageKey, payload).ConfigureAwait(false);
            _persistenceDirty = false;
        }

        private string BuildPersistencePayload()
        {
            return "{\"selected\":" + JsonKeys(State.Selected)
                + ",\"checked\":" + JsonKeys(State.Checked)
                + ",\"focused\":" + JsonString(_focusedKey)
                + ",\"expanded\":" + JsonStrings(_expanded)
                + ",\"order\":" + JsonStrings(_displayOrder.Select(KeyString))
                + ",\"sort\":" + ((int)SortOrder).ToString(CultureInfo.InvariantCulture)
                + ",\"query\":" + JsonString(Query)
                + ",\"css\":" + JsonString(CssClass)
                + "}";
        }

        private string JsonKeys(IReadOnlyList<TItem> items)
        {
            List<string> keys = [];
            foreach (TItem item in items)
            {
                string key = KeyString(_identity.Key(item));
                if (key.Length > 0 || item is string)
                {
                    keys.Add(key);
                }
            }

            return JsonStrings(keys);
        }

        private static string JsonStrings(IEnumerable<string> values)
        {
            return "[" + string.Join(',', values.Select(value => JsonString(value))) + "]";
        }

        private static string JsonString(string? value)
        {
            return value is null ? "null" : "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        }

        private void ApplyRestored(string payload)
        {
            if (payload.Length == 0 || payload[0] != '{')
            {
                return;
            }

            List<TItem> selected = MatchStored(ReadArray(payload, "selected"));
            List<TItem> checks = MatchStored(ReadArray(payload, "checked"));
            if (selected.Count > 0 || payload.Contains("\"selected\"", StringComparison.Ordinal))
            {
                State.RestoreSelection(selected);
            }

            if (checks.Count > 0)
            {
                State.ReplaceChecks(checks);
            }

            string? focused = ReadString(payload, "focused");
            if (!string.IsNullOrEmpty(focused))
            {
                _focusedKey = focused;
            }

            foreach (string key in ReadArray(payload, "expanded"))
            {
                _ = _expanded.Add(key);
            }

            List<object?> order = MatchStoredOrder(ReadArray(payload, "order"));
            if (order.Count > 0)
            {
                _displayOrder.Clear();
                _displayOrder.AddRange(order);
                RebuildWindow();
            }
        }

        private List<object?> MatchStoredOrder(List<string> keys)
        {
            Dictionary<string, object?> sourceKeys = new(StringComparer.Ordinal);
            AddSourceKeys(CurrentSource(), sourceKeys, 0);

            List<object?> restored = [];
            foreach (string key in keys)
            {
                if (sourceKeys.TryGetValue(key, out object? sourceKey))
                {
                    restored.Add(sourceKey);
                }
            }

            return restored;
        }

        private void AddSourceKeys(IEnumerable<TItem> items, Dictionary<string, object?> keys, int depth)
        {
            if (depth > ListIdentity<TItem>.MaximumDepth)
            {
                return;
            }

            foreach (TItem item in items)
            {
                object? key = _identity.Key(item);
                _ = keys.TryAdd(KeyString(key), key);
                IEnumerable<TItem>? children = _identity.Children(item);
                if (children is not null && depth < ListIdentity<TItem>.MaximumDepth)
                {
                    AddSourceKeys(children, keys, depth + 1);
                }
            }
        }

        private List<TItem> MatchStored(List<string> keys)
        {
            List<TItem> restored = [];
            IReadOnlyList<TItem> source = CurrentSource();
            foreach (string key in keys)
            {
                TItem? match = source.FirstOrDefault(item => string.Equals(KeyString(_identity.Key(item)), key, StringComparison.Ordinal));
                if (match is not null && !restored.Contains(match))
                {
                    restored.Add(match);
                }
            }

            return restored;
        }

        private static List<string> ReadArray(string payload, string name)
        {
            int label = payload.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (label < 0)
            {
                return [];
            }

            int start = payload.IndexOf('[', label);
            int end = start < 0 ? -1 : payload.IndexOf(']', start);
            if (start < 0 || end < 0)
            {
                return [];
            }

            string body = payload.Substring(start + 1, end - start - 1);
            return [.. body.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => part.Trim().Trim('"'))
                .Where(part => part.Length > 0 && !string.Equals(part, "null", StringComparison.Ordinal))];
        }

        private static string? ReadString(string payload, string name)
        {
            int label = payload.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (label < 0)
            {
                return null;
            }

            int colon = payload.IndexOf(':', label);
            if (colon < 0)
            {
                return null;
            }

            int quote = payload.IndexOf('"', colon + 1);
            int end = quote < 0 ? -1 : payload.IndexOf('"', quote + 1);
            return quote < 0 || end < 0 ? null : payload.Substring(quote + 1, end - quote - 1);
        }
    }
}
