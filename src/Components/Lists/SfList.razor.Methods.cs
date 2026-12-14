using Syncfusion.Blazor.Toolkit.Internal;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfList<TItem>
    {
        private readonly HashSet<string> _rowPathIndex = new(StringComparer.Ordinal);

        private List<ListRow<TItem>> BuildVisible()
        {
            List<ListRow<TItem>> rows = [];
            int position = 0;
            foreach (TItem item in _window)
            {
                ListRow<TItem> row = _identity.UsesItemIdentity
                    ? MakeRow(item, 0, RootPath(item))
                    : MakeRow(item, 0);
                if (_nestedFilterVisibleKeys is not null && !_nestedFilterVisibleKeys.Contains(row.ExpandKey))
                {
                    continue;
                }

                row.Position = ++position;
                rows.Add(row);
            }

            _virtualSetSize = rows.Count;
            _rows.Clear();
            _rows.AddRange(rows);
            HasNestedItems = rows.Any(row => row.HasChildren);
            _rowPathIndex.Clear();
            foreach (ListRow<TItem> row in rows)
            {
                _ = _rowPathIndex.Add(row.ExpandKey);
            }

            _navigationRows.Clear();
            return rows;
        }

        private ListRow<TItem> MakeRow(TItem item, int depth)
        {
            return MakeRow(item, depth, string.Empty);
        }

        private ListRow<TItem> MakeRow(TItem item, int depth, string path)
        {
            object? key = _identity.Key(item);
            string keyText = RowExpandKey(item, path);
            IEnumerable<TItem>? children = depth < ListIdentity<TItem>.MaximumDepth ? _identity.Children(item) : null;
            return new ListRow<TItem>(item, key, depth, _identity.Group(item))
            {
                ExpandKey = keyText,
                Text = _identity.Text(item),
                Icon = _identity.Icon(item),
                Disabled = _identity.Disabled(item) || Disabled,
                HasChildren = children is not null && children.Any() && depth < 32,
                Expanded = _expanded.Contains(keyText) || (_nestedFilterExpandedKeys?.Contains(keyText) ?? false),
                Selected = State.IsSelected(item),
                Checked = State.IsChecked(item),
                Focused = (_focusedRow is not null && _identity.KeysEqual(key, _focusedRow.Key))
                    || (_focusedRow is null && keyText == _focusedKey)
            };
        }

        private void RefreshRows()
        {
            foreach (ListRow<TItem> row in _rows)
            {
                row.Selected = State.IsSelected(row.Item);
                row.Checked = State.IsChecked(row.Item);
                row.Focused = _focusedRow is not null
                    && _identity.KeysEqual(row.Key, _focusedRow.Key);
            }
        }

        private ListRow<TItem>[] ChildrenOf(ListRow<TItem> row)
        {
            IEnumerable<TItem>? children = _identity.Children(row.Item);
            if (children is null || row.Depth + 1 > ListIdentity<TItem>.MaximumDepth)
            {
                return [];
            }

            int childIndex = 0;
            List<ListRow<TItem>> nested = [];
            foreach (TItem child in children)
            {
                string childPath = row.ExpandKey + "/" + childIndex;
                ListRow<TItem> childRow = MakeRow(child, row.Depth + 1, childPath);
                childRow.ParentExpandKey = row.ExpandKey;
                if (_nestedFilterVisibleKeys is null || _nestedFilterVisibleKeys.Contains(childRow.ExpandKey))
                {
                    nested.Add(childRow);
                }

                childIndex++;
            }

            List<ListRow<TItem>> ordered = ApplySiblingOrder(nested);
            foreach (ListRow<TItem> childRow in ordered)
            {
                if (_rowPathIndex.Add(childRow.ExpandKey))
                {
                    _rows.Add(childRow);
                }
            }

            int navigationIndex = _identity.HasGrouping ? _navigationRows.IndexOf(row) : -1;
            if (navigationIndex >= 0)
            {
                navigationIndex++;
                while (navigationIndex < _navigationRows.Count && _navigationRows[navigationIndex].Depth > row.Depth)
                {
                    navigationIndex++;
                }

                _navigationRows.InsertRange(navigationIndex, ordered);
            }

            return [.. ordered];
        }

        private string RowPathIdentity(object? key)
        {
            return key switch
            {
                null => "item-null",
                string keyString => "string:" + keyString,
                { } valueKey when valueKey.GetType().IsValueType => "value:" + KeyString(valueKey),
                _ => _rowPathIds.GetValue(key, _rowPathIdFactory)
            };
        }

        private static string CreateRowPathId(object _)
        {
            long id = System.Threading.Interlocked.Increment(ref _nextRowPathId);
            return "reference-item-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private List<ListRow<TItem>> ApplySiblingOrder(List<ListRow<TItem>> siblings)
        {
            if (_displayOrder.Count == 0)
            {
                return [.. siblings];
            }

            List<ListRow<TItem>> pending = [.. siblings];
            List<ListRow<TItem>> ordered = new(siblings.Count);
            foreach (object? key in _displayOrder)
            {
                int index = pending.FindIndex(candidate => _identity.KeysEqual(candidate.Key, key));
                if (index >= 0)
                {
                    ordered.Add(pending[index]);
                    pending.RemoveAt(index);
                }
            }

            ordered.AddRange(pending);
            return ordered;
        }

        private List<ListGroup<ListRow<TItem>>> GroupRows(IReadOnlyList<ListRow<TItem>> rows)
        {
            List<ListGroup<ListRow<TItem>>> groups;
            if (!_identity.HasGrouping && GroupTemplate is null)
            {
                ListGroup<ListRow<TItem>> only = new(null);
                only.Items.AddRange(rows);
                groups = [only];
            }
            else
            {
                groups = [.. ListPipeline<ListRow<TItem>>.Group(rows, row => row.Group)];
            }

            _navigationRows.Clear();
            if (_identity.HasGrouping)
            {
                foreach (ListGroup<ListRow<TItem>> group in groups)
                {
                    _navigationRows.AddRange(group.Items);
                }
            }

            return groups;
        }

        private string ItemClass(ListRow<TItem> row)
        {
            bool selectedNow = SelectionMode != ListSelectionMode.None && State.IsSelected(row.Item);
            string selected = selectedNow ? " e-list-item-selected" : string.Empty;
            string disabled = row.Disabled ? " e-list-item-disabled" : string.Empty;
            string focused = row.Focused && _hasItemFocus ? " e-list-item-focused" : string.Empty;
            string check = row.Checked ? " e-list-item-checked" : string.Empty;
            string level = row.Depth > 0 ? " e-list-item-level-" + row.Depth.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            string dragging = _dragSourceKey is not null && _identity.KeysEqual(row.Key, _dragSourceKey) ? " e-list-item-dragging" : string.Empty;
            string drop = DragEnabled && _dragTargetKey is not null && _identity.KeysEqual(row.Key, _dragTargetKey) && !_identity.KeysEqual(_dragSourceKey, _dragTargetKey) ? " e-list-item-drop-target" : string.Empty;
            return "e-list-item" + selected + disabled + focused + check + level + dragging + drop;
        }

        private string VirtualStyle => string.IsNullOrWhiteSpace(Height) ? "height:240px;overflow:auto" : "height:100%;overflow:auto";

        private string? VirtualPosInSet(ListRow<TItem> row)
        {
            return _virtualizationAllowed && !IsCheckGrid
                ? row.Position.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }

        private string? VirtualSetSize()
        {
            return _virtualizationAllowed && !IsCheckGrid
                ? _virtualSetSize.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }

        private string? VirtualRowIndex(ListRow<TItem> row)
        {
            return _virtualizationAllowed && IsCheckGrid
                ? row.Position.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }

        private string? VirtualRowCount()
        {
            return _virtualizationAllowed && IsCheckGrid
                ? _virtualSetSize.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }

        private static string RowKey(ListRow<TItem> row)
        {
            return row.Key is string or ValueType
                ? KeyString(row.Key)
                : "row-" + row.Item?.GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private string GroupId(ListGroup<ListRow<TItem>> group, IReadOnlyList<ListGroup<ListRow<TItem>>> groups)
        {
            int groupIndex = 0;
            while (groupIndex < groups.Count && !ReferenceEquals(groups[groupIndex], group))
            {
                groupIndex++;
            }

            return RootId + "-group-" + groupIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string? RowIndent(ListRow<TItem> row)
        {
            return row.Depth <= 0 ? null : "--e-list-indent-level:" + row.Depth.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string NestedIndent(ListRow<TItem> row)
        {
            int level = row.Depth + 1;
            return "--e-list-indent-level:" + level.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private string? AriaSelected(bool selected)
        {
            return SelectionMode == ListSelectionMode.None ? null : selected ? "true" : "false";
        }

        private string RovingTabIndex(ListRow<TItem> row)
        {
            if (_focusedRow is not null)
            {
                return _identity.KeysEqual(row.Key, _focusedRow.Key) ? "0" : "-1";
            }

            ListRow<TItem>? first = KeyboardRows.FirstOrDefault(candidate => !candidate.Disabled);
            return first is null
                ? "-1"
                : _identity.KeysEqual(first.Key, row.Key) ? "0" : "-1";
        }

        private List<ListRow<TItem>> KeyboardRows => _identity.HasGrouping ? _navigationRows : _rows;
    }
}
