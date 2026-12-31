using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Renders a hierarchical navigation trail that shows the user's location and allows
    /// navigation to ancestor levels.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Provide crumbs declaratively with <see cref="SfBreadcrumbItem"/> or bind
    /// <see cref="DataSource"/>. Use <see cref="OverflowMode"/> and <see cref="MaxItems"/>
    /// when the trail exceeds available space.
    /// </para>
    /// <para>
    /// The root is exposed as a navigation landmark. The active item sets <c>aria-current="page"</c>.
    /// </para>
    /// <para>
    /// Use <see cref="Appearance"/>, <see cref="ThemeColor"/>, <see cref="Size"/>, and
    /// <see cref="DisplayMode"/> to select built-in visual treatments. Defaults are Ghost
    /// appearance, no link decoration, Default theme color, Medium size, IconAndText, and no overflow UI.
    /// </para>
    /// <para>
    /// <strong>Security:</strong> item <c>Text</c>, <c>Url</c>, <c>IconCss</c> and <c>Id</c> are always encoded as text or
    /// attribute values. Markup placed in a template is the consumer's responsibility.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// &lt;SfBreadcrumb AriaLabel="Breadcrumb"&gt;
    ///   &lt;SfBreadcrumbItem Text="Home" Url="/" /&gt;
    ///   &lt;SfBreadcrumbItem Text="Docs" Url="/docs" /&gt;
    ///   &lt;SfBreadcrumbItem Text="API" /&gt;
    /// &lt;/SfBreadcrumb&gt;
    /// </code>
    /// </example>
    public partial class SfBreadcrumb : SfBaseComponent
    {
        #region Fields

        private readonly List<SfBreadcrumbItem> _children = [];
        private List<BreadcrumbItem> _items = [];
        private List<SfBreadcrumbItem?> _sources = [];
        private object[] _keys = [];
        private ItemSnapshot[]? _snapshot;
        private int _itemsVersion;
        private string _identity = string.Empty;
        private bool _mixedDiagnosed;

        private string _rootId = string.Empty;
        private string? _generatedId;
        private string _rootClass = RootClass;
        private string _menuContentClass = "e-breadcrumb-menu-scope e-breadcrumb";
        private string? _menuContentStyle;
        private string? _direction;
        private Dictionary<string, object> _attributes = [];

        private BreadcrumbOverflowMode _mode = BreadcrumbOverflowMode.None;
        private int _maxItems;
        private BreadcrumbDisplayMode _displayMode;
        private bool _disabled;
        private int _activeIndex = -1;
        private int _internalActiveIndex = -1;
        private string? _previousActiveItem;
        private bool _hasActiveItemSnapshot;
        private BreadcrumbLayout _layout = new([], [], BreadcrumbOverflowControl.None);
        private BreadcrumbMeasurement? _measurement;
        private bool _scrollOverflowing;

        private bool _open;
        private bool _lastOverflowOpen;
        private bool _pendingOpened;
        private FocusIntent _pendingFocus;
        private bool _focusInOverflow;
        private int _menuFocusPosition;
        private Task? _running;
        private int _requestTicket;

        private bool _interactive;
        private bool _needsMeasure;
        private bool _renderRequested;
        private string? _renderSignature;

        private ElementReference _rootElement;
        private ElementReference _scrollElement;
        private PopupAnchor? _anchor;

        #endregion

        private enum FocusIntent
        {
            None,
            FirstRevealed,
            FirstMenuItem,
            LastMenuItem,
            Trigger,
            PreviousVisibleInteractive,
        }

        private enum BreadcrumbElement
        {
            Plain,
            Disabled,
            Current,
            Link,
            Button,
        }

        /// <summary>One li of the visible list: an item index, or -1 for the overflow control.</summary>
        private readonly record struct ListEntry(int Index, bool Last, bool Middle);

        private readonly record struct ItemSnapshot(BreadcrumbItem Item, string? Text, string? Url, string? IconCss, bool Disabled, object? ItemKey, string? Id);

        #region Internal members

        internal string TriggerId => _rootId + "-overflow";

        internal string MenuId => _rootId + "-menu";

        /// <summary>An attribute selector, so a consumer Id with CSS-special characters still matches.</summary>
        private string TriggerSelector => "[id=\"" + TriggerId.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"]";

        private string EffectiveAriaLabel => string.IsNullOrWhiteSpace(AriaLabel)
            ? BreadcrumbResources.Get(Localizer, BreadcrumbResources.LabelKey, BreadcrumbResources.LabelFallback)
            : AriaLabel;

        private string ShowMoreLabel => BreadcrumbResources.Get(Localizer, BreadcrumbResources.ShowMoreKey, BreadcrumbResources.ShowMoreFallback);

        private string ScrollRegionLabel => BreadcrumbResources.Get(Localizer, BreadcrumbResources.ScrollRegionKey, BreadcrumbResources.ScrollRegionFallback);

        private bool ModeUsesWidth => _mode is BreadcrumbOverflowMode.Collapsed or BreadcrumbOverflowMode.Menu;

        private bool RenderMeasureMirror => _interactive && ModeUsesWidth && _items.Count > 0;

        private bool CanOpen => _layout.HasHidden && _mode is BreadcrumbOverflowMode.Collapsed or BreadcrumbOverflowMode.Menu;

        #endregion

        #region Rendering state

        private void ApplyParameters()
        {
            _rootId = string.IsNullOrWhiteSpace(Id) ? (_generatedId ??= IdService.NextId()) : Id;
            // Anchor the menu by the trigger's id: the trigger is created and removed as the mode and layout change, so an
            // element reference captured earlier can point at no element and leave the popup unplaced.
            if (_anchor?.Selector != TriggerSelector)
            {
                _anchor = PopupAnchor.FromSelector(TriggerSelector);
            }
            _mode = BreadcrumbOverflowCalculator.NormalizeMode(OverflowMode);
            _maxItems = BreadcrumbOverflowCalculator.NormalizeMaxItems(MaxItems);
            _displayMode = Enum.IsDefined(DisplayMode) ? DisplayMode : BreadcrumbDisplayMode.IconAndText;
            _disabled = Disabled;

            bool globalRtl = SyncfusionService?._options?.EnableRtl ?? false;
            // null inherits: no dir attribute, so the parent or document direction applies (TBC-RTL-001).
            _direction = EnableRtl is null ? (globalRtl ? "rtl" : null) : (EnableRtl.Value ? "rtl" : "ltr");

            _attributes = HtmlAttributes is null ? [] : new Dictionary<string, object>(HtmlAttributes, StringComparer.OrdinalIgnoreCase);
            string? consumerClass = _attributes.TryGetValue("class", out object? value) ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;
            // The effective id, class, aria-label and dir are owned by the component (TBC-ARIA-003).
            _ = _attributes.Remove("class");
            _ = _attributes.Remove("id");
            _ = _attributes.Remove("aria-label");
            _ = _attributes.Remove("dir");

            List<string> classes =
            [
                RootClass,
                "e-breadcrumb-appearance-" + AppearanceToken(Appearance),
                "e-breadcrumb-link-decoration-" + LinkDecorationToken(LinkDecoration),
                "e-breadcrumb-theme-" + ThemeToken(ThemeColor),
                "e-breadcrumb-size-" + SizeToken(Size),
                "e-breadcrumb-display-" + DisplayToken(_displayMode),
                "e-breadcrumb-mode-" + ModeToken(_mode),
            ];
            if (_disabled)
            {
                classes.Add("e-disabled");
            }
            if (!string.IsNullOrWhiteSpace(consumerClass))
            {
                classes.Add(consumerClass.Trim());
            }
            if (!string.IsNullOrWhiteSpace(CssClass))
            {
                classes.Add(CssClass.Trim());
            }
            _rootClass = string.Join(' ', classes);
            _menuContentClass = string.Join(' ', "e-breadcrumb-menu-scope", _rootClass);
            _menuContentStyle = _attributes.TryGetValue("style", out object? style)
                ? Convert.ToString(style, CultureInfo.InvariantCulture)
                : null;
        }

        internal static string AppearanceToken(BreadcrumbAppearance value)
        {
            return value switch
            {
                BreadcrumbAppearance.Solid => "solid",
                BreadcrumbAppearance.Outline => "outline",
                BreadcrumbAppearance.Subtle => "subtle",
                BreadcrumbAppearance.Ghost => "ghost",
                _ => "ghost",
            };
        }

        internal static string LinkDecorationToken(BreadcrumbLinkDecoration value)
        {
            return value switch
            {
                BreadcrumbLinkDecoration.Underline => "underline",
                BreadcrumbLinkDecoration.UnderlineOnHover => "underline-on-hover",
                _ => "none",
            };
        }

        internal static string ThemeToken(BreadcrumbThemeColor value)
        {
            return value switch
            {
                BreadcrumbThemeColor.Default => "default",
                BreadcrumbThemeColor.Primary => "primary",
                BreadcrumbThemeColor.Success => "success",
                BreadcrumbThemeColor.Warning => "warning",
                BreadcrumbThemeColor.Danger => "danger",
                _ => "primary",
            };
        }

        internal static string SizeToken(BreadcrumbSize value)
        {
            return value switch
            {
                BreadcrumbSize.Small => "small",
                BreadcrumbSize.Medium => "medium",
                BreadcrumbSize.Large => "large",
                BreadcrumbSize.ExtraLarge => "extra-large",
                _ => "medium",
            };
        }

        internal static string DisplayToken(BreadcrumbDisplayMode value)
        {
            return value switch
            {
                BreadcrumbDisplayMode.IconAndText => "icon-and-text",
                BreadcrumbDisplayMode.IconOnly => "icon-only",
                BreadcrumbDisplayMode.TextOnly => "text-only",
                _ => "icon-and-text",
            };
        }

        private static string ModeToken(BreadcrumbOverflowMode value)
        {
            return value switch
            {
                BreadcrumbOverflowMode.None => "none",
                BreadcrumbOverflowMode.Hidden => "hidden",
                BreadcrumbOverflowMode.Collapsed => "collapsed",
                BreadcrumbOverflowMode.Menu => "menu",
                BreadcrumbOverflowMode.Wrap => "wrap",
                BreadcrumbOverflowMode.Scroll => "scroll",
                _ => "none",
            };
        }

        private void ComputeLayout()
        {
            _activeIndex = !ActiveItemChanged.HasDelegate && _internalActiveIndex >= 0 && _internalActiveIndex < _items.Count
                ? _internalActiveIndex
                : BreadcrumbActiveResolver.Resolve(_items, ActiveItem);
            int displayEndpoint = _activeIndex >= 0 ? _activeIndex : _items.Count - 1;
            _layout = BreadcrumbOverflowCalculator.Calculate(_mode, _items.Count, _maxItems, ModeUsesWidth ? _measurement : null, displayEndpoint);
            if (_menuFocusPosition >= _layout.Hidden.Count)
            {
                _menuFocusPosition = 0;
            }
        }

        private string VisualSignature()
        {
            return string.Join('|', _rootClass, _direction);
        }

        private string RenderSignature()
        {
            return string.Join('|',
                _itemsVersion,
                _activeIndex,
                _rootClass,
                _rootId,
                _direction,
                EffectiveAriaLabel,
                _maxItems,
                _open,
                EnableNavigation,
                EnableActiveItemNavigation,
                OnItemClick.HasDelegate,
                _scrollOverflowing,
                _interactive,
                _menuFocusPosition,
                string.Join(',', _layout.Visible),
                string.Join(',', _layout.Hidden),
                _attributes.Count);
        }

        /// <summary>
        /// The li entries in DOM order: the overflow control follows the first item, and revealed Collapsed items follow
        /// the control.
        /// </summary>
        private List<ListEntry> ListEntries()
        {
            List<ListEntry> entries = new(_layout.Visible.Count + _layout.Hidden.Count + 1);
            for (int position = 0; position < _layout.Visible.Count; position++)
            {
                entries.Add(new ListEntry(_layout.Visible[position], position == _layout.Visible.Count - 1, Middle: false));
                if (position == 0 && _layout.Control != BreadcrumbOverflowControl.None)
                {
                    if (!_open || _layout.Control != BreadcrumbOverflowControl.Collapsed)
                    {
                        entries.Add(new ListEntry(-1, Last: false, Middle: false));
                    }
                    if (_open && _layout.Control == BreadcrumbOverflowControl.Collapsed)
                    {
                        entries.AddRange(_layout.Hidden.Select(hidden => new ListEntry(hidden, Last: false, Middle: true)));
                    }
                }
            }
            return entries;
        }

        private void RequestRender()
        {
            _renderRequested = true;
            StateHasChanged();
        }

        /// <summary>The element of an item by the first matching row of the Spec R4.2 table (TBC-NAV-002–TBC-NAV-007).</summary>
        private BreadcrumbElement ElementFor(int index)
        {
            BreadcrumbItem item = _items[index];
            return (_disabled || item.Disabled, index == _activeIndex && !EnableActiveItemNavigation, !string.IsNullOrEmpty(item.Url)) switch
            {
                (true, _, _) => BreadcrumbElement.Disabled,
                (_, true, _) => BreadcrumbElement.Current,
                (_, _, true) => EnableNavigation ? BreadcrumbElement.Link : BreadcrumbElement.Button,
                _ => OnItemClick.HasDelegate ? BreadcrumbElement.Button : BreadcrumbElement.Plain,
            };
        }

        private string? DisabledRole(int index)
        {
            return index == _activeIndex && !EnableActiveItemNavigation
                ? null
                : !string.IsNullOrEmpty(_items[index].Url)
                    ? (EnableNavigation ? "link" : "button")
                    : OnItemClick.HasDelegate ? "button" : null;
        }

        private string ItemClass(int index, bool middle)
        {
            BreadcrumbItem item = _items[index];
            SfBreadcrumbItem? source = _sources[index];
            List<string> classes = ["e-breadcrumb-item"];
            bool builtIn = source?.ChildContent is null && ItemTemplate is null;
            if (builtIn && !string.IsNullOrWhiteSpace(item.IconCss) && _displayMode != BreadcrumbDisplayMode.TextOnly)
            {
                classes.Add("e-icon-item");
            }
            if (index == _activeIndex)
            {
                classes.Add("e-active");
            }
            if (_disabled || item.Disabled)
            {
                classes.Add("e-disabled");
            }
            if (middle)
            {
                classes.Add("e-breadcrumb-revealed");
            }
            if (!string.IsNullOrWhiteSpace(source?.CssClass))
            {
                classes.Add(source.CssClass.Trim());
            }
            return string.Join(' ', classes);
        }

        private string ContentClass(int index, string className)
        {
            return _sources[index]?.ChildContent is not null || ItemTemplate is not null
                ? className + " e-breadcrumb-custom-content"
                : className;
        }

        private string ElementId(int index)
        {
            return _rootId + "-item-" + index.ToString(CultureInfo.InvariantCulture);
        }

        private string MenuItemId(int index)
        {
            return _rootId + "-menuitem-" + index.ToString(CultureInfo.InvariantCulture);
        }

        private string? AriaCurrent(int index)
        {
            return index == _activeIndex ? "page" : null;
        }

        private bool IsItemDisabled(int index)
        {
            return _disabled || _items[index].Disabled;
        }

        private bool IsMenuLink(int index)
        {
            return EnableNavigation && !string.IsNullOrEmpty(_items[index].Url);
        }

        #endregion
    }
}
