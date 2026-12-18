using System;
using System.IO;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    public class AppBarResponsiveSourceTests
    {
        [Fact(DisplayName = "A-APPBAR-RESP-001 AppBar owns built-in overflow without a public API or sample helper")]
        public void AppBarSource_OwnsOverflowWithoutASampleHelperOrPublicApi()
        {
            string appBarSamples = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar");
            string appBarSource = RepoFile("src", "Components", "Navigations", "AppBar");
            string component = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor"));
            string module = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));
            string samplePage = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor"));

            Assert.Contains("data-appbar-overflow-toggle", component, StringComparison.Ordinal);
            Assert.Contains("data-appbar-overflow-layer", component, StringComparison.Ordinal);
            Assert.Contains("type=\"module\"", component, StringComparison.Ordinal);
            Assert.Contains("initializeOverflow", module, StringComparison.Ordinal);
            Assert.Contains("detachOverflow", module, StringComparison.Ordinal);
            Assert.DoesNotContain("appbar-overflow.js", samplePage, StringComparison.Ordinal);
            foreach (string sourceFile in Directory.GetFiles(appBarSource, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(sourceFile);
                Assert.DoesNotContain("AppBarActionOverflow", source, StringComparison.Ordinal);
                Assert.DoesNotContain("AppBarActions", source, StringComparison.Ordinal);
            }

            Assert.False(File.Exists(Path.Combine(appBarSamples, "AppBarActionOverflow.razor")));
            Assert.False(File.Exists(Path.Combine(appBarSamples, "AppBarActionOverflow.razor.css")));
            Assert.False(File.Exists(Path.Combine(appBarSamples, "AppBarOverflowAction.cs")));
            Assert.False(File.Exists(RepoFile("samples", "Blazor.Toolkit.Samples.Client", "wwwroot", "scripts", "appbar-overflow.js")));

            foreach (string demo in Directory.GetFiles(appBarSamples, "*.razor"))
            {
                string source = File.ReadAllText(demo);
                Assert.DoesNotContain("<SfToolbar", source, StringComparison.Ordinal);
                Assert.DoesNotContain("<ToolbarItem", source, StringComparison.Ordinal);
            }
        }

        [Fact(DisplayName = "A-APPBAR-RESP-002 AppBar search is icon-first, stateful, and keyboard dismissible")]
        public void AppBarSearchBox_StartsCollapsedAndKeepsItsValue()
        {
            string component = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "AppBarSearchBox.razor"));

            Assert.Contains("aria-expanded=\"@(_isExpanded ? \"true\" : \"false\")\"", component, StringComparison.Ordinal);
            Assert.Contains("aria-controls=\"@_inputId\"", component, StringComparison.Ordinal);
            Assert.Contains("@onkeydown=\"HandleKeyDownAsync\"", component, StringComparison.Ordinal);
            Assert.Contains("Value=\"@_value\"", component, StringComparison.Ordinal);
            Assert.Contains("ValueChanged=\"HandleValueChangedAsync\"", component, StringComparison.Ordinal);
            Assert.Contains("OnInput=\"HandleSearchInputAsync\"", component, StringComparison.Ordinal);
            Assert.Contains("private async Task HandleValueChangedAsync(string value)", component, StringComparison.Ordinal);
            Assert.Contains("_value = args.Value ?? string.Empty;", component, StringComparison.Ordinal);
            Assert.Contains("e-search", component, StringComparison.Ordinal);
            Assert.Contains("private bool _isExpanded;", component, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-003 Safe-area padding maps to logical edges in both directions")]
        public void AppBarCss_MapsSafeAreaInsetsForRtl()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));

            Assert.Contains(".e-appbar:dir(ltr)", css, StringComparison.Ordinal);
            Assert.Contains(".e-appbar:dir(rtl)", css, StringComparison.Ordinal);
            Assert.Contains("safe-area-inset-left", css, StringComparison.Ordinal);
            Assert.Contains("safe-area-inset-right", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-004 AppBar module filters command buttons and falls back to wrapping")]
        public void AppBarModule_OverflowsOnlyCommandButtonsAndWrapsAsFinalFallback()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            string overflowScript = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));

            Assert.Contains("button.e-btn", overflowScript, StringComparison.Ordinal);
            Assert.Contains(".e-appbar-leading", overflowScript, StringComparison.Ordinal);
            Assert.Contains(".e-appbar-title-area", overflowScript, StringComparison.Ordinal);
            Assert.Contains("nav", overflowScript, StringComparison.Ordinal);
            Assert.Contains(".appbar-search-box", overflowScript, StringComparison.Ordinal);
            Assert.Contains(".e-appbar-spacer", overflowScript, StringComparison.Ordinal);
            Assert.Contains(".e-appbar-separator", overflowScript, StringComparison.Ordinal);
            Assert.Contains("originalButton.click()", overflowScript, StringComparison.Ordinal);
            Assert.Contains("menuItem.hidden = false", overflowScript, StringComparison.Ordinal);
            Assert.Contains("menuItem.removeAttribute(\"hidden\")", overflowScript, StringComparison.Ordinal);
            Assert.Contains("menuItem.setAttribute(\"role\", \"menuitem\")", overflowScript, StringComparison.Ordinal);
            Assert.Contains("ArrowDown", overflowScript, StringComparison.Ordinal);
            Assert.Contains("Escape", overflowScript, StringComparison.Ordinal);
            Assert.Contains("e-appbar-overflow-wrap", overflowScript, StringComparison.Ordinal);
            Assert.Contains("ResizeObserver", overflowScript, StringComparison.Ordinal);
            Assert.Contains("flex-wrap: nowrap", css, StringComparison.Ordinal);
            Assert.Contains("flex-wrap: wrap", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-008 Overflow menu uses viewport-fixed positioning and separator cleanup")]
        public void AppBarModule_PositionMenuInViewportAndCleanOrphanSeparators()
        {
            string overflowScript = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));

            Assert.Contains("state.menu.style.position = \"fixed\"", overflowScript, StringComparison.Ordinal);
            Assert.Contains("window.innerWidth", overflowScript, StringComparison.Ordinal);
            Assert.Contains("window.innerHeight", overflowScript, StringComparison.Ordinal);
            Assert.Contains("document.body.appendChild(state.menu)", overflowScript, StringComparison.Ordinal);
            Assert.Contains("state.menu.style.left", overflowScript, StringComparison.Ordinal);
            Assert.DoesNotContain("state.menu.style.insetInlineStart = \"auto\"", overflowScript, StringComparison.Ordinal);
            Assert.Contains("e-appbar-separator", overflowScript, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-009 AppBar overflow payload uses serializable dictionary options")]
        public void AppBarPayload_UsesDictionaryInsteadOfAnonymousObject()
        {
            string code = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.cs"));

            Assert.Contains("Dictionary<string, string>", code, StringComparison.Ordinal);
            Assert.DoesNotContain("new { fallbackLabel =", code, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-010 Scroll targets wait for DOM readiness and rebind changed targets")]
        public void AppBarScroll_ReadiesTargetAndRebindsChangedTargets()
        {
            string script = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));

            Assert.Contains("eAppbarScrollTargetPending", script, StringComparison.Ordinal);
            Assert.Contains("state.target.removeEventListener(\"scroll\", state.onScroll)", script, StringComparison.Ordinal);
            Assert.Contains("scrollTarget.addEventListener(\"scroll\", state.onScroll", script, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-011 AppBar demo spacing and select indicators are aligned")]
        public void AppBarDemo_HasConsistentVerticalSpacingAndInsetIndicators()
        {
            string css = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.Contains("padding: 12px 0 8px", css, StringComparison.Ordinal);
            Assert.Contains("appearance: none", css, StringComparison.Ordinal);
            Assert.Contains("background-position:", css, StringComparison.Ordinal);
            Assert.Contains(":dir(rtl)", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "AppBar overflow reserves inline space for its toggle")]
        public void OverflowActive_ReservesSpaceForToggle()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));

            Assert.Contains(".e-appbar-overflow-active .e-appbar-content", css, StringComparison.Ordinal);
            Assert.Contains("padding-inline-end: 48px", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-005 Dense demo retains all report actions and separators")]
        public void DenseDemo_PreservesReportActionsAndSeparators()
        {
            string dense = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "DenseShowcaseDemo.razor"));

            Assert.Contains("Filter reports", dense, StringComparison.Ordinal);
            Assert.Contains("Refresh reports", dense, StringComparison.Ordinal);
            Assert.Contains("Download reports", dense, StringComparison.Ordinal);
            Assert.Contains("Print reports", dense, StringComparison.Ordinal);
            Assert.Contains("Share reports", dense, StringComparison.Ordinal);
            int filterIndex = dense.IndexOf("Filter reports", StringComparison.Ordinal);
            int refreshIndex = dense.IndexOf("Refresh reports", StringComparison.Ordinal);
            int downloadIndex = dense.IndexOf("Download reports", StringComparison.Ordinal);
            int printIndex = dense.IndexOf("Print reports", StringComparison.Ordinal);
            int shareIndex = dense.IndexOf("Share reports", StringComparison.Ordinal);
            Assert.Equal(3, dense.Split(new[] { "<AppBarSeparator />" }, StringSplitOptions.None).Length - 1);
            Assert.True(filterIndex < refreshIndex && refreshIndex < downloadIndex
                && downloadIndex < printIndex && printIndex < shareIndex);
            Assert.Contains("@if (_showSeparator)", dense, StringComparison.Ordinal);
            Assert.DoesNotContain("Search reports", dense, StringComparison.Ordinal);
            Assert.DoesNotContain("Export reports", dense, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-007 AppBar component emits source-module first-paint initialization")]
        public void AppBarComponent_EmitsItsOwnEarlySourceModule()
        {
            string appBar = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor"));
            string lifecycle = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor.LifeCycle.cs"));
            string code = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor.cs"));

            Assert.Contains("src=\"@ScriptPath\"", appBar, StringComparison.Ordinal);
            Assert.Contains("initializeOverflow", code, StringComparison.Ordinal);
            Assert.Contains("detachOverflow", code, StringComparison.Ordinal);
            Assert.Contains("ReleaseElementAsync", lifecycle, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-006 Other demos preserve labels and configurable activities stay static")]
        public void OtherDemos_PreserveActionsAndConfigurableActivitiesStayStatic()
        {
            string appBarSamples = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar");
            string configurable = File.ReadAllText(Path.Combine(appBarSamples, "ConfigurableShowcaseDemo.razor"));
            string position = File.ReadAllText(Path.Combine(appBarSamples, "PositionVariationsDemo.razor"));
            string navigation = File.ReadAllText(Path.Combine(appBarSamples, "NavigationStylesDemo.razor"));
            string prominent = File.ReadAllText(Path.Combine(appBarSamples, "ProminentShowcaseDemo.razor"));

            Assert.Contains("aria-label=\"Notifications\"", configurable, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Profile\"", configurable, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Menu\"", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-menu\" aria-label=\"Menu\" data-testid=\"configurable-menu\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-notes\" aria-label=\"Notifications\" data-testid=\"configurable-notifications\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit showcase-profile\" IconCss=\"sb-icons e-user\" aria-label=\"Profile\" data-testid=\"configurable-profile\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("<AppBarSearchBox", configurable, StringComparison.Ordinal);
            Assert.Contains("e-notes", configurable, StringComparison.Ordinal);
            Assert.Contains("e-user", configurable, StringComparison.Ordinal);
            Assert.Contains("e-menu", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-menu\" aria-label=\"Menu\" data-testid=\"prominent-menu\" />", prominent, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-notes\" aria-label=\"Notifications\" data-testid=\"prominent-notifications\" />", prominent, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit showcase-profile\" IconCss=\"sb-icons e-user\" aria-label=\"Profile\" data-testid=\"prominent-profile\" />", prominent, StringComparison.Ordinal);
            Assert.Contains("Refresh position demo", position, StringComparison.Ordinal);
            Assert.Contains("View position demo activity", position, StringComparison.Ordinal);
            Assert.Contains("Home", navigation, StringComparison.Ordinal);
            Assert.Contains("Dashboard", navigation, StringComparison.Ordinal);
            Assert.Contains("Settings", navigation, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"showcase-prominent-report e-inherit\">View reports</SfButton>", prominent, StringComparison.Ordinal);
            Assert.DoesNotContain("AppBarActionOverflow", prominent, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-008 Basic showcase has one profile action and no search")]
        public void BasicDemo_ContainsOnlyTheProfileActionAndNoSearch()
        {
            string basic = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "BasicShowcaseDemo.razor"));

            Assert.Contains("aria-label=\"Open profile\"", basic, StringComparison.Ordinal);
            Assert.Contains("e-user", basic, StringComparison.Ordinal);
            Assert.DoesNotContain(">AM</SfButton>", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("AppBarSearchBox", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("Notifications", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("e-notes", basic, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-009 Search precedes actions with a 400ms inline expansion and one outside white focus ring")]
        public void AppBarSearch_PrecedesActionsAndUsesTheRequestedInteractionStyles()
        {
            string appBarSamples = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar");
            string configurable = File.ReadAllText(RepoFile(
                "samples", "Blazor.Toolkit.Samples.Client", "Pages", "Demos", "Navigations", "AppBar", "ConfigurableShowcaseDemo.razor"));
            string searchCss = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            string appbarScript = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));
            string searchComponent = File.ReadAllText(Path.Combine(appBarSamples, "AppBarSearchBox.razor"));
            string scroll = File.ReadAllText(Path.Combine(appBarSamples, "ScrollBehaviorShowcaseDemo.razor"));
            string theme = File.ReadAllText(Path.Combine(appBarSamples, "ThemeShowcaseDemo.razor"));
            string prominent = File.ReadAllText(Path.Combine(appBarSamples, "ProminentShowcaseDemo.razor"));
            int toggleRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-toggle {", StringComparison.Ordinal);
            int toggleRuleEnd = searchCss.IndexOf('}', toggleRuleStart);
            string toggleRule = searchCss.Substring(toggleRuleStart, toggleRuleEnd - toggleRuleStart);
            int searchBoxRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-box {", StringComparison.Ordinal);
            int searchBoxRuleEnd = searchCss.IndexOf('}', searchBoxRuleStart);
            string searchBoxRule = searchCss.Substring(searchBoxRuleStart, searchBoxRuleEnd - searchBoxRuleStart);
            int focusWithinRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-box:focus-within {", StringComparison.Ordinal);
            Assert.True(focusWithinRuleStart >= 0, "The search shell must own the single focus outline.");
            string focusWithinRule = focusWithinRuleStart >= 0
                ? searchCss.Substring(focusWithinRuleStart, searchCss.IndexOf('}', focusWithinRuleStart) - focusWithinRuleStart)
                : string.Empty;
            int toggleFocusRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-toggle:focus-visible {", StringComparison.Ordinal);
            int toggleFocusRuleEnd = searchCss.IndexOf('}', toggleFocusRuleStart);
            string toggleFocusRule = searchCss.Substring(toggleFocusRuleStart, toggleFocusRuleEnd - toggleFocusRuleStart);
            int inputFocusRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-box .e-input-base-wrapper input.e-input:focus-visible {", StringComparison.Ordinal);
            int inputFocusRuleEnd = searchCss.IndexOf('}', inputFocusRuleStart);
            string inputFocusRule = searchCss.Substring(inputFocusRuleStart, inputFocusRuleEnd - inputFocusRuleStart);
            int expandedRuleStart = searchCss.IndexOf(".e-appbar ::deep .appbar-search-box-expanded {", StringComparison.Ordinal);
            int expandedRuleEnd = searchCss.IndexOf('}', expandedRuleStart);
            string expandedRule = searchCss.Substring(expandedRuleStart, expandedRuleEnd - expandedRuleStart);

            Assert.True(configurable.IndexOf("<AppBarSearchBox", StringComparison.Ordinal)
                < configurable.IndexOf("aria-label=\"Notifications\"", StringComparison.Ordinal));
            Assert.True(scroll.IndexOf("<AppBarSearchBox", StringComparison.Ordinal)
                < scroll.IndexOf("aria-label=\"View notifications\"", StringComparison.Ordinal));
            Assert.True(theme.IndexOf("<AppBarSearchBox", StringComparison.Ordinal)
                < theme.IndexOf("aria-label=\"Open sample settings\"", StringComparison.Ordinal));
            Assert.True(prominent.IndexOf("<AppBarSearchBox", StringComparison.Ordinal)
                < prominent.IndexOf("aria-label=\"Notifications\"", StringComparison.Ordinal));
            Assert.Contains("transition: width 400ms ease, min-inline-size 400ms ease", searchCss, StringComparison.Ordinal);
            Assert.Contains(".appbar-search-box-expanded", expandedRule, StringComparison.Ordinal);
            Assert.Contains("flex: 0 1 auto;", searchCss, StringComparison.Ordinal);
            Assert.Contains("min-inline-size: min(112px, 100%);", expandedRule, StringComparison.Ordinal);
            Assert.DoesNotContain(".e-appbar-overflow-active ::deep .appbar-search-box", searchCss, StringComparison.Ordinal);
            Assert.Contains("left = direction === \"rtl\" ? searchBounds.left - 48 : searchBounds.right + 8;", appbarScript, StringComparison.Ordinal);
            Assert.Contains("width:40px", searchComponent, StringComparison.Ordinal);
            Assert.Contains("$\"width:{Width}\"", searchComponent, StringComparison.Ordinal);
            Assert.Contains("border-radius: 6px", searchCss, StringComparison.Ordinal);
            Assert.Contains("overflow: hidden;", searchBoxRule, StringComparison.Ordinal);
            Assert.Contains("outline: 2px solid #fff;", focusWithinRule, StringComparison.Ordinal);
            Assert.Contains("outline-offset: 2px;", focusWithinRule, StringComparison.Ordinal);
            Assert.Contains(".appbar-search-toggle:hover", searchCss, StringComparison.Ordinal);
            Assert.DoesNotContain("border-radius: 50%", toggleRule, StringComparison.Ordinal);
            Assert.Contains("outline: none;", toggleFocusRule, StringComparison.Ordinal);
            Assert.Contains("outline: none;", inputFocusRule, StringComparison.Ordinal);
            Assert.Contains("align-items: center", searchCss, StringComparison.Ordinal);
            Assert.Contains("justify-content: center", searchCss, StringComparison.Ordinal);
            Assert.DoesNotContain("box-shadow: 0 0 0 2px", searchCss, StringComparison.Ordinal);
            Assert.DoesNotContain(".appbar-search-box:has(.e-input-base-wrapper input:focus-visible)", searchCss, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-010 Position variations retains hero and card styling")]
        public void PositionVariations_UsesHeroAndCardStyling()
        {
            string position = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "PositionVariationsDemo.razor"));
            string styles = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.Contains("showcase-position-hero", position, StringComparison.Ordinal);
            Assert.Contains("showcase-position-grid", position, StringComparison.Ordinal);
            Assert.Contains("showcase-position-card-icon", position, StringComparison.Ordinal);
            Assert.Contains("linear-gradient(105deg, #5657d9 0%, #a362e8 64%, #cb8be8 100%)", styles, StringComparison.Ordinal);
            Assert.Contains("linear-gradient(145deg, #f3c6ed 0 30%, #8e7ae9 30% 54%, #3227b8 54%)", styles, StringComparison.Ordinal);
            Assert.Contains("background: linear-gradient(135deg, rgba(86, 87, 217, 0.16), rgba(203, 139, 232, 0.22));", styles, StringComparison.Ordinal);
            Assert.Contains("background: linear-gradient(135deg, #dcdcff, #b4aef0);", styles, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-011 Overflow layout protects the leading item and truncates the title")]
        public void OverflowLayout_ProtectsLeadingItemAndTruncatesTitle()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            int leadingRuleIndex = css.IndexOf("\n.e-appbar-leading {", StringComparison.Ordinal);
            int titleRuleIndex = css.IndexOf(
                "\n.e-appbar-overflow-active .e-appbar-title-area {",
                StringComparison.Ordinal);
            Assert.True(leadingRuleIndex >= 0);
            Assert.True(titleRuleIndex >= 0);
            string leadingRule = css.Substring(leadingRuleIndex).Split('}')[0];
            string titleRule = css.Substring(titleRuleIndex).Split('}')[0];
            string menuRule = css.Split(new[] { ".e-appbar-overflow-menu {" }, StringSplitOptions.None)[1]
                .Split('}')[0];

            Assert.Contains("flex: 0 0 auto;", leadingRule, StringComparison.Ordinal);
            Assert.Contains("flex: 1 1 48px;", titleRule, StringComparison.Ordinal);
            Assert.Contains("min-inline-size: 48px;", titleRule, StringComparison.Ordinal);
            Assert.Contains("text-overflow: ellipsis;", css, StringComparison.Ordinal);
            Assert.Contains("inline-size: max-content;", menuRule, StringComparison.Ordinal);
            Assert.DoesNotContain("min-inline-size: 184px;", menuRule, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-012 AppBar demos use one page-scoped stylesheet")]
        public void AppBarDemos_UseCentralizedPageStyles()
        {
            string appBarSamples = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar");
            string pagePath = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor");
            string stylesPath = RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css");
            string page = File.ReadAllText(pagePath);
            string styles = File.ReadAllText(stylesPath);

            Assert.Contains("class=\"appbar-demo-page\"", page, StringComparison.Ordinal);
            Assert.Equal(9, page.Split("<CodePreview", StringSplitOptions.None).Length - 1);
            Assert.Contains("typeof(WorkspaceShowcaseDemo)", page, StringComparison.Ordinal);
            Assert.Contains(".appbar-demo-page ::deep", styles, StringComparison.Ordinal);

            foreach (string demo in Directory.GetFiles(appBarSamples, "*.razor"))
            {
                Assert.DoesNotContain("<style", File.ReadAllText(demo), StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact(DisplayName = "A-APPBAR-RESP-013 Position Variations reserve a flow slot for Fixed")]
        public void PositionVariations_FixedPlacementReservesItsLayoutSlot()
        {
            string demo = File.ReadAllText(RepoFile(
            "samples",
            "Blazor.Toolkit.Samples.Client",
            "Pages",
            "Demos",
            "Navigations",
            "AppBar",
            "PositionVariationsDemo.razor"));

            Assert.Contains("class=\"showcase-position-fixed-spacer\" aria-hidden=\"true\"", demo, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-014 Overflow menu closes on scroll and cleans up its listener")]
        public void OverflowMenu_ClosesOnScrollAndRemovesListener()
        {
            string script = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));
            int closeStart = script.IndexOf("function closeOverflowMenu(", StringComparison.Ordinal);
            int closeEnd = script.IndexOf("\nfunction onOverflowMenuKeyDown(", closeStart, StringComparison.Ordinal);
            int detachStart = script.IndexOf("function detachOverflow(", StringComparison.Ordinal);
            int detachEnd = script.IndexOf("\nfunction attachInteractions(", detachStart, StringComparison.Ordinal);

            Assert.Contains("state.onDocumentScroll = () => closeOverflowMenu(state);", script, StringComparison.Ordinal);
            Assert.Contains(
                "document.addEventListener(\"scroll\", state.onDocumentScroll, true);",
                script,
                StringComparison.Ordinal);
            Assert.Contains(
                "document.removeEventListener(\"scroll\", state.onDocumentScroll, true);",
                script.Substring(closeStart, closeEnd - closeStart),
                StringComparison.Ordinal);
            Assert.Contains(
                "document.removeEventListener(\"scroll\", state.onDocumentScroll, true);",
                script.Substring(detachStart, detachEnd - detachStart),
                StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-015 Wrapped AppBars reserve bottom spacing")]
        public void WrappedAppBars_ReserveBottomSpacing()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            int wrapRuleStart = css.IndexOf(".e-appbar-overflow-wrap {", StringComparison.Ordinal);
            Assert.True(wrapRuleStart >= 0);
            string wrapRule = css.Substring(wrapRuleStart).Split('}')[0];

            Assert.Contains("padding-block-end: 8px;", wrapRule, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-RESP-016 Workspace theme cleanup is skipped before observer registration")]
        public void WorkspaceShowcase_DisposesThemeReferenceWithoutCallingJavaScriptBeforeObserverRegistration()
        {
            string source = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "WorkspaceShowcaseDemo.razor"));
            int observerCall = source.IndexOf(
                "await JS.InvokeVoidAsync(\"mainLayout.observeTheme\", _themeReference);",
                StringComparison.Ordinal);
            int observerRegistered = source.IndexOf("_themeObserverInitialized = true;", observerCall, StringComparison.Ordinal);
            int disposeStart = source.IndexOf("public async ValueTask DisposeAsync()", StringComparison.Ordinal);
            int disposeEnd = source.IndexOf("private void AddComponent", disposeStart, StringComparison.Ordinal);
            string disposeMethod = source.Substring(disposeStart, disposeEnd - disposeStart);
            int cleanupGuard = disposeMethod.IndexOf("if (_themeObserverInitialized)", StringComparison.Ordinal);
            int cleanupCall = disposeMethod.IndexOf(
                "await JS.InvokeVoidAsync(\"mainLayout.disposeThemeObserver\");",
                StringComparison.Ordinal);
            int finallyBlock = disposeMethod.IndexOf("finally", StringComparison.Ordinal);
            int referenceDispose = disposeMethod.IndexOf("_themeReference?.Dispose();", StringComparison.Ordinal);

            Assert.True(observerCall >= 0);
            Assert.True(observerRegistered > observerCall);
            Assert.True(cleanupGuard >= 0 && cleanupGuard < cleanupCall);
            Assert.True(cleanupCall >= 0 && finallyBlock > cleanupCall);
            Assert.True(referenceDispose > finallyBlock);
        }

        private static string RepoFile(params string[] segments)
        {
            string root = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(root, "Directory.Build.props")))
            {
                DirectoryInfo? parent = Directory.GetParent(root);
                Assert.True(parent is not null, "Could not locate repository root.");
                root = parent!.FullName;
            }

            return Path.Combine([root, .. segments]);
        }
    }
}
