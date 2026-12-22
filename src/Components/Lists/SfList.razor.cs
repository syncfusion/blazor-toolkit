using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit.Internal;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Displays a flat, grouped, or nested collection of items with selection, checks, and keyboard navigation.
    /// Filtering, sorting, same-list reorder, and persistence are opt-in and off by default.
    /// </summary>
    /// <typeparam name="TItem">The type of each item.</typeparam>
    public partial class SfList<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem> : SfBaseComponent
    {
        private const double DragActivationThreshold = 5;

        private readonly ListIdentity<TItem> _identity = new();
        private readonly List<ListRow<TItem>> _rows = [];
        private readonly List<ListRow<TItem>> _navigationRows = [];
        private readonly HashSet<string> _expanded = new(StringComparer.Ordinal);
        private readonly List<object?> _displayOrder = [];
        private readonly ConditionalWeakTable<object, string> _rowPathIds = [];
        private static readonly ConditionalWeakTable<object, string>.CreateValueCallback _rowPathIdFactory = CreateRowPathId;
        private static long _nextRowPathId;
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0032:Use auto property", Justification = "Selection state is created lazily after identity selectors are configured.")]
        private ListSelectionState<TItem>? _state;
        private string? _focusedKey;
        private ListRow<TItem>? _focusedRow;
        private bool _hasItemFocus;
        private string? _anchorKey;
        private bool _selectionControlled;
        private bool _checkControlled;
        private bool _controlLocked;
        private IReadOnlyList<TItem>? _selectionSnapshot;
        private object? _selectionSource;
        private bool _initialSelectionApplied;
        private IReadOnlyList<TItem>? _checkSnapshot;
        private string _announcement = string.Empty;
        private bool _virtualizationAllowed;
        private bool _persistenceDirty;
        private bool _persistenceKeyChanged;
        private string? _lastPersistenceId;
        private string? _lastPersistenceKey;
        private object? _dragSourceKey;
        private object? _dragPendingKey;
        private ListRow<TItem>? _dragPendingRow;
        private double _dragPendingPointerX;
        private double _dragPendingPointerY;
        private int _filterVersion;
        private string? _appliedQuery;
        private ListSortOrder _appliedSort = ListSortOrder.None;
        private bool _windowInitialized;
        private int _virtualSetSize;
        private object? _dragTargetKey;
        private bool _emptyDropTarget;
        private List<TItem> _dragBatch = [];
        private ListRow<TItem>? _dragPreviewRow;
        private double _dragPointerX;
        private double _dragPointerY;
        private IJSObjectReference? _listJsModule;
        private IJSInProcessObjectReference? _listJsInProcessModule;
        private bool _spaceScrollPreventionInitialized;
        private bool _touchDragInitialized;
        private IReadOnlyList<TItem> _window = [];
        /// <summary>Gets or sets the item source.</summary>
        [Parameter]
        public IEnumerable<TItem>? DataSource { get; set; }

        /// <summary>Gets or sets the selection mode. The default is <see cref="ListSelectionMode.Single"/>.</summary>
        [Parameter]
        public ListSelectionMode SelectionMode { get; set; } = ListSelectionMode.Single;

        /// <summary>Gets or sets the check mode. The default is <see cref="ListCheckMode.None"/>.</summary>
        [Parameter]
        public ListCheckMode CheckMode { get; set; } = ListCheckMode.None;

        /// <summary>Gets or sets the selected value in single mode.</summary>
        [Parameter]
        public TItem? SelectedValue { get; set; }

        /// <summary>Raised after an interactive single-selection change. Controlled sync does not raise this.</summary>
        [Parameter]
        public EventCallback<TItem?> SelectedValueChanged { get; set; }

        /// <summary>Gets or sets the selected values in multiple mode.</summary>
        [Parameter]
        public IEnumerable<TItem>? SelectedValues { get; set; }

        /// <summary>Raised after an interactive multiple-selection change. Controlled sync does not raise this.</summary>
        [Parameter]
        public EventCallback<IEnumerable<TItem>?> SelectedValuesChanged { get; set; }

        /// <summary>Gets or sets the checked values.</summary>
        [Parameter]
        public IEnumerable<TItem>? CheckedValues { get; set; }

        /// <summary>Raised after an interactive check change. Controlled sync does not raise this.</summary>
        [Parameter]
        public EventCallback<IEnumerable<TItem>?> CheckedValuesChanged { get; set; }

        /// <summary>Gets or sets whether the list is disabled.</summary>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>Gets or sets whether the list is loading. Loading wins over items. Error wins over loading.</summary>
        [Parameter]
        public bool IsLoading { get; set; }

        /// <summary>Gets or sets whether the list is in an error state.</summary>
        [Parameter]
        public bool HasError { get; set; }

        /// <summary>Gets or sets the density. The default is comfortable.</summary>
        [Parameter]
        public ListDensity Density { get; set; } = ListDensity.Comfortable;

        /// <summary>Gets or sets additional CSS classes.</summary>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>Gets or sets the list height.</summary>
        [Parameter]
        public string? Height { get; set; }

        /// <summary>Gets or sets the list max height.</summary>
        [Parameter]
        public string? MaxHeight { get; set; }

        /// <summary>Gets or sets the accessible name.</summary>
        [Parameter]
        public string? AriaLabel { get; set; }

        /// <summary>Gets or sets the element that names the list.</summary>
        [Parameter]
        public string? AriaLabelledBy { get; set; }

        /// <summary>Gets or sets the element id. A missing id skips persistence.</summary>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>Gets or sets the text field. <see cref="TextSelector"/> wins.</summary>
        [Parameter]
        public string? TextField { get; set; }

        /// <summary>Gets or sets the text selector. Wins over <see cref="TextField"/>.</summary>
        [Parameter]
        public Func<TItem, string?>? TextSelector { get; set; }

        /// <summary>Gets or sets the value field. <see cref="ValueSelector"/> wins.</summary>
        [Parameter]
        public string? ValueField { get; set; }

        /// <summary>Gets or sets the value selector. Wins over <see cref="ValueField"/>.</summary>
        [Parameter]
        public Func<TItem, object?>? ValueSelector { get; set; }

        /// <summary>Gets or sets the item key selector.</summary>
        [Parameter]
        public Func<TItem, object>? ItemKey { get; set; }

        /// <summary>Gets or sets the icon field. <see cref="IconSelector"/> wins.</summary>
        [Parameter]
        public string? IconField { get; set; }

        /// <summary>Gets or sets the icon selector. Wins over <see cref="IconField"/>.</summary>
        [Parameter]
        public Func<TItem, string?>? IconSelector { get; set; }

        /// <summary>Gets or sets the disabled field. <see cref="DisabledSelector"/> wins.</summary>
        [Parameter]
        public string? DisabledField { get; set; }

        /// <summary>Gets or sets the disabled selector. Wins over <see cref="DisabledField"/>.</summary>
        [Parameter]
        public Func<TItem, bool>? DisabledSelector { get; set; }

        /// <summary>Gets or sets the group field. <see cref="GroupSelector"/> wins.</summary>
        [Parameter]
        public string? GroupField { get; set; }

        /// <summary>Gets or sets the group selector. Wins over <see cref="GroupField"/>.</summary>
        [Parameter]
        public Func<TItem, string?>? GroupSelector { get; set; }

        /// <summary>Gets or sets the child field. <see cref="ChildItemsSelector"/> wins.</summary>
        [Parameter]
        public string? ChildItemsField { get; set; }

        /// <summary>Gets or sets the child selector. Wins over <see cref="ChildItemsField"/>.</summary>
        [Parameter]
        public Func<TItem, IEnumerable<TItem>?>? ChildItemsSelector { get; set; }

        /// <summary>Gets or sets the item equality comparer used when no key selector is set.</summary>
        [Parameter]
        public IEqualityComparer? Comparer { get; set; }

        /// <summary>Gets or sets equality for keys produced by <see cref="ItemKey"/> or <see cref="ValueSelector"/>.</summary>
        [Parameter]
        public IEqualityComparer? KeyComparer { get; set; }

        /// <summary>Gets or sets whether virtualization is requested. The flag locks on first initialize.</summary>
        [Parameter]
        public bool EnableVirtualization { get; set; }

        /// <summary>Gets or sets whether filtering is enabled. The default is false.</summary>
        [Parameter]
        public bool AllowFiltering { get; set; }

        /// <summary>Gets or sets the filter query. Ignored for hiding when <see cref="AllowFiltering"/> is false.</summary>
        [Parameter]
        public string? Query { get; set; }

        /// <summary>Raised when <see cref="Query"/> changes. Required for <c>@bind-Query</c>.</summary>
        [Parameter]
        public EventCallback<string?> QueryChanged { get; set; }

        /// <summary>Gets or sets whether the built-in match ignores case. The default is true.</summary>
        [Parameter]
        public bool IgnoreCase { get; set; } = true;

        /// <summary>Gets or sets whether the built-in match ignores accents. The default is false.</summary>
        [Parameter]
        public bool IgnoreAccent { get; set; }

        /// <summary>Gets or sets the filter input placeholder. Falls back to a localized search prompt.</summary>
        [Parameter]
        public string? FilterBarPlaceholder { get; set; }

        /// <summary>Gets or sets the sort order. The default is <see cref="ListSortOrder.None"/>.</summary>
        [Parameter]
        public ListSortOrder SortOrder { get; set; } = ListSortOrder.None;

        /// <summary>Gets or sets whether pointer drag and drop is enabled, within the list and to another flat list of the same item type. The default is false. It has no effect when <see cref="ChildItemsField"/> or <see cref="ChildItemsSelector"/> is configured.</summary>
        [Parameter]
        public bool AllowDragAndDrop { get; set; }

        /// <summary>Gets or sets whether state is persisted. Requires <see cref="Id"/>; complex reference items also require a stable key.</summary>
        [Parameter]
        public bool EnablePersistence { get; set; }

        /// <summary>Gets or sets an optional persistence key suffix.</summary>
        [Parameter]
        public string? PersistenceKey { get; set; }

        /// <summary>Gets or sets unmatched attributes splatted onto the root.</summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        /// <summary>Gets or sets the item template. When set, default item chrome is not rendered.</summary>
        [Parameter]
        public RenderFragment<TItem>? ItemTemplate { get; set; }

        /// <summary>Gets or sets the group header template.</summary>
        [Parameter]
        public RenderFragment<string>? GroupTemplate { get; set; }

        /// <summary>Gets or sets the header template.</summary>
        [Parameter]
        public RenderFragment? HeaderTemplate { get; set; }

        /// <summary>Gets or sets the footer template.</summary>
        [Parameter]
        public RenderFragment? FooterTemplate { get; set; }

        /// <summary>Gets or sets the template shown when the source is empty.</summary>
        [Parameter]
        public RenderFragment? EmptyTemplate { get; set; }

        /// <summary>Gets or sets the template shown while <see cref="IsLoading"/> is true and <see cref="HasError"/> is false.</summary>
        [Parameter]
        public RenderFragment? LoadingTemplate { get; set; }

        /// <summary>Gets or sets the template shown while <see cref="HasError"/> is true. It wins over loading.</summary>
        [Parameter]
        public RenderFragment? ErrorTemplate { get; set; }

        /// <summary>Raised before a selection change. Cancel suppresses later callbacks.</summary>
        [Parameter]
        public EventCallback<ListSelectionChangingEventArgs<TItem>> SelectionChanging { get; set; }

        /// <summary>Raised after a selection change is committed through the public pipeline.</summary>
        [Parameter]
        public EventCallback<ListSelectionChangedEventArgs<TItem>> SelectionChanged { get; set; }

        /// <summary>Raised when an item is activated.</summary>
        [Parameter]
        public EventCallback<ListItemClickEventArgs<TItem>> OnItemClick { get; set; }

        /// <summary>Raised to customize filtering. The newest request wins.</summary>
        [Parameter]
        public EventCallback<ListFilteringEventArgs<TItem>> Filtering { get; set; }

        /// <summary>Raised before a drag starts.</summary>
        [Parameter]
        public EventCallback<ListDragStartEventArgs<TItem>> DragStart { get; set; }

        /// <summary>Raised before a drop is committed. Cancel keeps the previous order and cancels the whole batch.</summary>
        [Parameter]
        public EventCallback<ListDropEventArgs<TItem>> OnDrop { get; set; }

        /// <summary>Raised after a drop is committed. An external drop is raised on the destination list only.</summary>
        [Parameter]
        public EventCallback<ListDroppedEventArgs<TItem>> Dropped { get; set; }

        private ListSelectionState<TItem> State => _state ??= new ListSelectionState<TItem>(_identity.Key, _identity.KeysEqual);

        private bool ShowError => HasError;

        private bool ShowLoading => IsLoading && !HasError;

        private bool ShowItems => !ShowError && !ShowLoading;

        [Inject]
        private ListDragCoordinator DragCoordinator { get; set; } = default!;

        private bool DragEnabled => AllowDragAndDrop
            && string.IsNullOrWhiteSpace(ChildItemsField)
            && ChildItemsSelector is null;

        private bool HasNestedItems { get; set; }

        private bool IsCheckGrid => CheckMode != ListCheckMode.None
            && SelectionMode != ListSelectionMode.None
            && !HasNestedItems;

        private string RootRole => HasNestedItems
            ? "tree"
            : IsCheckGrid ? "grid"
            : SelectionMode == ListSelectionMode.None ? "list" : "listbox";

        private string ItemRole => HasNestedItems
            ? "treeitem"
            : SelectionMode == ListSelectionMode.None ? "listitem" : "option";

        private string? AriaSelected(ListRow<TItem> row)
        {
            return IsCheckGrid
                ? State.IsSelected(row.Item) ? "true" : "false"
                : AriaSelected(State.IsSelected(row.Item));
        }

        private string NestedGroupId(ListRow<TItem> row)
        {
            int rowIndex = _rows.FindIndex(candidate => candidate.ExpandKey == row.ExpandKey);
            return RootId + "-group-" + rowIndex.ToString(CultureInfo.InvariantCulture);
        }

        private string RootId => string.IsNullOrWhiteSpace(Id) ? "list-" + GetHashCode().ToString(CultureInfo.InvariantCulture) : Id;

        private string DragPreviewStyle => "left: " + (_dragPointerX + 12).ToString(CultureInfo.InvariantCulture) + "px; top: " + (_dragPointerY + 12).ToString(CultureInfo.InvariantCulture) + "px; pointer-events: none;";

        private string RootClass
        {
            get
            {
                string density = Density == ListDensity.Dense ? " e-list-dense" : string.Empty;
                string extra = string.IsNullOrWhiteSpace(CssClass) ? string.Empty : " " + CssClass.Trim();
                string disabled = Disabled ? " e-disabled" : string.Empty;
                string dragActive = _dragSourceKey is not null ? " e-list-drag-active" : string.Empty;
                return "e-list" + density + disabled + dragActive + extra;
            }
        }

        private string? RootStyle
        {
            get
            {
                string style = string.Empty;
                if (!string.IsNullOrWhiteSpace(Height))
                {
                    style += "height:" + Height + ";";
                }

                if (!string.IsNullOrWhiteSpace(MaxHeight))
                {
                    style += "max-height:" + MaxHeight + ";";
                }

                if (!string.IsNullOrWhiteSpace(Height) || !string.IsNullOrWhiteSpace(MaxHeight))
                {
                    style += "overflow:auto;";
                }

                return style.Length == 0 ? null : style;
            }
        }
    }
}
