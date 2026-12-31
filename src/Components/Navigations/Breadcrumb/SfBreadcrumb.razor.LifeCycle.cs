using System.Globalization;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        #region Lifecycle

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (string.IsNullOrWhiteSpace(Id))
            {
                _generatedId = IdService.NextId();
            }
        }

        /// <inheritdoc />
        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync().ConfigureAwait(true);
            BreadcrumbOverflowMode previousMode = _mode;
            bool wasDisabled = _disabled;
            string previousVisual = VisualSignature();

            if (_hasActiveItemSnapshot && !string.Equals(_previousActiveItem, ActiveItem, StringComparison.Ordinal))
            {
                _internalActiveIndex = -1;
            }
            _previousActiveItem = ActiveItem;
            _hasActiveItemSnapshot = true;
            if (ActiveItemChanged.HasDelegate)
            {
                _internalActiveIndex = -1;
            }

            ApplyParameters();
            bool identityChanged = RebuildItems();
            if (identityChanged)
            {
                _internalActiveIndex = -1;
            }
            if (previousMode != _mode || previousVisual != VisualSignature())
            {
                _measurement = null;
                _needsMeasure = true;
            }
            ComputeLayout();

            await ReconcileOpenStateAsync(identityChanged, previousMode != _mode, !wasDisabled && _disabled).ConfigureAwait(true);
            await SyncOverflowParameterAsync().ConfigureAwait(true);
        }

        /// <inheritdoc />
        protected override bool ShouldRender()
        {
            // Declarative children only receive new parameters when ChildContent renders, and templates may read consumer
            // state, so those always render. Otherwise an unchanged signature skips the render (TBC-PERF-002).
            bool consumerContent = (DataSource is null && ChildContent is not null) || ItemTemplate is not null || SeparatorTemplate is not null || EmptyTemplate is not null;
            string signature = RenderSignature();
            bool render = _renderRequested || consumerContent || !string.Equals(signature, _renderSignature, StringComparison.Ordinal);
            _renderRequested = false;
            _renderSignature = signature;
            return render;
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
            if (firstRender || IsDisposed)
            {
                return;
            }

            if (_needsMeasure && (ModeUsesWidth || _mode == BreadcrumbOverflowMode.Scroll))
            {
                _needsMeasure = false;
                BreadcrumbMeasurement? measurement = await MeasureAsync().ConfigureAwait(true);
                if (measurement is not null)
                {
                    await ApplyMeasurementAsync(measurement).ConfigureAwait(true);
                }
            }

            // An expansion before the script module is ready keeps its focus request until the module's render.
            if (_interactive && _pendingFocus == FocusIntent.FirstRevealed)
            {
                _pendingFocus = FocusIntent.None;
                await FocusFirstRevealedAsync().ConfigureAwait(true);
            }
            else if (_interactive && _pendingFocus == FocusIntent.Trigger)
            {
                _pendingFocus = FocusIntent.None;
                await FocusByIdAsync(TriggerId).ConfigureAwait(true);
            }
            else if (_interactive && _pendingFocus == FocusIntent.PreviousVisibleInteractive)
            {
                _pendingFocus = FocusIntent.None;
                await FocusPreviousVisibleInteractiveAsync().ConfigureAwait(true);
            }

            if (_pendingOpened)
            {
                _pendingOpened = false;
                await OverflowOpened.InvokeAsync(new BreadcrumbOverflowOpenedEventArgs()).ConfigureAwait(true);
            }
        }

        #endregion

        #region Items

        internal void RegisterItem(SfBreadcrumbItem item)
        {
            if (!_children.Contains(item))
            {
                _children.Add(item);
            }
            _ = InvokeAsync(RefreshFromChildrenAsync);
        }

        internal void UnregisterItem(SfBreadcrumbItem item)
        {
            if (_children.Remove(item) && !IsDisposed)
            {
                _ = InvokeAsync(RefreshFromChildrenAsync);
            }
        }

        internal void ItemChanged()
        {
            _ = InvokeAsync(RefreshFromChildrenAsync);
        }

        private async Task RefreshFromChildrenAsync()
        {
            if (IsDisposed || DataSource is not null)
            {
                return;
            }
            bool identityChanged = RebuildItems();
            if (identityChanged)
            {
                _internalActiveIndex = -1;
            }
            _needsMeasure = true;
            _measurement = null;
            ComputeLayout();
            await ReconcileOpenStateAsync(identityChanged, modeChanged: false, becameDisabled: false).ConfigureAwait(true);
            RequestRender();
        }

        /// <summary>Builds the effective items (Spec TBC-PREC-001–TBC-PREC-007); returns whether item identity changed.</summary>
        private bool RebuildItems()
        {
            List<BreadcrumbItem> items = [];
            List<SfBreadcrumbItem?> sources = [];
            if (DataSource is not null)
            {
                if (ChildContent is not null && !_mixedDiagnosed)
                {
                    _mixedDiagnosed = true;
                    if (Logger is not null)
                    {
                        _logMixedSources(Logger, _rootId, null);
                    }
                }
                int position = 0;
                foreach (BreadcrumbItem? item in DataSource)
                {
                    if (item is null)
                    {
                        if (Logger is not null)
                        {
                            _logNullItem(Logger, _rootId, position, null);
                        }
                    }
                    else
                    {
                        items.Add(item);
                        sources.Add(null);
                    }
                    position++;
                }

                ItemSnapshot[] snapshot = [.. items.Select(i => new ItemSnapshot(i, i.Text, i.Url, i.IconCss, i.Disabled, i.ItemKey, i.Id))];
                bool same = _snapshot is not null && _sources.All(s => s is null) && _snapshot.SequenceEqual(snapshot);
                _snapshot = snapshot;
                if (same)
                {
                    return false;
                }
            }
            else
            {
                _snapshot = null;
                foreach (SfBreadcrumbItem child in _children)
                {
                    items.Add(child.Model);
                    sources.Add(child);
                }
            }

            _items = items;
            _sources = sources;
            _keys = BuildKeys(items);
            _itemsVersion++;
            string identity = string.Join('\u001f', _keys.Select(k => k.ToString()));
            bool changed = !string.Equals(identity, _identity, StringComparison.Ordinal);
            _identity = identity;
            return changed;
        }

        /// <summary>
        /// Render keys: non-null ItemKey, then Id, then position (TBC-PREC-006). A repeated key gets its occurrence number so
        /// duplicate keys never make Blazor throw (TBC-ACTIVE-004).
        /// </summary>
        private static object[] BuildKeys(List<BreadcrumbItem> items)
        {
            object[] keys = new object[items.Count];
            Dictionary<object, int> seen = [];
            for (int i = 0; i < items.Count; i++)
            {
                object key = items[i].ItemKey ?? (!string.IsNullOrWhiteSpace(items[i].Id) ? "id:" + items[i].Id : "index:" + i.ToString(CultureInfo.InvariantCulture));
                int occurrence = seen.TryGetValue(key, out int count) ? count + 1 : 0;
                seen[key] = occurrence;
                keys[i] = occurrence == 0 ? key : (key, occurrence);
            }
            return keys;
        }

        private object KeyOf(int index)
        {
            return _keys[index];
        }

        #endregion

        #region Disposal

        /// <exclude />
        protected override async ValueTask DisposeAsyncCore()
        {
            _open = false;
            _pendingOpened = false;
            try
            {
                if (HasModule)
                {
                    await InvokeVoidAsync(_module, _inProcessModule, "dispose", _rootElement).ConfigureAwait(true);
                }
                if (_module is not null)
                {
                    await _module.DisposeAsync().ConfigureAwait(true);
                }
                _inProcessModule?.Dispose();
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone; the browser side went with it.
            }
            catch (TaskCanceledException)
            {
                // The circuit is being torn down; pending JS calls are cancelled with it.
            }
            _module = null;
            _inProcessModule = null;
            _selfReference?.Dispose();
            _selfReference = null;
            await base.DisposeAsyncCore().ConfigureAwait(true);
        }

        #endregion
    }
}
