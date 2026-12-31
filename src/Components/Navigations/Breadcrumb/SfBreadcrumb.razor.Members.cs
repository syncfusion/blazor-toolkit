using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfBreadcrumb
    {
        /// <summary>
        /// Gets or sets the items used to generate the breadcrumb trail.
        /// </summary>
        /// <remarks>
        /// The source is re-enumerated when the parent supplies updated parameters or triggers a render.
        /// In-place collection mutation does not itself trigger rendering; the consumer must cause a parent
        /// render after mutation. The component does not subscribe to collection-change notifications.
        /// </remarks>
        /// <value>
        /// A sequence of <see cref="BreadcrumbItem"/> values, or <see langword="null"/> when using declarative items only.
        /// </value>
        [Parameter]
        public IEnumerable<BreadcrumbItem>? DataSource { get; set; }

        /// <summary>
        /// Gets or sets declarative child content, typically <see cref="SfBreadcrumbItem"/> instances.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>; the default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Gets or sets whether non-disabled crumbs with a URL perform built-in navigation when activated.
        /// </summary>
        /// <value>The default is <see langword="true"/>.</value>
        [Parameter]
        public bool EnableNavigation { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the active (current) crumb also performs built-in navigation when activated.
        /// </summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool EnableActiveItemNavigation { get; set; }

        /// <summary>
        /// Gets or sets the URL or key that identifies the active crumb.
        /// </summary>
        /// <remarks>
        /// When null, empty, or whitespace, the last item is treated as the active item.
        /// When <see cref="ActiveItemChanged"/> has no delegate, activating another item updates
        /// the active item internally for the lifetime of this component instance. A changed
        /// <see cref="ActiveItem"/> parameter replaces that internal selection. When the callback
        /// has a delegate, active-item state remains controlled by the parent.
        /// </remarks>
        /// <value>An active item identifier, or <see langword="null"/>.</value>
        [Parameter]
        public string? ActiveItem { get; set; }

        /// <summary>
        /// Gets or sets the callback raised when <see cref="ActiveItem"/> changes.
        /// </summary>
        /// <remarks>
        /// Enables <c>@bind-ActiveItem</c>. Raised when user activation selects a different
        /// resolved item; parent parameter updates, data refresh, and initial resolution do not echo.
        /// When a delegate is supplied, the parent owns the active-item state; when omitted,
        /// <see cref="SfBreadcrumb"/> updates its active selection internally after activation.
        /// The callback value is the selected item's URL when present, otherwise its
        /// <see cref="BreadcrumbItem.ItemKey"/> string representation, or <see langword="null"/>
        /// when neither is available.
        /// </remarks>
        /// <value>An <see cref="EventCallback{TValue}"/> of an optional string.</value>
        [Parameter]
        public EventCallback<string?> ActiveItemChanged { get; set; }

        /// <summary>
        /// Gets or sets whether the entire breadcrumb is non-interactive.
        /// </summary>
        /// <value>
        /// <see langword="true"/> to disable all interaction; otherwise <see langword="false"/>.
        /// </value>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// Gets or sets the built-in visual treatment of the breadcrumb.
        /// </summary>
        /// <remarks>Undefined enum values use <see cref="BreadcrumbAppearance.Ghost"/>.</remarks>
        /// <value>The default is <see cref="BreadcrumbAppearance.Ghost"/>.</value>
        [Parameter]
        public BreadcrumbAppearance Appearance { get; set; } = BreadcrumbAppearance.Ghost;

        /// <summary>
        /// Gets or sets the decoration applied to built-in URL links.
        /// </summary>
        /// <remarks>Decoration does not style consumer-owned template visuals.</remarks>
        /// <value>The default is <see cref="BreadcrumbLinkDecoration.None"/>.</value>
        [Parameter]
        public BreadcrumbLinkDecoration LinkDecoration { get; set; } = BreadcrumbLinkDecoration.None;

        /// <summary>
        /// Gets or sets the Toolkit theme color family of the breadcrumb.
        /// </summary>
        /// <remarks><see cref="BreadcrumbThemeColor.Default"/> uses Fluent neutral tokens. Undefined enum values use <see cref="BreadcrumbThemeColor.Primary"/>.</remarks>
        /// <value>The default is <see cref="BreadcrumbThemeColor.Default"/>.</value>
        [Parameter]
        public BreadcrumbThemeColor ThemeColor { get; set; } = BreadcrumbThemeColor.Default;

        /// <summary>
        /// Gets or sets the built-in text and icon size of the breadcrumb.
        /// </summary>
        /// <remarks>Undefined enum values use <see cref="BreadcrumbSize.Medium"/>.</remarks>
        /// <value>The default is <see cref="BreadcrumbSize.Medium"/> (14 pixels).</value>
        [Parameter]
        public BreadcrumbSize Size { get; set; } = BreadcrumbSize.Medium;

        /// <summary>
        /// Gets or sets how built-in item icons and text are displayed.
        /// </summary>
        /// <remarks>
        /// In IconOnly mode, supplied item text remains available to assistive technology.
        /// Custom content takes precedence over this built-in mode; declarative SfBreadcrumbItem.ChildContent
        /// takes precedence over ItemTemplate when both apply to a declarative item.
        /// Undefined enum values use <see cref="BreadcrumbDisplayMode.IconAndText"/>.
        /// </remarks>
        /// <value>The default is <see cref="BreadcrumbDisplayMode.IconAndText"/>.</value>
        [Parameter]
        public BreadcrumbDisplayMode DisplayMode { get; set; } = BreadcrumbDisplayMode.IconAndText;

        /// <summary>
        /// Gets or sets the maximum number of visible items in Hidden mode.
        /// </summary>
        /// <remarks>
        /// Values less than zero are normalized to <c>0</c>. A value of <c>0</c> disables
        /// count-based overflow. Other overflow modes retain their mode-specific behavior.
        /// </remarks>
        /// <value>The default is <c>0</c>.</value>
        [Parameter]
        public int MaxItems { get; set; }

        /// <summary>
        /// Gets or sets how items are displayed when the trail exceeds <see cref="MaxItems"/> or available width.
        /// </summary>
        /// <remarks>
        /// In <see cref="BreadcrumbOverflowMode.Collapsed"/> mode, activating an item leaves the middle items
        /// expanded while the component instance, effective items, and mode remain unchanged. An effective-item
        /// or mode change resets the expanded state; component recreation does not preserve it.
        /// </remarks>
        /// <value>The default is <see cref="BreadcrumbOverflowMode.None"/>.</value>
        [Parameter]
        public BreadcrumbOverflowMode OverflowMode { get; set; } = BreadcrumbOverflowMode.None;

        /// <summary>
        /// Gets or sets whether the Collapsed middle items are expanded or the Menu overflow is open.
        /// </summary>
        /// <value>The default is <see langword="false"/>.</value>
        [Parameter]
        public bool OverflowOpen { get; set; }

        /// <summary>Gets or sets the callback raised when <see cref="OverflowOpen"/> changes.</summary>
        [Parameter]
        public EventCallback<bool> OverflowOpenChanged { get; set; }

        /// <summary>
        /// Gets or sets a template that defines the appearance of each crumb.
        /// </summary>
        /// <remarks>
        /// Templates are developer-owned. Item data is always encoded by the built-in content; raw markup placed in a
        /// template, for example a <see cref="MarkupString"/>, is the consumer's security responsibility.
        /// </remarks>
        /// <value>
        /// A <see cref="RenderFragment{TValue}"/> of <see cref="BreadcrumbItem"/>, or <see langword="null"/>.
        /// </value>
        [Parameter]
        public RenderFragment<BreadcrumbItem>? ItemTemplate { get; set; }

        /// <summary>
        /// Gets or sets a template that defines the separator between crumbs.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>, or <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? SeparatorTemplate { get; set; }

        /// <summary>
        /// Gets or sets the template shown when there are no crumbs.
        /// </summary>
        /// <value>A <see cref="RenderFragment"/>, or <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? EmptyTemplate { get; set; }

        /// <summary>
        /// Gets or sets the accessible name of the breadcrumb navigation landmark.
        /// </summary>
        /// <value>
        /// A non-empty supplied string used unchanged for <c>aria-label</c>. When null, empty,
        /// or whitespace, the Toolkit-localized breadcrumb label is used with an invariant
        /// <c>Breadcrumb</c> fallback.
        /// </value>
        [Parameter]
        public string? AriaLabel { get; set; }

        /// <summary>
        /// Gets or sets additional CSS class names applied to the root element.
        /// </summary>
        /// <value>Space-separated class names, or <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>
        /// Gets or sets the id attribute of the root element.
        /// </summary>
        /// <value>A unique element id, or <see langword="null"/>.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets additional HTML attributes applied to the root element.
        /// </summary>
        /// <value>A dictionary of attribute names and values, or <see langword="null"/>.</value>
        [Parameter(CaptureUnmatchedValues = true)]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        /// <summary>
        /// Gets or sets whether the breadcrumb renders in right-to-left direction.
        /// </summary>
        /// <value>
        /// <see langword="true"/> forces RTL; <see langword="false"/> forces LTR;
        /// <see langword="null"/> inherits the effective parent/document direction.
        /// </value>
        [Parameter]
        public bool? EnableRtl { get; set; }

        /// <summary>
        /// Gets or sets the callback raised when a crumb is activated.
        /// </summary>
        /// <remarks>
        /// Set <see cref="BreadcrumbItemClickEventArgs.Cancel"/> to block built-in navigation
        /// when <see cref="EnableNavigation"/> is <see langword="true"/>. For URL-bearing crumbs,
        /// the browser's default navigation is prevented while this callback is awaited. A callback
        /// failure is surfaced and does not trigger fallback navigation.
        /// </remarks>
        /// <value>An <see cref="EventCallback{TValue}"/> of <see cref="BreadcrumbItemClickEventArgs"/>.</value>
        [Parameter]
        public EventCallback<BreadcrumbItemClickEventArgs> OnItemClick { get; set; }

        /// <summary>Gets or sets the callback raised before overflow opens; the operation can be cancelled.</summary>
        [Parameter]
        public EventCallback<BreadcrumbOverflowOpeningEventArgs> OverflowOpening { get; set; }

        /// <summary>Gets or sets the callback raised after overflow has rendered open.</summary>
        [Parameter]
        public EventCallback<BreadcrumbOverflowOpenedEventArgs> OverflowOpened { get; set; }

        /// <summary>Gets or sets the callback raised before overflow closes; the operation can be cancelled.</summary>
        [Parameter]
        public EventCallback<BreadcrumbOverflowClosingEventArgs> OverflowClosing { get; set; }

        /// <summary>Gets or sets the callback raised after overflow closes.</summary>
        [Parameter]
        public EventCallback<BreadcrumbOverflowClosedEventArgs> OverflowClosed { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        [Inject]
        private BreadcrumbIdService IdService { get; set; } = default!;

        [Inject]
        private IStringLocalizer? Localizer { get; set; }

        [Inject]
        private ILogger<SfBreadcrumb>? Logger { get; set; }
    }
}
