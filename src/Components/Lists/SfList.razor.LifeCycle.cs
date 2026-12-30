using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit.Internal;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfList<TItem>
    {
        private HashSet<string>? _nestedFilterVisibleKeys;
        private HashSet<string>? _nestedFilterExpandedKeys;
        private HashSet<string>? _preFilterExpandedKeys;
        private IEnumerable<TItem>? _lastDataSource;
        private bool _dataSourceInitialized;

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            DragCoordinator.Changed += OnCoordinatorChanged;
            bool groupedOrNested = GroupSelector is not null || !string.IsNullOrWhiteSpace(GroupField)
                || ChildItemsSelector is not null || !string.IsNullOrWhiteSpace(ChildItemsField);
            _virtualizationAllowed = EnableVirtualization && !groupedOrNested;
            if (EnableVirtualization && groupedOrNested)
            {
                // Grouped and nested content cannot virtualize; the list renders the full tree.
            }
        }

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            DragCoordinator.Changed -= OnCoordinatorChanged;
            if (DragCoordinator.Current is { } session && ReferenceEquals(session.Source, this))
            {
                DragCoordinator.End();
            }

            if (_touchDragInitialized)
            {
                _ = await InvokeListAsync("unwatchTouchDrag", RootId).ConfigureAwait(false);
                _touchDragInitialized = false;
            }

            await base.DisposeAsyncCore().ConfigureAwait(false);
        }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            ConfigureIdentity();
            _persistenceKeyChanged = EnablePersistence
                && (!string.Equals(_lastPersistenceId, Id, StringComparison.Ordinal)
                    || !string.Equals(_lastPersistenceKey, PersistenceKey, StringComparison.Ordinal));
            LockControl();
            if (!_selectionControlled && _selectionSnapshot is null)
            {
                State.RetainUncontrolled();
            }
            else
            {
                AlignControlledSelection();
            }

            if (!_checkControlled)
            {
                State.RetainUncontrolled();
            }
            else
            {
                _ = State.AlignChecks(_checkSnapshot);
            }

            RebuildWindow();
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(false);
            if (DragEnabled && DotnetObjectReference is not null && !IsStaticServerRendering() && !_touchDragInitialized)
            {
                _touchDragInitialized =
                    await InvokeListAsync("watchTouchDrag", RootId, DotnetObjectReference).ConfigureAwait(false);
            }
            else if (_touchDragInitialized
                && (!DragEnabled || DotnetObjectReference is null || IsStaticServerRendering()))
            {
                _ = await InvokeListAsync("unwatchTouchDrag", RootId).ConfigureAwait(false);
                _touchDragInitialized = false;
            }

            if (CheckMode != ListCheckMode.None && !_spaceScrollPreventionInitialized)
            {
                _spaceScrollPreventionInitialized =
                    await InvokeListAsync("preventSpaceScroll", RootId, string.Empty).ConfigureAwait(false);
            }

            if (EnablePersistence && !string.IsNullOrWhiteSpace(Id) && IsInteractiveRendering())
            {
                try
                {
                    if (firstRender || _persistenceKeyChanged)
                    {
                        await RestorePersistenceAsync().ConfigureAwait(false);
                    }
                    else if (_persistenceDirty)
                    {
                        await SavePersistenceAsync().ConfigureAwait(false);
                    }
                }
                catch (Exception exception) when (exception is InvalidOperationException or JSException)
                {
                    // Persistence is best-effort. A missing store must not break the list.
                }
            }
        }

#if NET9_0_OR_GREATER
        private bool IsInteractiveRendering()
#else
        private static bool IsInteractiveRendering()
