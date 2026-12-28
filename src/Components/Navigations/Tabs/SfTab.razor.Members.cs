using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfTab<TItem>
    {
        /// <summary>Gets or sets the declarative <see cref="SfTabItem"/> children.</summary>
        /// <value>The children. Mutually exclusive with <see cref="Items"/>. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>Gets or sets the data-bound items.</summary>
        /// <value>The items. Mutually exclusive with <see cref="ChildContent"/>. The default is <see langword="null"/>.</value>
        /// <remarks>The component never mutates this collection when tabs close, pin, or reorder.</remarks>
        [Parameter]
        public IEnumerable<TItem>? Items { get; set; }

        /// <summary>Gets or sets the rendered index of the selected tab.</summary>
        /// <value>A zero-based index, or -1 when there is no enabled visible tab. The default is 0.</value>
        [Parameter]
        public int SelectedIndex { get; set; }

        /// <summary>Gets or sets the callback raised when <see cref="SelectedIndex"/> changes.</summary>
        /// <value>The callback. A delegate makes the index controlled.</value>
        [Parameter]
        public EventCallback<int> SelectedIndexChanged { get; set; }

        /// <summary>Gets or sets the selected data item.</summary>
        /// <value>The item, or <see langword="null"/> when none is selected.</value>
        [Parameter]
        public TItem? SelectedItem { get; set; }

        /// <summary>Gets or sets the callback raised when <see cref="SelectedItem"/> changes.</summary>
        /// <value>The callback. A delegate makes the item controlled for data-bound tabs.</value>
        [Parameter]
        public EventCallback<TItem?> SelectedItemChanged { get; set; }

        /// <summary>Gets or sets the function that returns the unique stable ID of a data item.</summary>
        /// <value>The key selector. Required for data-bound URL binding, persistence, pinning, and reordering.</value>
        [Parameter]
        public Func<TItem, string>? ItemKey { get; set; }

        /// <summary>Gets or sets the name of the property that provides the header text.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? HeaderField { get; set; }

        /// <summary>Gets or sets the function that provides the header text. It wins over <see cref="HeaderField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, string>? HeaderSelector { get; set; }

        /// <summary>Gets or sets the name of the property that provides the panel text.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? ContentField { get; set; }

        /// <summary>Gets or sets the function that provides the panel content. It wins over <see cref="ContentField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, RenderFragment>? ContentSelector { get; set; }

        /// <summary>Gets or sets the name of the Boolean property that disables a tab.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? DisabledField { get; set; }

        /// <summary>Gets or sets the function that disables a tab. It wins over <see cref="DisabledField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, bool>? DisabledSelector { get; set; }

        /// <summary>Gets or sets the name of the Boolean property that shows a tab.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? VisibleField { get; set; }

        /// <summary>Gets or sets the function that shows a tab. It wins over <see cref="VisibleField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, bool>? VisibleSelector { get; set; }

        /// <summary>Gets or sets the name of the Boolean property that makes a tab closable.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? ClosableField { get; set; }

        /// <summary>Gets or sets the function that makes a tab closable. It wins over <see cref="ClosableField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, bool>? ClosableSelector { get; set; }

        /// <summary>Gets or sets the name of the Boolean property that pins a tab.</summary>
        /// <value>The property name. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? PinnedField { get; set; }

        /// <summary>Gets or sets the function that pins a tab. It wins over <see cref="PinnedField"/>.</summary>
        /// <value>The selector. The default is <see langword="null"/>.</value>
        [Parameter]
        public Func<TItem, bool>? PinnedSelector { get; set; }

        /// <summary>Gets or sets the per-item header template.</summary>
        /// <value>The template. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment<TItem>? HeaderTemplate { get; set; }

        /// <summary>Gets or sets the per-item content template.</summary>
        /// <value>The template. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment<TItem>? ContentTemplate { get; set; }

        /// <summary>Gets or sets additional CSS classes for the root element.</summary>
        /// <value>The classes. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>Gets or sets the ID of the root element and the scope of generated tab and panel IDs.</summary>
        /// <value>The ID. When <see langword="null"/>, a deterministic <c>tab-{n}</c> scope is used.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>Gets or sets the accessible name of the tab list.</summary>
        /// <value>The name. Exactly one of <see cref="AriaLabel"/> and <see cref="AriaLabelledBy"/> must be set.</value>
        [Parameter]
        public string? AriaLabel { get; set; }

        /// <summary>Gets or sets the ID of the element that names the tab list.</summary>
        /// <value>The element ID. Exactly one of <see cref="AriaLabel"/> and <see cref="AriaLabelledBy"/> must be set.</value>
        [Parameter]
        public string? AriaLabelledBy { get; set; }

        /// <summary>Gets or sets a value indicating whether the entire tab strip is disabled.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>Gets or sets the CSS width of the root element.</summary>
        /// <value>A CSS width value. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? Width { get; set; }

        /// <summary>Gets or sets the CSS height of the root element.</summary>
        /// <value>A CSS height value. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? Height { get; set; }

        /// <summary>Gets or sets a value indicating whether tabs show close buttons.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool AllowClose { get; set; }

        /// <summary>Gets or sets a value indicating whether tabs can be pinned and unpinned.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool AllowPin { get; set; }

        /// <summary>Gets or sets a value indicating whether tabs can be reordered by pointer, touch, and keyboard.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool AllowReorder { get; set; }

        /// <summary>Gets or sets how headers that do not fit are handled.</summary>
        /// <value>The default is <see cref="TabOverflowMode.Auto"/>.</value>
        [Parameter]
        public TabOverflowMode OverflowMode { get; set; } = TabOverflowMode.Auto;

        /// <summary>Gets or sets the side of the content on which the tab headers are placed.</summary>
        /// <value>The default is <see cref="TabOrientation.Top"/>. An undefined value is treated as <see cref="TabOrientation.Top"/>.</value>
        /// <remarks>
        /// <see cref="TabOrientation.Left"/> and <see cref="TabOrientation.Right"/> render a vertical tab list
        /// (<c>aria-orientation="vertical"</c>) navigated with the Up and Down arrow keys. The selected tab and other
        /// state are kept when the value changes at run time.
        /// </remarks>
        [Parameter]
        public TabOrientation Orientation { get; set; } = TabOrientation.Top;

        /// <summary>Gets or sets a value indicating whether panel content is mounted on first activation.</summary>
        /// <value><see langword="false"/> mounts all panel content on the first render. The default is <see langword="true"/>.</value>
        [Parameter]
        public bool LoadOnDemand { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether activated inactive panels stay mounted.</summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool KeepAlive { get; set; }

        /// <summary>Gets or sets a value indicating whether a touch swipe on the panel selects the neighbouring tab.</summary>
        /// <value>The default is <see langword="true"/>.</value>
        [Parameter]
        public bool EnableSwipe { get; set; } = true;

        /// <summary>Gets or sets the browser storage used to persist the selected tab ID.</summary>
        /// <value>The default is <see cref="TabStatePersistence.None"/>.</value>
        [Parameter]
        public TabStatePersistence StatePersistence { get; set; }

        /// <summary>Gets or sets the key that scopes the persisted selection.</summary>
        /// <value>The key. Required when <see cref="StatePersistence"/> is not <see cref="TabStatePersistence.None"/>.</value>
        [Parameter]
        public string? PersistenceKey { get; set; }

        /// <summary>Gets or sets where the selected tab ID is written in the URL.</summary>
        /// <value>The default is <see cref="TabUrlBindingMode.None"/>.</value>
        [Parameter]
        public TabUrlBindingMode UrlBinding { get; set; }

        /// <summary>Gets or sets the query parameter name used by <see cref="TabUrlBindingMode.Query"/>.</summary>
        /// <value>The parameter name. Required for Query mode.</value>
        [Parameter]
        [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "The value is a query parameter name, not a URI.")]
        public string? UrlParameterName { get; set; }

        /// <summary>Gets or sets how URL updates affect browser history.</summary>
        /// <value>The default is <see cref="TabUrlUpdateMode.Replace"/>.</value>
        [Parameter]
        public TabUrlUpdateMode UrlUpdateMode { get; set; }

        /// <summary>Gets or sets the header appearance.</summary>
        /// <value>The default is <see cref="TabHeaderStyle.Default"/>.</value>
        [Parameter]
        public TabHeaderStyle HeaderStyle { get; set; }

        /// <summary>Gets or sets additional attributes applied to the root element.</summary>
        /// <value>The attributes. Reserved accessibility attributes are rejected.</value>
        [Parameter(CaptureUnmatchedValues = true)]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? AdditionalAttributes { get; set; }

        /// <summary>Gets or sets the cancellable event raised before a tab is selected.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabSelectingEventArgs<TItem>> Selecting { get; set; }

        /// <summary>Gets or sets the event raised after a selection is applied.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabSelectedEventArgs<TItem>> Selected { get; set; }

        /// <summary>Gets or sets the cancellable event raised before a tab closes.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabClosingEventArgs<TItem>> Closing { get; set; }

        /// <summary>Gets or sets the event raised after a tab is removed from the view.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabClosedEventArgs<TItem>> Closed { get; set; }

        /// <summary>Gets or sets the cancellable event raised before a pin state changes.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabPinningEventArgs> PinChanging { get; set; }

        /// <summary>Gets or sets the event raised after a pin state is applied.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabPinnedEventArgs> PinnedChanged { get; set; }

        /// <summary>Gets or sets the cancellable event raised before a tab moves.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabReorderingEventArgs> Reordering { get; set; }

        /// <summary>Gets or sets the event raised after a tab moves. It includes the new ordered stable IDs.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabReorderedEventArgs> Reordered { get; set; }

        /// <summary>Gets or sets the event raised when browser storage cannot be read or written.</summary>
        /// <value>The callback.</value>
        [Parameter]
        public EventCallback<TabPersistenceFailedEventArgs> PersistenceFailed { get; set; }
    }
}
