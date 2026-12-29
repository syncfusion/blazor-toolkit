using System;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    public class AppBarSourceImprovementTests
    {
        [Fact(DisplayName = "A-APPBAR-SOURCE-001 AppBar script owns pointer ripple behavior")]
        public void AppBarScript_OwnsPointerRippleBehavior()
        {
            string script = File.ReadAllText(RepoFile("src", "wwwroot", "scripts", "appbar.js"));

            Assert.Contains("attachInteractions", script, StringComparison.Ordinal);
            Assert.Contains("detachInteractions", script, StringComparison.Ordinal);
            Assert.Contains("e-appbar-ripple", script, StringComparison.Ordinal);
            Assert.Contains("prefers-reduced-motion: reduce", script, StringComparison.Ordinal);
            Assert.Contains("event.button !== 0", script, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-002 AppBar CSS owns ripple and search focus presentation")]
        public void AppBarCss_OwnsRippleAndSearchFocusPresentation()
        {
            string css = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor.css"));

            Assert.Contains("e-appbar-ripple", css, StringComparison.Ordinal);
            Assert.Contains("e-appbar-ripple-animation", css, StringComparison.Ordinal);
            Assert.Contains("appbar-search-box", css, StringComparison.Ordinal);
            Assert.Contains("focus-visible", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-015 Projected buttons have a theme-aware focus outline and forced-colors system outline")]
        public void AppBarCss_ProjectedButtonFocusIndicatorIsVisibleAndThemeAware()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            Match projectedButtonRule = Regex.Match(
                css,
                @"\.e-appbar\s+::deep\s+\.e-btn:focus-visible\s*\{(?<declarations>[^}]*)\}",
                RegexOptions.Singleline);

            Assert.True(projectedButtonRule.Success, "Projected SfButton descendants need a dedicated focus-visible rule.");

            Match outline = Regex.Match(
                projectedButtonRule.Groups["declarations"].Value,
                @"\boutline\s*:\s*(?<width>\d+(?:\.\d+)?)px\s+(?<style>solid)\s+(?<color>[^;]+);");
            Assert.True(outline.Success, "The projected-button focus rule must declare a solid outline with an explicit width and color.");
            Assert.True(
                double.TryParse(outline.Groups["width"].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double width) && width >= 2,
                "The projected-button focus outline must be at least 2 CSS pixels wide.");
            Assert.True(
                outline.Groups["color"].Value.Contains("currentColor", StringComparison.Ordinal)
                    || outline.Groups["color"].Value.Contains("var(--color-sf-", StringComparison.Ordinal),
                "The projected-button focus outline color must adapt to the active theme.");

            const string forcedColorsMedia = "@media (forced-colors: active)";
            int mediaStart = css.IndexOf(forcedColorsMedia, StringComparison.Ordinal);
            Assert.True(mediaStart >= 0, "AppBar must define forced-colors focus styling.");
            int blockStart = css.IndexOf('{', mediaStart);
            int depth = 0;
            int blockEnd = -1;
            for (int index = blockStart; index >= 0 && index < css.Length; index++)
            {
                if (css[index] == '{')
                {
                    depth++;
                }
                else if (css[index] == '}' && --depth == 0)
                {
                    blockEnd = index;
                    break;
                }
            }

            Assert.True(blockEnd > blockStart, "The AppBar forced-colors media block must be complete.");
            string forcedColorsRule = css.Substring(blockStart + 1, blockEnd - blockStart - 1);
            Match projectedButtonForcedOutline = Regex.Match(
                forcedColorsRule,
                @"\.e-appbar\s+::deep\s+\.e-btn:focus-visible\s*\{(?<declarations>[^}]*)\}",
                RegexOptions.Singleline);
            Assert.True(projectedButtonForcedOutline.Success, "Projected buttons need a specific forced-colors focus rule.");
            Assert.Matches(
                @"\boutline\s*:\s*2px\s+solid\s+Highlight;",
                projectedButtonForcedOutline.Groups["declarations"].Value);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-013 AppBar controls use one 18px icon size")]
        public void AppBarControls_UseOneIconSize()
        {
            string css = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor.css"));

            Assert.Contains(".e-appbar ::deep .e-btn-icon,", css, StringComparison.Ordinal);
            Assert.Contains(".e-appbar ::deep .sb-icons", css, StringComparison.Ordinal);
            Assert.Contains("font-size: 18px;", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-APPBAR-111 Title heading levels use the same box metrics")]
        public void AppBarTitleCss_ResetsNativeHeadingDisplayAndPadding()
        {
            string css = File.ReadAllText(RepoFile(
                "src",
                "Components",
                "Navigations",
                "AppBar",
                "SfAppBar.razor.css"));
            int titleStart = css.IndexOf(".e-appbar-title {", StringComparison.Ordinal);
            Assert.True(titleStart >= 0);
            int titleEnd = css.IndexOf('}', titleStart);
            string titleStyles = css.Substring(titleStart, titleEnd - titleStart);

            Assert.Contains("display: block;", titleStyles, StringComparison.Ordinal);
            Assert.Contains("padding: 0;", titleStyles, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-003 AppBar page no longer loads demo ripple module")]
        public void AppBarPage_NoLongerLoadsDemoRippleModule()
        {
            string page = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor"));

            Assert.DoesNotContain("appbar-demo.js", page, StringComparison.Ordinal);
            Assert.DoesNotContain("appbar-demo-ripple", page, StringComparison.Ordinal);
            Assert.False(File.Exists(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "wwwroot",
                "appbar-demo.js")));
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-004 Navigation demo Home state stays visually distinct")]
        public void NavigationDemo_HomeState_IsStableAcrossButtonStates()
        {
            string demo = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "NavigationStylesDemo.razor"));
            string styles = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.Contains("CssClass=\"e-inherit navigation-item\"", demo, StringComparison.Ordinal);
            Assert.Contains("aria-current=\"page\"", demo, StringComparison.Ordinal);
            Assert.DoesNotContain("is-current", demo, StringComparison.Ordinal);
            Assert.DoesNotContain("text-decoration: underline", demo, StringComparison.Ordinal);
            Assert.Contains("LeadingContent", demo, StringComparison.Ordinal);
            Assert.Contains("e-menu", demo, StringComparison.Ordinal);
            Assert.Contains("line-height: 1;", styles, StringComparison.Ordinal);
            Assert.Contains("align-items: center", styles, StringComparison.Ordinal);
            Assert.Contains("margin-inline-start: 0", styles, StringComparison.Ordinal);
            Assert.Contains("margin-inline-end: 0", styles, StringComparison.Ordinal);

            const string navigationItemSelector = ".showcase-navigation .navigation-item {";
            int navigationItemStart = styles.IndexOf(navigationItemSelector, StringComparison.Ordinal);
            int navigationItemEnd = styles.IndexOf('}', navigationItemStart);
            string navigationItemStyles = styles.Substring(navigationItemStart, navigationItemEnd - navigationItemStart);
            Assert.Contains("column-gap: 8px", navigationItemStyles, StringComparison.Ordinal);

            int leadingStart = demo.IndexOf("<LeadingContent>", StringComparison.Ordinal);
            int leadingEnd = demo.IndexOf("</LeadingContent>", leadingStart, StringComparison.Ordinal);
            int navigationStart = demo.IndexOf("<nav ", StringComparison.Ordinal);
            int navigationEnd = demo.IndexOf("</nav>", navigationStart, StringComparison.Ordinal);
            string leadingContent = demo.Substring(leadingStart, leadingEnd - leadingStart);
            string navigationContent = demo.Substring(navigationStart, navigationEnd - navigationStart);

            Assert.Contains("@if (_navigationLayout == \"vertical\")", leadingContent, StringComparison.Ordinal);
            Assert.Contains("<span class=\"showcase-navigation-heading\">Workspace</span>", leadingContent, StringComparison.Ordinal);
            Assert.DoesNotContain("Workspace", navigationContent, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-014 Vertical navigation title has top spacing")]
        public void NavigationDemo_VerticalLeadingRow_HasTopSpacing()
        {
            string demo = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "NavigationStylesDemo.razor"));
            string styles = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.Contains("CssClass=\"@(_navigationLayout == \"vertical\" ? \"showcase-navigation-appbar--vertical\" : null)\"", demo, StringComparison.Ordinal);
            Assert.Contains(".showcase-navigation-appbar--vertical .showcase-navigation-leading", styles, StringComparison.Ordinal);
            Assert.Contains("padding-block-start: 12px", styles, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-005 AppBar demos use compact source searches and correct leading actions")]
        public void AppBarDemos_UseCompactSearchesAndCorrectLeadingActions()
        {
            string search = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "AppBarSearchBox.razor"));
            string basic = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "BasicShowcaseDemo.razor"));
            string position = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "PositionVariationsDemo.razor"));

            Assert.Contains("min(260px", search, StringComparison.Ordinal);
            Assert.DoesNotContain("Title=\"", basic, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Open profile\"", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("AppBarSearchBox", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("aria-label=\"Notifications\"", basic, StringComparison.Ordinal);
            Assert.Contains("LeadingContent", position, StringComparison.Ordinal);
            Assert.Contains("e-menu", position, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-006 Prominent metrics remain inside AppBar and scroll bar stays flat")]
        public void ProminentMetricsInsideAppBarAndScrollBarFlat()
        {
            string prominent = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "ProminentShowcaseDemo.razor"));
            string scrollStyles = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.True(prominent.IndexOf("showcase-prominent-metrics", StringComparison.Ordinal)
                < prominent.IndexOf("</SfAppBar>", StringComparison.Ordinal));
            Assert.DoesNotContain(".showcase-scroll-area .e-appbar::before", scrollStyles, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-007 Basic demo preserves its trailing actions")]
        public void BasicDemo_ComposesLeadingBrandAndTrailingActions()
        {
            string basic = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "BasicShowcaseDemo.razor"));
            string page = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor"));

            Assert.Contains("<LeadingContent>", basic, StringComparison.Ordinal);
            Assert.Contains("e-menu", basic, StringComparison.Ordinal);
            Assert.Contains(">Syncfusion</span>", basic, StringComparison.Ordinal);
            Assert.Contains("<AppBarSpacer />", basic, StringComparison.Ordinal);
            Assert.Contains("e-user", basic, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Open profile\"", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("AppBarSearchBox", basic, StringComparison.Ordinal);
            Assert.DoesNotContain("Title=", basic, StringComparison.Ordinal);

            int basicHeader = page.IndexOf("id=\"appbar-showcase\"", StringComparison.Ordinal);
            Assert.True(basicHeader >= 0, "The basic AppBar heading marker 'appbar-showcase' was not found.");
            int descriptionStart = page.LastIndexOf("<Description>", basicHeader, StringComparison.Ordinal);
            int descriptionEnd = page.IndexOf("</Description>", basicHeader, StringComparison.Ordinal);
            Assert.True(descriptionStart >= 0, "The basic AppBar Description block was not found.");
            Assert.True(descriptionEnd >= descriptionStart, "The basic AppBar Description block is not closed.");
            Assert.True(descriptionStart < basicHeader && basicHeader < descriptionEnd,
                "The appbar-showcase heading does not belong to the basic AppBar Description block.");
            string description = page.Substring(descriptionStart, descriptionEnd - descriptionStart);
            Assert.Contains("<code>SfAppBar</code>", description, StringComparison.Ordinal);
            Assert.Contains("application header or footer", description, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<code>Title</code>", description, StringComparison.Ordinal);
            Assert.Contains("PreviewComponent=\"typeof(BasicShowcaseDemo)\"", page, StringComparison.Ordinal);
            Assert.Contains("SourceFile=\"/Pages/Demos/Navigations/AppBar/BasicShowcaseDemo.razor\"", page, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-008 Configurable demo renders static activities and an optional leading menu")]
        public void ConfigurableDemo_RendersStaticActivitiesAndOptionalLeadingMenu()
        {
            string configurable = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "ConfigurableShowcaseDemo.razor"));

            Assert.Contains("e-notes", configurable, StringComparison.Ordinal);
            Assert.Contains("e-user", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-notes\" aria-label=\"Notifications\" data-testid=\"configurable-notifications\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit showcase-profile\" IconCss=\"sb-icons e-user\" aria-label=\"Profile\" data-testid=\"configurable-profile\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("data-testid=\"configurable-notifications\"", configurable, StringComparison.Ordinal);
            Assert.Contains("data-testid=\"configurable-profile\"", configurable, StringComparison.Ordinal);
            Assert.Contains("<AppBarSearchBox", configurable, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"e-inherit\" IconCss=\"sb-icons e-menu\" aria-label=\"Menu\" data-testid=\"configurable-menu\" />", configurable, StringComparison.Ordinal);
            Assert.Contains("data-testid=\"configurable-menu\"", configurable, StringComparison.Ordinal);
            Assert.Contains("e-menu", configurable, StringComparison.Ordinal);
            Assert.Contains("<label><input type=\"checkbox\" @bind=\"_showMenu\" /> Show menu</label>", configurable, StringComparison.Ordinal);
            Assert.Contains("<LeadingContent>", configurable, StringComparison.Ordinal);
            Assert.Contains("@if (_showMenu)", configurable, StringComparison.Ordinal);
            Assert.True(configurable.IndexOf("<LeadingContent>", StringComparison.Ordinal)
                < configurable.IndexOf("aria-label=\"Menu\"", StringComparison.Ordinal));
            Assert.True(configurable.IndexOf("aria-label=\"Menu\"", StringComparison.Ordinal)
                < configurable.IndexOf("</LeadingContent>", StringComparison.Ordinal));
            Assert.Contains("private bool _showMenu = true;", configurable, StringComparison.Ordinal);
            Assert.True(configurable.IndexOf("<AppBarSearchBox", StringComparison.Ordinal)
                < configurable.IndexOf("aria-label=\"Notifications\"", StringComparison.Ordinal));
            Assert.True(configurable.IndexOf("aria-label=\"Notifications\"", StringComparison.Ordinal)
                < configurable.IndexOf("aria-label=\"Profile\"", StringComparison.Ordinal));
            Assert.DoesNotContain("AppBarActionOverflow", configurable, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-009 Dense demo preserves its report actions and optional separator")]
        public void DenseDemo_GroupsOriginalReportActionsWithOptionalSeparator()
        {
            string dense = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "DenseShowcaseDemo.razor"));
            string page = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor"));
            int separatorCount = dense.Split(new[] { "<AppBarSeparator />" }, StringSplitOptions.None).Length - 1;
            int toggleCount = dense.Split(new[] { "@if (_showSeparator)" }, StringSplitOptions.None).Length - 1;

            Assert.Equal(3, separatorCount);
            Assert.Equal(3, toggleCount);
            Assert.Contains("aria-label=\"Filter reports\"", dense, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Refresh reports\"", dense, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Download reports\"", dense, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Print reports\"", dense, StringComparison.Ordinal);
            Assert.Contains("aria-label=\"Share reports\"", dense, StringComparison.Ordinal);
            Assert.DoesNotContain("Search reports", dense, StringComparison.Ordinal);
            Assert.DoesNotContain("Export reports", dense, StringComparison.Ordinal);
            Assert.Contains("Dense mode uses a 48px minimum height by default.", dense, StringComparison.Ordinal);
            Assert.DoesNotContain("'", dense, StringComparison.Ordinal);
            Assert.Contains("optional", page, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-010 Prominent demo keeps its report label and removes chart and footer clutter")]
        public void ProminentDemo_PreservesReportLabelWithoutChartOrStatusFooter()
        {
            string prominent = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "ProminentShowcaseDemo.razor"));
            int metricsStart = prominent.IndexOf("showcase-prominent-metrics", StringComparison.Ordinal);
            int appBarEnd = prominent.IndexOf("</SfAppBar>", StringComparison.Ordinal);

            Assert.DoesNotContain("showcase-prominent-chart", prominent, StringComparison.Ordinal);
            Assert.Contains("<SfButton CssClass=\"showcase-prominent-report e-inherit\">View reports</SfButton>", prominent, StringComparison.Ordinal);
            Assert.DoesNotContain("All services operational", prominent, StringComparison.Ordinal);
            Assert.DoesNotContain("Last updated 2 minutes ago", prominent, StringComparison.Ordinal);
            Assert.DoesNotContain("showcase-prominent-status", prominent, StringComparison.Ordinal);
            Assert.DoesNotContain("WORKSPACE OVERVIEW", prominent, StringComparison.Ordinal);
            Assert.Contains("AI Dashboard Workspace", prominent, StringComparison.Ordinal);
            Assert.True(metricsStart >= 0 && metricsStart < appBarEnd);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-011 Prominent profile button keeps stable circle sizing across states")]
        public void ProminentProfile_UsesStableCircularButtonStyling()
        {
            string appBarStyles = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Components",
                "Navigations",
                "AppBar.razor.css"));

            Assert.Contains("showcase-prominent-appbar .e-btn.showcase-prominent-profile", appBarStyles, StringComparison.Ordinal);
            Assert.Contains("box-sizing: border-box", appBarStyles, StringComparison.Ordinal);
            Assert.Contains("padding: 0", appBarStyles, StringComparison.Ordinal);
            Assert.Contains("align-items: center", appBarStyles, StringComparison.Ordinal);
            Assert.Contains("justify-content: center", appBarStyles, StringComparison.Ordinal);
            Assert.Contains(".showcase-prominent-profile:hover", appBarStyles, StringComparison.Ordinal);
            Assert.Contains(".showcase-prominent-profile:active", appBarStyles, StringComparison.Ordinal);
            Assert.Contains(".showcase-prominent-profile:focus-visible", appBarStyles, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "A-APPBAR-SOURCE-012 Scroll Behavior demo waits for its target reference before rendering AppBar")]
        public void ScrollBehaviorDemo_WaitsForScrollTargetReference()
        {
            string scroll = File.ReadAllText(RepoFile(
                "samples",
                "Blazor.Toolkit.Samples.Client",
                "Pages",
                "Demos",
                "Navigations",
                "AppBar",
                "ScrollBehaviorShowcaseDemo.razor"));

            Assert.Contains("<SfAppBar", scroll, StringComparison.Ordinal);
            Assert.Contains("ScrollTarget=\"_scrollTarget\"", scroll, StringComparison.Ordinal);
            Assert.Contains("@if (_scrollTargetReady)", scroll, StringComparison.Ordinal);
            Assert.Contains("protected override void OnAfterRender(bool firstRender)", scroll, StringComparison.Ordinal);
            Assert.Contains("StateHasChanged();", scroll, StringComparison.Ordinal);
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
