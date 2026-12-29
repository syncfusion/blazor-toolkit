using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Presents related content in tab panels with one tab list, single selection, optional close, pin,
    /// and reorder actions, overflow handling, lazy panels, and URL or storage-backed selection.
    /// </summary>
    /// <typeparam name="TItem">The data-bound item type. Use <c>object</c> for declarative tabs.</typeparam>
    /// <remarks>
    /// Supply either declarative <see cref="SfTabItem"/> children or <see cref="Items"/>, never both.
    /// Keyboard support follows the WAI-ARIA tabs pattern with manual activation: arrow keys move focus,
    /// Enter or Space selects.
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <SfTab TItem="object" AriaLabel="Settings">
    ///     <SfTabItem Id="general" Header="General">General settings</SfTabItem>
    ///     <SfTabItem Id="privacy" Header="Privacy">Privacy settings</SfTabItem>
    /// </SfTab>
    /// ]]></code>
    /// </example>
    public partial class SfTab<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem> : SfBaseComponent, ITabHost
    {
        internal const double AutoScrollThreshold = 256;
        internal const double SwipeMinDistance = 48;
        internal const double SwipeRatio = 1.5;

        private static readonly string[] _reservedAttributes =
        [
            "role", "id", "tabindex", "aria-selected", "aria-controls", "aria-labelledby", "aria-disabled",
        ];

        private readonly List<SfTabItem> _declared = [];
        private readonly Dictionary<object, string> _fallbackKeys = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<object, string> _valueFallbackKeys = [];
        private readonly HashSet<string> _closed = new(StringComparer.Ordinal);
        private readonly HashSet<string> _activated = new(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _pinOverrides = new(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _lastSourcePinned = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ElementReference> _tabRefs = new(StringComparer.Ordinal);

        private List<TabEntry> _entries = [];
        private List<TabEntry> _view = [];
        private List<string>? _order;
        private string _sourceSignature = string.Empty;
        private int _fallbackCounter;
        private string? _selectedKey;
        private string? _focusedKey;
        private string? _pendingFocusKey;
        private bool _focusListPending;
        private bool _initialized;
        private bool _selectionCommitted;
        private int _lastSelectedIndexParameter;
        private bool _declarativeDirty;
        private ElementReference _listElement;

        [Inject]
        private IServiceProvider ServiceProvider { get; set; } = default!;

        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        internal IReadOnlyList<TabEntry> View => _view;

        /// <summary>Gets the ID scope of the generated tab and panel IDs: <see cref="Id"/> or a deterministic <c>tab-{n}</c>.</summary>
        internal string ScopeId { get; private set; } = string.Empty;

        private bool IsDataBound => Items is not null;

        private bool ItemAuthority => IsDataBound && SelectedItemChanged.HasDelegate;

        private bool IndexAuthority => !ItemAuthority && SelectedIndexChanged.HasDelegate;

        private bool IsControlled => ItemAuthority || IndexAuthority;

        private bool RequiresStableIdentity => UrlBinding != TabUrlBindingMode.None || StatePersistence != TabStatePersistence.None || AllowPin || AllowReorder;

        /// <summary>
        /// One tab as the component sees it, independent of the item source.
        /// </summary>
        internal sealed class TabEntry
        {
            internal string Key { get; set; } = string.Empty;

            internal bool HasStableId { get; set; }

            internal TItem? Item { get; set; }

            internal SfTabItem? Declared { get; set; }

            internal string HeaderText { get; set; } = string.Empty;

            internal RenderFragment? Header { get; set; }

            internal RenderFragment? Content { get; set; }

            internal bool Disabled { get; set; }

            internal bool Visible { get; set; } = true;

            internal bool Closable { get; set; } = true;

            internal bool SourcePinned { get; set; }

            internal string? CssClass { get; set; }
        }

        #region validation

        private void ValidateConfiguration()
        {
            if (ChildContent is not null && Items is not null)
            {
                throw new InvalidOperationException($"SfTab cannot use both {nameof(ChildContent)} and {nameof(Items)}. Supply declarative SfTabItem children or data-bound Items, not both.");
            }
            bool hasLabel = !string.IsNullOrWhiteSpace(AriaLabel);
            bool hasLabelledBy = !string.IsNullOrWhiteSpace(AriaLabelledBy);
            if (hasLabel == hasLabelledBy)
            {
                throw new InvalidOperationException($"SfTab requires exactly one of {nameof(AriaLabel)} or {nameof(AriaLabelledBy)} to name the tab list.");
            }
            if (AdditionalAttributes is not null)
            {
                foreach (string name in AdditionalAttributes.Keys)
                {
                    if (Array.Exists(_reservedAttributes, reserved => string.Equals(reserved, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new InvalidOperationException($"SfTab owns the '{name}' attribute; it cannot be set through {nameof(AdditionalAttributes)}.");
                    }
                }
            }
            if (StatePersistence != TabStatePersistence.None && string.IsNullOrWhiteSpace(PersistenceKey))
            {
                throw new InvalidOperationException($"SfTab requires {nameof(PersistenceKey)} when {nameof(StatePersistence)} is {StatePersistence}.");
            }
            if (UrlBinding == TabUrlBindingMode.Query && string.IsNullOrWhiteSpace(UrlParameterName))
            {
                throw new InvalidOperationException($"SfTab requires {nameof(UrlParameterName)} when {nameof(UrlBinding)} is Query.");
            }
            if (IsDataBound && RequiresStableIdentity && ItemKey is null)
            {
                throw new InvalidOperationException($"SfTab requires {nameof(ItemKey)} for data-bound items when URL binding, persistence, pinning, or reordering is enabled.");
            }
        }

        #endregion

        #region item model

        void ITabHost.Register(SfTabItem item)
        {
            if (!_declared.Contains(item))
            {
                item.FallbackKey ??= "i" + (++_fallbackCounter).ToString(CultureInfo.InvariantCulture);
                _declared.Add(item);
            }
            MarkDeclarativeDirty();
        }

        void ITabHost.Unregister(SfTabItem item)
        {
            if (_declared.Remove(item) && !IsDisposed)
            {
                MarkDeclarativeDirty();
            }
        }

        void ITabHost.ItemChanged(SfTabItem item)
        {
            MarkDeclarativeDirty();
        }

        private void MarkDeclarativeDirty()
        {
            if (_declarativeDirty)
            {
                return;
            }
            // Children register while the parent's render batch is processed; the model is rebuilt at the
            // start of the next render so invalid configurations throw before any tab markup is emitted.
            _declarativeDirty = true;
            StateHasChanged();
        }

        /// <summary>Rebuilds the declarative model when a child registered, changed, or left.</summary>
        private void EnsureModel()
        {
            if (_declarativeDirty && !IsDisposed)
            {
                RebuildAndReconcile();
            }
        }

        private void RebuildAndReconcile()
        {
            _declarativeDirty = false;
            List<string> previousView = _view.ConvertAll(entry => entry.Key);
            List<TabEntry> entries = IsDataBound ? BuildBoundEntries() : BuildDeclaredEntries();
            ValidateIdentities(entries);
            _entries = entries;

            HashSet<string> keys = new(entries.Select(entry => entry.Key), StringComparer.Ordinal);
            _ = _closed.RemoveWhere(key => !keys.Contains(key));
            _ = _activated.RemoveWhere(key => !keys.Contains(key));
            foreach (TabEntry entry in entries)
            {
                if (_lastSourcePinned.TryGetValue(entry.Key, out bool last) && last != entry.SourcePinned)
                {
                    _ = _pinOverrides.Remove(entry.Key);
                }
                _lastSourcePinned[entry.Key] = entry.SourcePinned;
            }
            foreach (string stale in _pinOverrides.Keys.Where(key => !keys.Contains(key)).ToList())
            {
                _ = _pinOverrides.Remove(stale);
            }
            string signature = string.Join('\u001f', entries.Select(entry => entry.Key));
            if (!string.Equals(signature, _sourceSignature, StringComparison.Ordinal))
            {
                _order = null;
                _sourceSignature = signature;
            }
            ComputeView();
            ReconcileSelection(previousView);
        }

        private List<TabEntry> BuildDeclaredEntries()
        {
            List<TabEntry> entries = new(_declared.Count);
            foreach (SfTabItem item in _declared)
            {
                bool stable = !string.IsNullOrEmpty(item.Id);
                if (!stable && RequiresStableIdentity)
                {
                    throw new InvalidOperationException("Every SfTabItem requires a non-empty Id when URL binding, persistence, pinning, or reordering is enabled.");
                }
                string headerText = item.Header ?? string.Empty;
                entries.Add(new TabEntry
                {
                    Key = stable ? item.Id! : item.FallbackKey!,
                    HasStableId = stable,
                    Declared = item,
                    HeaderText = headerText,
                    Header = builder =>
                    {
                        if (item.HeaderTemplate is not null)
                        {
                            builder.AddContent(0, item.HeaderTemplate);
                        }
                        else
                        {
                            builder.AddContent(1, item.Header);
                        }
                    },
                    Content = builder => builder.AddContent(0, item.ContentTemplate ?? item.ChildContent),
                    Disabled = item.Disabled,
                    Visible = item.Visible,
                    Closable = item.Closable,
                    SourcePinned = item.Pinned,
                    CssClass = item.CssClass,
                });
            }
            return entries;
        }

        private List<TabEntry> BuildBoundEntries()
        {
            PropertyInfo? headerField = ResolveField(HeaderField, null, nameof(HeaderField));
            PropertyInfo? contentField = ResolveField(ContentField, null, nameof(ContentField));
            PropertyInfo? disabledField = ResolveField(DisabledField, typeof(bool), nameof(DisabledField));
            PropertyInfo? visibleField = ResolveField(VisibleField, typeof(bool), nameof(VisibleField));
            PropertyInfo? closableField = ResolveField(ClosableField, typeof(bool), nameof(ClosableField));
            PropertyInfo? pinnedField = ResolveField(PinnedField, typeof(bool), nameof(PinnedField));

            List<TabEntry> entries = [];
            HashSet<object> seen = new(ReferenceEqualityComparer.Instance);
            foreach (TItem item in Items!)
            {
                if (item is null)
                {
                    throw new InvalidOperationException($"SfTab {nameof(Items)} cannot contain null items of type '{typeof(TItem).FullName}'.");
                }
                _ = seen.Add(item);
                string key = KeyOf(item, out bool stable);
                string headerText = HeaderSelector is not null ? HeaderSelector(item)
                    : headerField is not null ? Convert.ToString(headerField.GetValue(item), CultureInfo.CurrentCulture) ?? string.Empty
                    : Convert.ToString(item, CultureInfo.CurrentCulture) ?? string.Empty;
                RenderFragment? content = ContentTemplate is not null ? ContentTemplate(item)
                    : ContentSelector is not null ? ContentSelector(item)
                    : contentField is not null ? TextFragment(Convert.ToString(contentField.GetValue(item), CultureInfo.CurrentCulture))
                    : null;
                entries.Add(new TabEntry
                {
                    Key = key,
                    HasStableId = stable,
                    Item = item,
                    HeaderText = headerText,
                    Header = HeaderTemplate is not null ? HeaderTemplate(item) : TextFragment(headerText),
                    Content = content,
                    Disabled = DisabledSelector?.Invoke(item) ?? (bool)(disabledField?.GetValue(item) ?? false),
                    Visible = VisibleSelector?.Invoke(item) ?? (bool)(visibleField?.GetValue(item) ?? true),
                    Closable = ClosableSelector?.Invoke(item) ?? (bool)(closableField?.GetValue(item) ?? true),
                    SourcePinned = PinnedSelector?.Invoke(item) ?? (bool)(pinnedField?.GetValue(item) ?? false),
                });
            }
            if (ItemKey is null)
            {
                foreach (object stale in _fallbackKeys.Keys.Where(key => !seen.Contains(key)).ToList())
                {
                    _ = _fallbackKeys.Remove(stale);
                }
            }
            return entries;
        }

        private static RenderFragment TextFragment(string? text)
        {
            return builder => builder.AddContent(0, text);
        }

        private static PropertyInfo? ResolveField(string? name, Type? expected, string parameter)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            PropertyInfo? property = typeof(TItem).GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (property is null || !property.CanRead || (expected is not null && property.PropertyType != expected))
            {
                string kind = expected is null ? "readable" : "readable " + expected.Name;
                throw new InvalidOperationException($"SfTab {parameter} '{name}' is not a {kind} public property of data item type '{typeof(TItem).FullName}'.");
            }
            return property;
        }

        private string KeyOf(TItem item, out bool stable)
        {
            if (ItemKey is not null)
            {
                string key = ItemKey(item);
                if (string.IsNullOrEmpty(key))
                {
                    throw new InvalidOperationException($"SfTab {nameof(ItemKey)} returned an empty key for an item of type '{typeof(TItem).FullName}'. Keys must be non-empty and unique.");
                }
                stable = true;
                return key;
            }
            stable = false;
            Dictionary<object, string> map = typeof(TItem).IsValueType ? _valueFallbackKeys : _fallbackKeys;
            if (!map.TryGetValue(item!, out string? fallback))
            {
                fallback = "i" + (++_fallbackCounter).ToString(CultureInfo.InvariantCulture);
                map[item!] = fallback;
            }
            return fallback;
        }

        private string? KeyOfOrNull(TItem? item)
        {
            if (item is null)
            {
                return null;
            }
            if (ItemKey is not null)
            {
                return ItemKey(item);
            }
            Dictionary<object, string> map = typeof(TItem).IsValueType ? _valueFallbackKeys : _fallbackKeys;
            return map.TryGetValue(item, out string? key) ? key : null;
        }

        private static void ValidateIdentities(List<TabEntry> entries)
        {
            HashSet<string> keys = new(StringComparer.Ordinal);
            foreach (TabEntry entry in entries)
            {
                if (!keys.Add(entry.Key))
                {
                    throw new InvalidOperationException($"SfTab found the duplicate tab identity '{entry.Key}'. Every SfTabItem.Id or ItemKey result must be unique.");
                }
            }
        }

        private bool IsPinned(TabEntry entry)
        {
            return _pinOverrides.TryGetValue(entry.Key, out bool pinned) ? pinned : entry.SourcePinned;
        }

        private void ComputeView()
        {
            IEnumerable<TabEntry> visible = _entries.Where(entry => entry.Visible && !_closed.Contains(entry.Key));
            if (_order is not null)
            {
                Dictionary<string, int> positions = new(StringComparer.Ordinal);
                for (int i = 0; i < _order.Count; i++)
                {
                    positions[_order[i]] = i;
                }
                visible = visible.Select((entry, index) => (entry, index))
                    .OrderBy(pair => positions.TryGetValue(pair.entry.Key, out int position) ? position : _order.Count + pair.index)
                    .Select(pair => pair.entry);
            }
            List<TabEntry> ordered = [.. visible];
            _view = [.. ordered.Where(IsPinned), .. ordered.Where(entry => !IsPinned(entry))];
        }

        #endregion
    }
}
