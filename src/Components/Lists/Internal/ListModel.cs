namespace Syncfusion.Blazor.Toolkit.Internal
{
    /// <summary>One visible row. Identity is the key, never the index.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    internal sealed class ListRow<TItem>(TItem item, object? key, int depth, string? group)
    {

        public TItem Item { get; } = item;

        public object? Key { get; } = key;

        public int Position { get; set; }

        public int Depth { get; } = depth;

        public string? Group { get; } = group;

        public string Text { get; set; } = string.Empty;

        public string? Icon { get; set; }

        public bool Disabled { get; set; }

        public bool HasChildren { get; set; }

        public bool Expanded { get; set; }

        public bool Selected { get; set; }

        public bool Checked { get; set; }

        public bool Focused { get; set; }

        public string ExpandKey { get; set; } = string.Empty;

        public string ParentExpandKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Owns selection and check sets. Controlled alignment and uncontrolled retention are separate methods
    /// and do not share a helper.
    /// </summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    internal sealed class ListSelectionState<TItem>(Func<TItem, object?> key, Func<object?, object?, bool> equals)
    {
        private readonly List<TItem> _selected = [];
        private readonly List<TItem> _checked = [];
        private readonly Func<TItem, object?> _key = key;
        private readonly Func<object?, object?, bool> _equals = equals;

        public IReadOnlyList<TItem> Selected => _selected;

        public IReadOnlyList<TItem> Checked => _checked;

        public bool IsSelected(TItem item)
        {
            return Contains(_selected, item);
        }

        public bool IsChecked(TItem item)
        {
            return Contains(_checked, item);
        }

        /// <summary>
        /// Uncontrolled retention. Returns immediately. Does not read the incoming value and does not call controlled alignment.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Uncontrolled retention stays an instance no-op so callers do not depend on a static helper.")]
        public void RetainUncontrolled()
        {
            // Intentionally empty: uncontrolled retention must not read or align.
        }

        /// <summary>
        /// Controlled selection alignment. Compares key sets once. An equal set returns before any mutation.
        /// Does not raise bind callbacks.
        /// </summary>
        public bool AlignSelection(IEnumerable<TItem>? incoming, bool single)
        {
            if (!KeySetsEqual(_selected, incoming))
            {
                Replace(_selected, incoming, single);
                return true;
            }

            return false;
        }

        /// <summary>Controlled check alignment. Same key-set rule as selection, in its own method.</summary>
        public bool AlignChecks(IEnumerable<TItem>? incoming)
        {
            if (!KeySetsEqual(_checked, incoming))
            {
                Replace(_checked, incoming, single: false);
                return true;
            }

            return false;
        }

        /// <summary>Copies a snapshot into the internal set without reading the caller collection again later.</summary>
        public void ReplaceSelection(IReadOnlyList<TItem> next)
        {
            _selected.Clear();
            _selected.AddRange(next);
        }

        /// <summary>Copies a check snapshot into the internal set.</summary>
        public void ReplaceChecks(IReadOnlyList<TItem> next)
        {
            _checked.Clear();
            _checked.AddRange(next);
        }

        public void RestoreSelection(IReadOnlyList<TItem> next)
        {
            ReplaceSelection(next);
        }

        public void RestoreChecks(IReadOnlyList<TItem> next)
        {
            ReplaceChecks(next);
        }

        /// <summary>
        /// Single-mode next selection. Re-activating the current key returns the same list instance.
        /// </summary>
        public IReadOnlyList<TItem> NextSingle(TItem item)
        {
            return _selected.Count == 1 && _equals(_key(_selected[0]), _key(item))
                ? _selected
                : [item];
        }

        /// <summary>Multiple plain click toggles the item and keeps the rest.</summary>
        public IReadOnlyList<TItem> Toggle(TItem item)
        {
            List<TItem> next = [.. _selected];
            int index = IndexOf(next, item);
            if (index >= 0)
            {
                next.RemoveAt(index);
            }
            else
            {
                next.Add(item);
            }

            return next;
        }

        /// <summary>Shift-extends over enabled items between the anchor and the target.</summary>
        public IReadOnlyList<TItem> Extend(IReadOnlyList<ListRow<TItem>> rows, TItem anchor, TItem target)
        {
            int start = RowIndex(rows, anchor);
            int end = RowIndex(rows, target);
            if (start < 0 || end < 0)
            {
                return Toggle(target);
            }

            if (start > end)
            {
                (start, end) = (end, start);
            }

            List<TItem> next = [];
            for (int index = start; index <= end; index++)
            {
                if (!rows[index].Disabled)
                {
                    next.Add(rows[index].Item);
                }
            }

            return next;
        }

        public IReadOnlyList<TItem> ToggleCheck(TItem item)
        {
            List<TItem> next = [.. _checked];
            int index = IndexOf(next, item);
            if (index >= 0)
            {
                next.RemoveAt(index);
            }
            else
            {
                next.Add(item);
            }

            return next;
        }

        private bool KeySetsEqual(List<TItem> current, IEnumerable<TItem>? incoming)
        {
            if (incoming is null)
            {
                return current.Count == 0;
            }

            List<object?> incomingKeys = [];
            foreach (TItem item in incoming)
            {
                incomingKeys.Add(_key(item));
            }

            if (incomingKeys.Count != current.Count)
            {
                return false;
            }

            foreach (TItem item in current)
            {
                object? key = _key(item);
                bool found = false;
                foreach (object? incomingKey in incomingKeys)
                {
                    if (_equals(key, incomingKey))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        private static void Replace(List<TItem> target, IEnumerable<TItem>? incoming, bool single)
        {
            target.Clear();
            if (incoming is null)
            {
                return;
            }

            foreach (TItem item in incoming)
            {
                target.Add(item);
                if (single)
                {
                    break;
                }
            }
        }

        private bool Contains(List<TItem> items, TItem item)
        {
            return IndexOf(items, item) >= 0;
        }

        private int IndexOf(List<TItem> items, TItem item)
        {
            object? key = _key(item);
            for (int index = 0; index < items.Count; index++)
            {
                if (_equals(_key(items[index]), key))
                {
                    return index;
                }
            }

            return -1;
        }

        private int RowIndex(IReadOnlyList<ListRow<TItem>> rows, TItem item)
        {
            object? key = _key(item);
            for (int index = 0; index < rows.Count; index++)
            {
                if (_equals(rows[index].Key, key))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