#endif
        {
#if NET9_0_OR_GREATER
            if (!IsStaticServerRendering() && (RendererInfo.IsInteractive || AssignedRenderMode is not null))
            {
                return true;
            }
#endif
            return string.Equals(Environment.GetEnvironmentVariable("SF_LIST_PERSISTENCE_INTERACTIVE"), "1", StringComparison.Ordinal);
        }

        private void ConfigureIdentity()
        {
            _identity.Configure(
                TextSelector,
                TextField,
                ValueSelector,
                ValueField,
                ItemKey,
                IconSelector,
                IconField,
                DisabledSelector,
                DisabledField,
                GroupSelector,
                GroupField,
                ChildItemsSelector,
                ChildItemsField,
                Comparer,
                KeyComparer);
        }

        private void LockControl()
        {
            if (!_controlLocked)
            {
                _controlLocked = true;
                _selectionControlled = SelectedValueChanged.HasDelegate || SelectedValuesChanged.HasDelegate;
                _checkControlled = CheckedValuesChanged.HasDelegate;
                if (!_selectionControlled && !_initialSelectionApplied && (SelectedValue is not null || (SelectedValues is not null && SelectionMode == ListSelectionMode.Single)))
                {
                    _selectionSnapshot = Snapshot(SelectionMode == ListSelectionMode.Single
                        ? ResolveSingle(SelectedValue)
                        : ResolveMany(SelectedValues));
                    _initialSelectionApplied = true;
                }
            }

            if (_selectionControlled)
            {
                IEnumerable<TItem>? raw = SelectionMode == ListSelectionMode.Single
                    ? SelectedValue is null ? null : [SelectedValue]
                    : SelectedValues;
                if (!ReferenceEquals(raw, _selectionSource))
                {
                    bool equivalent = _selectionSource is not null && SameKeysRaw(raw, null);
                    _selectionSource = raw;
                    if (!equivalent)
                    {
                        _selectionSnapshot = Snapshot(SelectionMode == ListSelectionMode.Single
                            ? ResolveSingle(SelectedValue)
                            : ResolveMany(SelectedValues));
                    }
                }
            }

            if (_checkControlled)
            {
                _checkSnapshot = Snapshot(ResolveMany(CheckedValues));
            }
        }

        /// <summary>
        /// Controlled selection alignment. Compares the incoming key set and returns before mutation when equal.
        /// Does not call <c>NextSelection</c> and does not raise bind callbacks.
        /// </summary>
        private void AlignControlledSelection()
        {
            if (_selectionSnapshot is not null && SameSelection(_selectionSnapshot, State.Selected))
            {
                return;
            }

            _ = State.AlignSelection(_selectionSnapshot, SelectionMode == ListSelectionMode.Single);
        }

        private void RebuildWindow(bool reorderCommitted = false)
        {
            bool sourceChanged = !_dataSourceInitialized || !ReferenceEquals(_lastDataSource, DataSource);
            _lastDataSource = DataSource;
            _dataSourceInitialized = true;
            IReadOnlyList<TItem> source = CurrentSource();
            if (!AllowFiltering)
            {
                ClearNestedFilterProjection(restoreExpansion: true);
                _window = SortWindow(source);
                _appliedSort = SortOrder;
                _windowInitialized = true;
                return;
            }

            bool queryChanged = !string.Equals(_appliedQuery, Query, StringComparison.Ordinal);
            bool sortChanged = _appliedSort != SortOrder;
            if (!queryChanged && !sortChanged && !sourceChanged && _windowInitialized)
            {
                if (reorderCommitted)
                {
                    _window = ApplyOrder(_window);
                }
                return;
            }

            string? query = Query;
            _appliedQuery = query;
            _appliedSort = SortOrder;
            int version = queryChanged || sourceChanged ? ++_filterVersion : _filterVersion;
            if (Filtering.HasDelegate && !string.IsNullOrEmpty(query) && (queryChanged || sourceChanged))
            {
                if (!_windowInitialized)
                {
                    _window = SortWindow(source);
                    _windowInitialized = true;
                }

                _ = ApplyFilterAsync(query, source, version); // IDE0058: fire-and-forget is intentional; the version gate drops stale results.
                return;
            }

            if (!queryChanged)
            {
                IReadOnlyList<TItem> currentWindow = Filtering.HasDelegate && !string.IsNullOrEmpty(query)
                    ? _window
                    : BuiltInFilter(source, query);
                _window = SortWindow(currentWindow);
                _windowInitialized = true;
                return;
            }

            IReadOnlyList<TItem> filtered = BuiltInFilter(source, query);
            _window = SortWindow(filtered);
            _windowInitialized = true;
        }

        private IReadOnlyList<TItem> BuiltInFilter(IReadOnlyList<TItem> source, string? query)
        {
            if (string.IsNullOrEmpty(query) || !_identity.HasChildren)
            {
                ClearNestedFilterProjection(restoreExpansion: true);
                return ListPipeline<TItem>.Filter(source, query, _identity.Text, IgnoreCase, IgnoreAccent);
            }

            if (_nestedFilterVisibleKeys is null)
            {
                _preFilterExpandedKeys = new HashSet<string>(_expanded, StringComparer.Ordinal);
            }

            _nestedFilterVisibleKeys = new HashSet<string>(StringComparer.Ordinal);
            _nestedFilterExpandedKeys = new HashSet<string>(StringComparer.Ordinal);
            string needle = ListPipeline<TItem>.Normalize(query, IgnoreCase, IgnoreAccent);
            List<TItem> visibleRoots = [];
            foreach (TItem item in source)
            {
                if (CollectNestedFilterMatches(item, depth: 0, RootPath(item), needle))
                {
                    visibleRoots.Add(item);
                }
            }

            return visibleRoots;
        }

        private bool CollectNestedFilterMatches(TItem item, int depth, string path, string needle)
        {
            string expandKey = RowExpandKey(item, path);
            bool matches = ListPipeline<TItem>.Normalize(_identity.Text(item), IgnoreCase, IgnoreAccent)
                .Contains(needle, StringComparison.Ordinal);
            bool descendantMatches = false;
            IEnumerable<TItem>? children = depth < ListIdentity<TItem>.MaximumDepth
                ? _identity.Children(item)
                : null;
            if (children is not null)
            {
                int childIndex = 0;
                foreach (TItem child in children)
                {
                    string childPath = expandKey + "/" + childIndex;
                    descendantMatches |= CollectNestedFilterMatches(child, depth + 1, childPath, needle);
                    childIndex++;
                }
            }

            if (matches || descendantMatches)
            {
                _ = _nestedFilterVisibleKeys!.Add(expandKey);
            }

            if (descendantMatches)
            {
                _ = _nestedFilterExpandedKeys!.Add(expandKey);
            }

            return matches || descendantMatches;
        }

        private void ClearNestedFilterProjection(bool restoreExpansion)
        {
            if (restoreExpansion && _preFilterExpandedKeys is not null)
            {
                _expanded.Clear();
                _expanded.UnionWith(_preFilterExpandedKeys);
            }

            _nestedFilterVisibleKeys = null;
            _nestedFilterExpandedKeys = null;
            _preFilterExpandedKeys = null;
        }

        private string RootPath(TItem item)
        {
            return _identity.UsesItemIdentity ? "root/" + RowPathIdentity(_identity.Key(item)) : string.Empty;
        }

        private string RowExpandKey(TItem item, string path)
        {
            return path + ":" + KeyString(_identity.Key(item));
        }

        private IReadOnlyList<TItem> SortWindow(IReadOnlyList<TItem> source)
        {
            IReadOnlyList<TItem> sorted = ListPipeline<TItem>.Sort(source, SortOrder, _identity.Text, _identity.Group);
            return ApplyOrder(sorted);
        }

        private IReadOnlyList<TItem> ApplyOrder(IReadOnlyList<TItem> source)
        {
            if (_displayOrder.Count == 0)
            {
                return source;
            }

            List<TItem> ordered = new(source.Count);
            List<TItem> pending = [.. source];
            foreach (object? key in _displayOrder)
            {
                int index = pending.FindIndex(item => _identity.KeysEqual(_identity.Key(item), key));
                if (index >= 0)
                {
                    ordered.Add(pending[index]);
                    pending.RemoveAt(index);
                }
            }

            ordered.AddRange(pending);
            return ordered;
        }

        private IReadOnlyList<TItem> CurrentSource()
        {
            TItem[] source = [.. DataSource ?? []];
            if (ItemKey is null)
            {
                return source;
            }

            Dictionary<string, int> seen = new(StringComparer.Ordinal);
            List<TItem> unique = new(source.Length);
            foreach (TItem item in source)
            {
                string key = KeyString(_identity.Key(item));
                if (seen.TryGetValue(key, out int index))
                {
                    unique[index] = item;
                }
                else
                {
                    seen[key] = unique.Count;
                    unique.Add(item);
                }
            }

            return unique;
        }

        private TItem[]? ResolveSingle(TItem? incoming)
        {
            if (incoming is null)
            {
                return null;
            }

            TItem? match = Match(incoming);
            return match is null ? null : [match];
        }

        private List<TItem>? ResolveMany(IEnumerable<TItem>? incoming)
        {
            if (incoming is null)
            {
                return null;
            }

            List<TItem> resolved = [];
            foreach (TItem item in incoming)
            {
                TItem? match = Match(item);
                if (match is not null)
                {
                    resolved.Add(match);
                }
            }

            return resolved;
        }

        private TItem? Match(TItem probe)
        {
            object? wantedValue = _identity.Value(probe);
            object? wantedKey = _identity.Key(probe);
            bool keyConfigured = ItemKey is not null;
            bool valueConfigured = ValueSelector is not null || !string.IsNullOrWhiteSpace(ValueField);
            return FindMatch(DataSource, probe, wantedValue, wantedKey, keyConfigured, valueConfigured, depth: 0);
        }

        private TItem? FindMatch(
            IEnumerable<TItem>? source,
            TItem probe,
            object? wantedValue,
            object? wantedKey,
            bool keyConfigured,
            bool valueConfigured,
            int depth)
        {
            if (source is null)
            {
                return default;
            }

            TItem[] items = [.. source];
            for (int index = items.Length - 1; index >= 0; index--)
            {
                TItem item = items[index];
                IEnumerable<TItem>? children = depth < ListIdentity<TItem>.MaximumDepth && item is not null
                    ? _identity.Children(item)
                    : null;
                if (children is not null)
                {
                    TItem? childMatch = FindMatch(children, probe, wantedValue, wantedKey, keyConfigured, valueConfigured, depth + 1);
                    if (childMatch is not null)
                    {
                        return childMatch;
                    }
                }

                bool keyHit = keyConfigured && _identity.KeysEqual(_identity.Key(item), wantedKey);
                bool valueHit = valueConfigured && Equals(_identity.Value(item), wantedValue);
                if (keyHit || valueHit || (!keyConfigured && !valueConfigured && _identity.ItemsEqual(item, probe)))
                {
                    return item;
                }
            }

            return default;
        }

        private bool SameSelection(IReadOnlyList<TItem>? left, IReadOnlyList<TItem>? right)
        {
            return SameKeysRaw(left, right);
        }

        private bool SameKeysRaw(IEnumerable<TItem>? left, IEnumerable<TItem>? right)
        {
            if (right is null)
            {
                return SameKeysRaw(left, State.Selected);
            }

            if (left is null)
            {
                return false;
            }

            if (ReferenceEquals(left, right))
            {
                return true;
            }

            List<TItem> rightItems = [.. right];
            int matched = 0;
            foreach (TItem item in left)
            {
                int index = rightItems.FindIndex(candidate => _identity.KeysEqual(_identity.Key(candidate), _identity.Key(item)));
                if (index < 0)
                {
                    return false;
                }

                rightItems.RemoveAt(index);
                matched++;
            }

            return matched == right.Count() && rightItems.Count == 0;
        }

        private static TItem[]? Snapshot(IEnumerable<TItem>? incoming)
        {
            return incoming is null ? null : [.. incoming];
        }

    }
}
