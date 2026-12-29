using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// A layout shell for an application header or footer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Put branding, a title, and commands in <see cref="ChildContent"/>.
    /// When space is limited, command buttons rendered by <see cref="SfButton"/> in child content
    /// are moved into an accessible overflow menu. Title, leading and navigation content, search,
    /// spacers, and separators remain inline.
    /// </para>
    /// <para>
    /// <see cref="AppBarPosition.Top"/> renders a <c>header</c>. <see cref="AppBarPosition.Bottom"/> renders a <c>footer</c>.
    /// Changing <see cref="Position"/> recreates the host element and does not preserve child state.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <SfAppBar Title="Inbox" Color="AppBarColor.Primary">
    ///     <SfButton CssClass="e-inherit" Content="Menu" />
    ///     <AppBarSpacer />
    ///     <SfButton CssClass="e-inherit" Content="Sign in" />
    /// </SfAppBar>
    /// ]]></code>
    /// </example>
    public partial class SfAppBar : SfBaseComponent
    {
        #region Fields

        private const string RootClass = "e-appbar";
        private const string ScriptPath = "./_content/Syncfusion.Blazor.Toolkit/scripts/appbar.js";
        private const string HostEnvironmentTypeName = "Microsoft.Extensions.Hosting.IHostEnvironment, Microsoft.Extensions.Hosting.Abstractions";
        private const string WebAssemblyHostEnvironmentTypeName = "Microsoft.AspNetCore.Components.WebAssembly.Hosting.IWebAssemblyHostEnvironment, Microsoft.AspNetCore.Components.WebAssembly";

        private static readonly Action<ILogger, string, Exception?> _logMultipleContextualHosts =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logMultipleContextualHosts)),
                "SfAppBar: Another app bar already hosts contextual content; app bar '{AppBarId}' does not show it.");

        private static readonly Action<ILogger, string, Exception?> _logNegativeElevation =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logNegativeElevation)),
                "SfAppBar: Elevation is negative on app bar '{AppBarId}'; 0 is used.");

        private static readonly Action<ILogger, string, string, Exception?> _logInvalidInset =
            LoggerMessage.Define<string, string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logInvalidInset)),
                "SfAppBar: {Parameter} on app bar '{AppBarId}' contains characters that are not allowed in a CSS length; 0 is used.");

        private static readonly Action<ILogger, string, string, Exception?> _logInvalidParameter =
            LoggerMessage.Define<string, string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logInvalidParameter)),
                "SfAppBar: {Parameter} has an invalid value on app bar '{AppBarId}'; the default is used.");

        private static readonly Action<ILogger, string, Exception?> _logInvalidTitleLevel =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logInvalidTitleLevel)),
                "SfAppBar: TitleLevel must be between 1 and 6 on app bar '{AppBarId}'; the title renders as plain text.");

        private static readonly Action<ILogger, string, Exception?> _logShowBackWithoutHandler =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logShowBackWithoutHandler)),
                "SfAppBar: ShowBack is true on app bar '{AppBarId}' but OnBack has no handler; the back button does nothing.");

        private static readonly Action<ILogger, string, Exception?> _logLeadingContentSuppressesBack =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logLeadingContentSuppressesBack)),
                "SfAppBar: LeadingContent and ShowBack are both set on app bar '{AppBarId}'; the back button is not rendered.");

        private static readonly Action<ILogger, string, string, Exception?> _logStaticScrollEffect =
            LoggerMessage.Define<string, string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logStaticScrollEffect)),
                "SfAppBar: {Parameter} has no effect on app bar '{AppBarId}' because Placement is Static.");

        private static readonly Action<ILogger, string, Exception?> _logMissingScrollTarget =
            LoggerMessage.Define<string>(
                LogLevel.Warning,
                new EventId(0, nameof(_logMissingScrollTarget)),
                "SfAppBar: ScrollTarget does not refer to a rendered element on app bar '{AppBarId}'; the nearest scrollable ancestor is used.");

        /// <exclude />
        private bool? _isDevelopment;

        /// <exclude />
        private bool _createdInvoked;

        /// <exclude />
        private bool _scrollAttached;

        /// <exclude />
        private ElementReference? _interactionsElement;

        /// <exclude />
        private bool _warnedShowBackWithoutHandler;

        /// <exclude />
        private bool _warnedLeadingSuppressesBack;

        /// <exclude />
        private bool _warnedLiftOnScrollStatic;

        /// <exclude />
        private bool _warnedHideOnScrollStatic;

        /// <exclude />
        private bool _warnedScrollTarget;

        /// <exclude />
        private bool _warnedMultipleContextual;

        /// <exclude />
        private int RegistrationSequenceValue { get; set; }

        /// <exclude />
        private bool _registered;

        /// <exclude />
        private string _resolvedId = string.Empty;

        /// <exclude />
        private bool _idAssigned;

        /// <exclude />
        private static int _generatedId;

        /// <exclude />
        private bool _warnedDrawerInsetStart;

        /// <exclude />
        private bool _warnedDrawerInsetEnd;

        /// <exclude />
        private bool _warnedMode;

        /// <exclude />
        private bool _warnedPosition;

        /// <exclude />
        private bool _warnedPlacement;

        /// <exclude />
        private bool _warnedColor;
        /// <exclude />
        private bool _warnedElevation;

        /// <exclude />
        private bool _warnedTitleLevel;

        /// <exclude />
        private string _backLabel = "Back";

        /// <exclude />
        private string _overflowLabel = "More actions";

        /// <exclude />
        private string _overflowMenuLabel = "AppBar actions";

        /// <exclude />
        private string _overflowItemFallbackLabel = "AppBar action";

        /// <exclude />
        private string _class = RootClass;

        /// <exclude />
        private string? _style;

        /// <exclude />
        private string? _labelledBy;

        /// <exclude />
        private bool _isRtl;

        /// <exclude />
        private bool _showBackButton;

        /// <exclude />
        private bool _showTitle;

        /// <exclude />
        private bool _showContextual;

        /// <exclude />
        private int? _resolvedElevation;

        /// <exclude />
        private Dictionary<string, object> _attributes = [];

        /// <exclude />
        private IJSObjectReference? _module;

        /// <exclude />
        private ElementReference _element;

        /// <exclude />
        private DotNetObjectReference<SfAppBar>? _dotNetRef;

        /// <exclude />
        private ElementReference _ownContent;

        /// <exclude />
        private ElementReference _contextualContent;

        /// <exclude />
        private bool _contextualFocusStateApplied;

        /// <exclude />
        private bool _disposedInvoked;

        /// <exclude />
        private bool _scrollLifted;

        /// <exclude />
        private bool _scrollHidden;

        /// <exclude />
        private ElementReference _overflowToggle;

        /// <exclude />
        private SfPopup? _overflowPopup;

        /// <exclude />
        private bool _overflowOpen;

        /// <summary>Set after the first interactive render, so static SSR and prerendered markup keep the script-only menu.</summary>
        private bool _overflowHosted;

        /// <summary>Set once a render that includes the SfPopup-hosted menu has completed.</summary>
        private bool _overflowHostRendered;

        /// <exclude />
        private ElementReference? _overflowElement;

        /// <exclude />
        private DotNetObjectReference<AppBarOverflowInterop>? _overflowInteropRef;

        /// <exclude />
        private EventCallback<bool> _overflowPopupVisibleChanged;

        /// <exclude />
        private EventCallback<PopupOpenedEventArgs> _overflowPopupOpened;

        #endregion

        /// <exclude />
        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        /// <exclude />
        [Inject]
        private IStringLocalizer Localizer { get; set; } = default!;

        /// <exclude />
        [Inject]
        private AppBarContextualRegistry ContextualRegistry { get; set; } = default!;

        /// <exclude />
        [Inject]
        private ILogger<SfAppBar>? Logger { get; set; }

        /// <exclude />
        [Inject]
        private IServiceProvider Services { get; set; } = default!;

        /// <exclude />
        private bool IsDevelopmentEnvironment()
        {
            _isDevelopment ??= IsDevelopmentEnvironment(Services);
            return _isDevelopment.Value;
        }

        /// <exclude />
        internal static bool IsDevelopmentEnvironment(IServiceProvider services)
        {
            // The library does not reference the hosting packages, so the environment services are looked up by name.
            // Constant type names keep the lookup visible to the trimmer.
            return DevelopmentEnvironmentOverride is not null
                ? DevelopmentEnvironmentOverride(services)
                : IsDevelopmentEnvironment(services, Type.GetType(HostEnvironmentTypeName, throwOnError: false), "EnvironmentName")
                   || IsDevelopmentEnvironment(services, Type.GetType(WebAssemblyHostEnvironmentTypeName, throwOnError: false), "Environment");
        }

        /// <exclude />
        internal static Func<IServiceProvider, bool>? DevelopmentEnvironmentOverride { get; set; }

        private static bool IsDevelopmentEnvironment(
            IServiceProvider services,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type? environmentType,
            string environmentPropertyName)
        {
            if (environmentType is null)
            {
                return false;
            }

            object? environment = services.GetService(environmentType);
            if (environment is null)
            {
                return false;
            }

            object? environmentName = environmentType.GetProperty(environmentPropertyName)?.GetValue(environment);
            return string.Equals(environmentName as string, "Development", StringComparison.OrdinalIgnoreCase);
        }

        /// <exclude />
        private static bool NeedsScript => true;

        /// <exclude />
        private async Task SyncScriptAsync()
        {
            if (!NeedsScript || IsDisposed)
            {
                if (_scrollAttached)
                {
                    await DetachScriptAsync().ConfigureAwait(false);
                }

                return;
            }

            _module ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", ScriptPath).ConfigureAwait(false);

            // A Position change renders a new host element: release the old one, then attach the per-element behaviors again.
            if (_interactionsElement is not ElementReference attached || attached.Id != _element.Id)
            {
                if (_interactionsElement is ElementReference previous)
                {
                    await ReleaseElementAsync(previous).ConfigureAwait(false);
                }

                await _module.InvokeVoidAsync("attachInteractions", _element).ConfigureAwait(false);
                _interactionsElement = _element;
            }

            // The overflow script starts once the SfPopup-hosted menu is in the DOM, and again for a new host element.
            if (_overflowHostRendered && (_overflowElement is not ElementReference initialized || initialized.Id != _element.Id))
            {
                Dictionary<string, string> overflowOptions = new()
                {
                    ["fallbackLabel"] = _overflowItemFallbackLabel
                };
                // In an interactive render the menu lives in SfPopup, so the script hands open and close to .NET.
                _overflowInteropRef ??= DotNetObjectReference.Create(new AppBarOverflowInterop(this));
                await _module.InvokeVoidAsync("initializeOverflow", _element, overflowOptions, _overflowInteropRef).ConfigureAwait(false);
                _overflowElement = _element;
            }

            bool hasScrollEffects = (LiftOnScroll || HideOnScroll)
                && Placement is AppBarPlacement.Sticky or AppBarPlacement.Fixed;
            if (!hasScrollEffects)
            {
                if (_scrollAttached)
                {
                    await DetachScriptAsync().ConfigureAwait(false);
                }
                return;
            }

            _dotNetRef ??= DotNetObjectReference.Create(this);
            ElementReference target = ScrollTarget ?? default;
            await _module.InvokeVoidAsync(_scrollAttached ? "update" : "attach", _element, target, LiftOnScroll, HideOnScroll, _dotNetRef).ConfigureAwait(false);
            _scrollAttached = true;
        }

        /// <summary>Gets where the overflow menu opens: below the toggle, or above it for a bottom bar. Start follows RTL.</summary>
        private PopupPlacement OverflowPlacement => Position == AppBarPosition.Bottom ? PopupPlacement.TopStart : PopupPlacement.BottomStart;

        /// <summary>Opens or closes the overflow popup at the script's request (toggle, item, Escape, Tab, focus leaving).</summary>
        internal async Task SetOverflowOpenAsync(bool open)
        {
            if (IsDisposed || _overflowOpen == open)
            {
                return;
            }

            _overflowOpen = open;
            await InvokeAsync(StateHasChanged).ConfigureAwait(false);
        }

        /// <summary>Places the open popup again after the script measured the overflow again.</summary>
        internal async Task UpdateOverflowPositionAsync()
        {
            await InvokeAsync(async () =>
            {
                if (!IsDisposed && _overflowOpen && _overflowPopup is not null)
                {
                    await _overflowPopup.UpdatePositionAsync().ConfigureAwait(false);
                }
            }).ConfigureAwait(false);
        }

        /// <summary>Handles a close requested by SfPopup: an outside press. Escape is handled by the menu keys in the script.</summary>
        private async Task HandleOverflowPopupVisibleChangedAsync(bool visible)
        {
            if (visible || !_overflowOpen)
            {
                return;
            }

            _overflowOpen = false;
            await TryInvokeVoidAsync("closeOverflowFromHost", _element).ConfigureAwait(false);
        }

        /// <summary>The popup surface is hidden and inert until it is positioned, so menu focus waits for Opened.</summary>
        private async Task HandleOverflowPopupOpenedAsync(PopupOpenedEventArgs _)
        {
            await TryInvokeVoidAsync("focusOverflowMenu", _element).ConfigureAwait(false);
        }

        /// <exclude />
        private async Task SyncContextualFocusAsync()
        {
            if (IsDisposed || _module is null)
            {
                return;
            }

            bool active = _showContextual;
            if (active == _contextualFocusStateApplied)
            {
                return;
            }

            if (active)
            {
                await _module.InvokeVoidAsync("show", _element).ConfigureAwait(false);
                _scrollHidden = false;
                string result = await _module.InvokeAsync<string>(
                    "handOff",
                    _ownContent,
                    _contextualContent).ConfigureAwait(false);
                if (result == "no-focusable"
                    && ContextualRegistry.TryGetActive(this, out SfAppBarContextual? companion)
                    && companion is not null)
                {
                    companion.WarnNoFocusableElement(_resolvedId);
                }
            }
            else
            {
                await _module.InvokeVoidAsync("restoreFocus", _ownContent).ConfigureAwait(false);
            }

            _contextualFocusStateApplied = active;
        }

        /// <exclude />
        private async Task DetachScriptAsync()
        {
            if (!_scrollAttached || _module is null)
            {
                _scrollAttached = false;
                return;
            }

            await TryInvokeVoidAsync("detach", _element).ConfigureAwait(false);
            _scrollAttached = false;
        }

        /// <exclude />
        private async Task ReleaseElementAsync(ElementReference element)
        {
            if (_scrollAttached)
            {
                await TryInvokeVoidAsync("detach", element).ConfigureAwait(false);
                _scrollAttached = false;
            }

            await TryInvokeVoidAsync("detachOverflow", element).ConfigureAwait(false);
            await TryInvokeVoidAsync("detachInteractions", element).ConfigureAwait(false);
        }

        /// <exclude />
        private async Task TryInvokeVoidAsync(string identifier, params object?[] args)
        {
            if (_module is null)
            {
                return;
            }

            // Teardown must not throw when the circuit is gone or the script side is already released.
            try
            {
                await _module.InvokeVoidAsync(identifier, args).ConfigureAwait(false);
            }
            catch (JSDisconnectedException)
            {
            }
            catch (JSException)
            {
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        /// <exclude />
        private async Task HandleBackAsync(MouseEventArgs args)
        {
            if (OnBack.HasDelegate)
            {
                await OnBack.InvokeAsync(args).ConfigureAwait(false);
            }
        }

        /// <exclude />
        /// <returns><see langword="true"/> when the contextual state of this host changed.</returns>
        internal bool RefreshContextual()
        {
            bool active = Contextual && ContextualRegistry.TryGetActive(this, out SfAppBarContextual? _);
            if (active == _showContextual)
            {
                return false;
            }

            _showContextual = active;
            if (active)
            {
                _scrollHidden = false;
            }
            _class = BuildClass();
            return true;
        }

        internal void RequestRender()
        {
            if (!IsDisposed)
            {
                _ = InvokeAsync(async () =>
                {
                    // Companion parameters may change while this host is rendering.
                    await Task.Yield();
                    if (!IsDisposed)
                    {
                        StateHasChanged();
                    }
                });
            }
        }

        /// <exclude />
        internal int RegistrationSequence => RegistrationSequenceValue;

        /// <exclude />
        internal bool IsContextualHost => Contextual;

        /// <exclude />
        internal void WarnMultipleContextualHosts()
        {
            if (_warnedMultipleContextual)
            {
                return;
            }

            _warnedMultipleContextual = true;
            if (IsDevelopmentEnvironment() && Logger is not null)
            {
                _logMultipleContextualHosts(Logger, _resolvedId, null);
            }
        }

        /// <exclude />
        private string ResolveBackLabel()
        {
            return !string.IsNullOrWhiteSpace(BackLabel) ? BackLabel : ResolveText("AppBar_Back", "Back");
        }

        /// <exclude />
        private string ResolveText(string key, string fallback)
        {
            LocalizedString localized = Localizer[key];
            return localized.ResourceNotFound || string.IsNullOrWhiteSpace(localized.Value) || localized.Value == key
                ? fallback
                : localized.Value;
        }

        /// <exclude />
        private int? ResolveElevation()
        {
            if (Elevation is null)
            {
                return Color is AppBarColor.Inherit or AppBarColor.Transparent ? 0 : null;
            }

            if (Elevation.Value < 0)
            {
                if (!_warnedElevation)
                {
                    _warnedElevation = true;
                    if (IsDevelopmentEnvironment() && Logger is not null)
                    {
                        _logNegativeElevation(Logger, _resolvedId, null);
                    }
                }
                return 0;
            }

            return Math.Min(Elevation.Value, 5);
        }

        /// <exclude />
        private string ResolveId()
        {
            if (!string.IsNullOrWhiteSpace(Id))
            {
                _idAssigned = true;
                return Id.Trim();
            }

            if (HtmlAttributes is not null
                && HtmlAttributes.TryGetValue("id", out object? attributeId)
                && attributeId is not null)
            {
                string attributeText = Convert.ToString(attributeId, CultureInfo.InvariantCulture) ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(attributeText))
                {
                    _idAssigned = true;
                    return attributeText.Trim();
                }
            }

            if (_idAssigned && _resolvedId.StartsWith("appbar-", StringComparison.Ordinal))
            {
                return _resolvedId;
            }

            _idAssigned = true;
            int next = Interlocked.Increment(ref _generatedId);
            return string.Create(CultureInfo.InvariantCulture, $"appbar-{next}");
        }

        /// <exclude />
        internal static string BuildContextualClass(SfAppBarContextual contextual)
        {
            StringBuilder builder = new("e-appbar-contextual-content");
            AppendClassToken(builder, contextual.CssClass);
            if (contextual.HtmlAttributes is not null
                && contextual.HtmlAttributes.TryGetValue("class", out object? attributeClass)
                && attributeClass is not null)
            {
                AppendClassToken(builder, Convert.ToString(attributeClass, CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        /// <exclude />
        private static void AppendClassToken(StringBuilder builder, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            foreach (string part in value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                _ = builder.Append(' ').Append(part);
            }
        }

        /// <exclude />
        private static string? StripOwnedStyleDeclarations(string? style)
        {
            if (string.IsNullOrWhiteSpace(style))
            {
                return null;
            }

            string[] parts = style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            StringBuilder kept = new();
            foreach (string part in parts)
            {
                int colon = part.IndexOf(':', StringComparison.Ordinal);
                if (colon <= 0)
                {
                    continue;
                }

                string name = part[..colon].Trim();
                if (name.Equals("--e-appbar-inset-start", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("--e-appbar-inset-end", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("--e-appbar-drawer-inset-start", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("--e-appbar-drawer-inset-end", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("border-radius", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (kept.Length > 0)
                {
                    _ = kept.Append("; ");
                }

                _ = kept.Append(name).Append(": ").Append(part[(colon + 1)..].Trim());
            }

            return kept.Length == 0 ? null : kept.ToString();
        }

        /// <exclude />
        private string? ResolveLabelledBy()
        {
            return !_showTitle || HasAuthorAttribute("aria-label") || HasAuthorAttribute("aria-labelledby")
                ? null
                : _resolvedId + "-title";
        }

        /// <exclude />
        private bool HasAuthorAttribute(string name)
        {
            return HtmlAttributes?.ContainsKey(name) == true || HtmlAttributes?.Keys.Any(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) == true;
        }

        /// <exclude />
        private string BuildClass()
        {
            StringBuilder builder = new(RootClass);
            AppBarMode mode = Enum.IsDefined(Mode) ? Mode : AppBarMode.Regular;
            AppBarPosition position = Enum.IsDefined(Position) ? Position : AppBarPosition.Top;
            AppBarPlacement placement = Enum.IsDefined(Placement) ? Placement : AppBarPlacement.Static;
            AppBarColor color = Enum.IsDefined(Color) ? Color : AppBarColor.Default;
            if (mode == AppBarMode.Prominent)
            {
                _ = builder.Append(" e-appbar-prominent");
            }
            else if (mode == AppBarMode.Dense)
            {
                _ = builder.Append(" e-appbar-dense");
            }

            if (position == AppBarPosition.Bottom)
            {
                _ = builder.Append(" e-appbar-bottom");
            }

            if (placement == AppBarPlacement.Sticky)
            {
                _ = builder.Append(" e-appbar-sticky");
            }
            else if (placement == AppBarPlacement.Fixed)
            {
                _ = builder.Append(" e-appbar-fixed");
            }

            if (color is not AppBarColor.Default)
            {
                _ = builder.Append(' ').Append(ColorClass(color));
            }

            if (!Gutters)
            {
                _ = builder.Append(" e-appbar-no-gutters");
            }

            if (WrapContent)
            {
                _ = builder.Append(" e-appbar-wrap");
            }

            if (!SafeArea)
            {
                _ = builder.Append(" e-appbar-no-safe-area");
            }

            if (_showContextual)
            {
                _ = builder.Append(" e-appbar-contextual");
            }

            if (_isRtl)
            {
                _ = builder.Append(" e-rtl");
            }

            if (_scrollLifted)
            {
                _ = builder.Append(" e-appbar-lifted");
            }

            if (_scrollHidden)
            {
                _ = builder.Append(" e-appbar-hidden");
            }

            return AppBarAttributes.MergeClass(builder.ToString(), CssClass, HtmlAttributes);
        }

        /// <exclude />
        private static string ColorClass(AppBarColor color)
        {
            return color switch
            {
                AppBarColor.Primary => "e-primary",
                AppBarColor.Secondary => "e-secondary",
                AppBarColor.Success => "e-success",
                AppBarColor.Danger => "e-danger",
                AppBarColor.Warning => "e-warning",
                AppBarColor.Info => "e-info",
                AppBarColor.Inherit => "e-inherit",
                AppBarColor.Transparent => "e-transparent",
                AppBarColor.Default => string.Empty,
                _ => string.Empty,
            };
        }

        /// <exclude />
        private string? BuildStyle()
        {
            string? authorStyle = null;
            if (HtmlAttributes is not null
                && HtmlAttributes.TryGetValue("style", out object? styleValue)
                && styleValue is not null)
            {
                authorStyle = StripOwnedStyleDeclarations(Convert.ToString(styleValue, CultureInfo.InvariantCulture));
            }

            bool hasInsets = !string.IsNullOrWhiteSpace(DrawerInsetStart)
                || !string.IsNullOrWhiteSpace(DrawerInsetEnd);
            StringBuilder style = new();
            string? radius = string.IsNullOrWhiteSpace(BorderRadius) ? null : BorderRadius.Trim();
            if (radius is not null
                && !radius.Equals("4px", StringComparison.OrdinalIgnoreCase)
                && radius.IndexOfAny([';', '{', '}', '<', '>']) < 0)
            {
                AppendDeclaration(style, "border-radius", radius);
            }
            if (hasInsets)
            {
                AppendOwnedInset(style, "--e-appbar-inset-start", "DrawerInsetStart",
                    string.IsNullOrWhiteSpace(DrawerInsetStart) ? "0px" : DrawerInsetStart,
                    ref _warnedDrawerInsetStart);
                AppendOwnedInset(style, "--e-appbar-inset-end", "DrawerInsetEnd",
                    string.IsNullOrWhiteSpace(DrawerInsetEnd) ? "0px" : DrawerInsetEnd,
                    ref _warnedDrawerInsetEnd);
            }

            if (!string.IsNullOrWhiteSpace(authorStyle))
            {
                if (style.Length > 0)
                {
                    _ = style.Append("; ");
                }
                _ = style.Append(authorStyle);
            }
            return style.Length == 0 ? null : style.ToString();
        }

        /// <exclude />
        private void AppendOwnedInset(StringBuilder style, string token, string parameter, string? value, ref bool warned)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (value.IndexOfAny([';', '{', '}', '<', '>']) >= 0)
            {
                if (!warned)
                {
                    warned = true;
                    if (IsDevelopmentEnvironment() && Logger is not null)
                    {
                        _logInvalidInset(Logger, parameter, _resolvedId, null);
                    }
                }

                value = "0px";
            }

            AppendDeclaration(style, token, value.Trim());
        }

        /// <exclude />
        private static void AppendDeclaration(StringBuilder style, string token, string value)
        {
            if (style.Length > 0 && style[^1] != ';')
            {
                _ = style.Append("; ");
            }
            _ = style.Append(token).Append(": ").Append(value);
        }

        /// <exclude />
        private Dictionary<string, object> BuildAttributes()
        {
            Dictionary<string, object> attributes = AppBarAttributes.Filter(HtmlAttributes);
            attributes["id"] = _resolvedId;
            attributes["data-testid"] = "appbar-root";
            if (_resolvedElevation is int elevation)
            {
                attributes["data-elevation"] = elevation.ToString(CultureInfo.InvariantCulture);
            }

            if (_isRtl)
            {
                attributes["dir"] = "rtl";
            }

            if (_labelledBy is not null)
            {
                attributes["aria-labelledby"] = _labelledBy;
            }

            return attributes;
        }

        /// <exclude />
        private void WarnParameterConflicts()
        {
            if (!IsDevelopmentEnvironment())
            {
                return;
            }

            if (!Enum.IsDefined(Mode) && !_warnedMode)
            {
                _warnedMode = true;
                LogInvalidParameter("Mode");
            }
            if (!Enum.IsDefined(Position) && !_warnedPosition)
            {
                _warnedPosition = true;
                LogInvalidParameter("Position");
            }
            if (!Enum.IsDefined(Placement) && !_warnedPlacement)
            {
                _warnedPlacement = true;
                LogInvalidParameter("Placement");
            }
            if (!Enum.IsDefined(Color) && !_warnedColor)
            {
                _warnedColor = true;
                LogInvalidParameter("Color");
            }
            if (_showTitle && TitleLevel is int titleLevel && (titleLevel < 1 || titleLevel > 6) && !_warnedTitleLevel)
            {
                _warnedTitleLevel = true;
                if (Logger is not null)
                {
                    _logInvalidTitleLevel(Logger, _resolvedId, null);
                }
            }

            if (ShowBack && !OnBack.HasDelegate && !_warnedShowBackWithoutHandler)
            {
                _warnedShowBackWithoutHandler = true;
                if (Logger is not null)
                {
                    _logShowBackWithoutHandler(Logger, _resolvedId, null);
                }
            }

            if (ShowBack && LeadingContent is not null && !_warnedLeadingSuppressesBack)
            {
                _warnedLeadingSuppressesBack = true;
                if (Logger is not null)
                {
                    _logLeadingContentSuppressesBack(Logger, _resolvedId, null);
                }
            }

            if (Placement == AppBarPlacement.Static && LiftOnScroll && !_warnedLiftOnScrollStatic)
            {
                _warnedLiftOnScrollStatic = true;
                LogStaticScrollEffect("LiftOnScroll");
            }

            if (Placement == AppBarPlacement.Static && HideOnScroll && !_warnedHideOnScrollStatic)
            {
                _warnedHideOnScrollStatic = true;
                LogStaticScrollEffect("HideOnScroll");
            }
        }

        private void LogInvalidParameter(string parameter)
        {
            if (Logger is not null)
            {
                _logInvalidParameter(Logger, parameter, _resolvedId, null);
            }
        }

        private void LogStaticScrollEffect(string parameter)
        {
            if (Logger is not null)
            {
                _logStaticScrollEffect(Logger, parameter, _resolvedId, null);
            }
        }

        /// <exclude />
        internal void WarnScrollTarget()
        {
            if (_warnedScrollTarget)
            {
                return;
            }

            _warnedScrollTarget = true;
            if (IsDevelopmentEnvironment() && Logger is not null)
            {
                _logMissingScrollTarget(Logger, _resolvedId, null);
            }
        }

        /// <exclude />
        [JSInvokable]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void OnScrollTargetMissing()
        {
            WarnScrollTarget();
        }

        /// <exclude />
        [JSInvokable]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public void OnScrollStateChanged(bool lifted, bool hidden)
        {
            bool changed = _scrollLifted != lifted || _scrollHidden != hidden;
            _scrollLifted = lifted;
            _scrollHidden = hidden;
            if (changed)
            {
                _class = BuildClass();
                RequestRender();
            }
        }

    }
}
