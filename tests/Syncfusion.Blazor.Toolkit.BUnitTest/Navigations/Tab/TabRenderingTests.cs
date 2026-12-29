using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>Public API, rendering, semantics and invalid configuration of SfTab.</summary>
    public partial class TabRenderingTests : TabTestBase
    {
        [System.Text.RegularExpressions.GeneratedRegex(@"\.(e-[a-z-]+)")]
        private static partial System.Text.RegularExpressions.Regex ClassNamePattern();

        private static readonly string[] ExpectedParameters =
        [
            "AdditionalAttributes", "AllowClose", "AllowPin", "AllowReorder", "AriaLabel", "AriaLabelledBy",
            "ChildContent", "ClosableField", "ClosableSelector", "Closed", "Closing", "ContentField", "ContentSelector",
            "ContentTemplate", "CssClass", "Disabled", "DisabledField", "DisabledSelector", "EnableSwipe", "HeaderField",
            "HeaderSelector", "HeaderStyle", "HeaderTemplate", "Height", "Id", "ItemKey", "Items", "KeepAlive",
            "LoadOnDemand", "Orientation", "OverflowMode", "PersistenceFailed", "PersistenceKey", "PinChanging", "PinnedChanged",
            "PinnedField", "PinnedSelector", "Reordered", "Reordering", "SelectedIndex", "SelectedIndexChanged",
            "SelectedItem", "SelectedItemChanged", "Selected", "Selecting", "StatePersistence", "UrlBinding",
            "UrlParameterName", "UrlUpdateMode", "VisibleField", "VisibleSelector", "Width",
        ];

        [Fact(DisplayName = "U-TBS-191 U-TBS-343 AC-TBS-076 SfTab<TItem> and SfTabItem expose exactly the API.md parameters: no animation or header-position API, tab list before panels")]
        public void PublicApi_MatchesContract()
        {
            string markup = RenderDeclared().Markup;
            Assert.True(markup.IndexOf("role=\"tablist\"", StringComparison.Ordinal) < markup.IndexOf("role=\"tabpanel\"", StringComparison.Ordinal));
            Assert.DoesNotContain(typeof(SfTab<object>).GetProperties().Concat(typeof(SfTabItem).GetProperties()),
                p => p.Name.Contains("Animat", StringComparison.Ordinal) || p.Name.Contains("Position", StringComparison.Ordinal) || p.Name.Contains("Placement", StringComparison.Ordinal));

            Type tab = typeof(SfTab<object>);
            Assert.Equal("Syncfusion.Blazor.Toolkit", tab.Namespace);
            Assert.True(typeof(SfBaseComponent).IsAssignableFrom(tab));
            string[] parameters = [.. tab.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null).Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal)];
            Assert.Equal(ExpectedParameters.OrderBy(n => n, StringComparer.Ordinal), parameters);
            Assert.DoesNotContain(parameters, name => name.Contains("Position", StringComparison.Ordinal) || name == "EnableRtl" || name == "HtmlAttributes");

            string[] itemParameters = [.. typeof(SfTabItem).GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null).Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal)];
            Assert.Equal(["ChildContent", "Closable", "ContentTemplate", "CssClass", "Disabled", "Header", "HeaderTemplate", "Id", "Pinned", "Visible"], itemParameters);

            string[] methods = [.. tab.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Select(m => m.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal)];
            foreach (string method in new[] { "FocusAsync", "SelectAsync", "CloseAsync", "CloseItemAsync", "ReopenAsync", "PinAsync", "ReorderAsync", "ScrollToAsync" })
            {
                Assert.Contains(method, methods);
            }
            Assert.Equal(["Auto", "Scroll", "Popup"], Enum.GetNames<TabOverflowMode>());
            Assert.Equal(["Top", "Bottom", "Left", "Right"], Enum.GetNames<TabOrientation>());
            Assert.Equal(["None", "Session", "Local"], Enum.GetNames<TabStatePersistence>());
            Assert.Equal(["None", "Hash", "Query"], Enum.GetNames<TabUrlBindingMode>());
            Assert.Equal(["Replace", "Push"], Enum.GetNames<TabUrlUpdateMode>());
            Assert.Equal(["Default", "Fill", "Background"], Enum.GetNames<TabHeaderStyle>());
        }

        [Fact(DisplayName = "U-TBS-001 U-TBS-002 U-TBS-003 U-TBS-097 U-TBS-211 AC-TBS-001/005/008/009 tabs render in source order with resolving ARIA references and no toolbar role")]
        public void Declarative_RendersSemantics()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            Assert.Single(cut.FindAll("[role=tablist]"));
            Assert.Empty(cut.FindAll("[role=toolbar]"));
            var tabs = cut.FindAll("[role=tab]");
            Assert.Equal(Headers, tabs.Select(t => t.TextContent.Trim()));
            var panels = cut.FindAll("[role=tabpanel]");
            Assert.Equal(4, panels.Count);
            foreach (var tab in tabs)
            {
                var panel = cut.Find("#" + tab.GetAttribute("aria-controls"));
                Assert.Equal("tabpanel", panel.GetAttribute("role"));
                Assert.Equal(tab.Id, panel.GetAttribute("aria-labelledby"));
            }
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
            Assert.Single(panels, panel => !panel.HasAttribute("hidden"));
            Assert.Equal("Sections", cut.Find("[role=tablist]").GetAttribute("aria-label"));
            string markup = cut.Markup;
            Assert.True(markup.IndexOf("role=\"tablist\"", StringComparison.Ordinal) < markup.IndexOf("role=\"tabpanel\"", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "OD-01 IDs use the Id scope plus the stable item identity")]
        public void Ids_AreDeterministic()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Id, "settings"));
            Assert.Equal("settings-tab-alpha", cut.FindAll("[role=tab]")[0].Id);
            Assert.Equal("settings-panel-alpha", cut.FindAll("[role=tabpanel]")[0].Id);

            IRenderedComponent<SfTab<object>> generated = RenderDeclared();
            Assert.Matches("^tab-[0-9]+-tab-alpha$", generated.FindAll("[role=tab]")[0].Id);
        }

        [Fact(DisplayName = "U-TBS-151 AC-TBS-060 IDs and roles are identical between a prerender and the next render scope")]
        public void Ids_StableAcrossScopes()
        {
            string first;
            using (BunitTestContext prerender = new())
            {
                first = string.Join("|", prerender.Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "S").Add(x => x.ChildContent, Declare(Four()))).FindAll("[role=tab],[role=tabpanel]").Select(e => e.GetAttribute("role") + ":" + e.Id));
            }
            using BunitTestContext hydrate = new();
            string second = string.Join("|", hydrate.Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "S").Add(x => x.ChildContent, Declare(Four()))).FindAll("[role=tab],[role=tabpanel]").Select(e => e.GetAttribute("role") + ":" + e.Id));
            Assert.Equal(first, second);
        }

        [Fact(DisplayName = "U-TBS-170 U-TBS-171 AC-TBS-003 an empty source renders no tab and reports -1")]
        public void Empty_RendersNothing()
        {
            int reported = 99;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound([], p => p.Add(x => x.SelectedIndexChanged, value => reported = value));
            Assert.Empty(cut.FindAll("[role=tab]"));
            Assert.Empty(cut.FindAll("[aria-selected=true]"));
            Assert.Single(cut.FindAll("[role=tablist]"));
            Assert.Equal(-1, reported);
            Assert.Equal(-1, cut.Instance.CurrentIndex);
        }

        [Fact(DisplayName = "U-TBS-004 AC-TBS-003 the first enabled tab is selected; all disabled tabs leave no tab selected")]
        public void AllDisabled_NoSelection()
        {
            IRenderedComponent<SfTab<object>> firstDisabled = RenderDeclared(null, Four(0));
            Assert.Equal(["false", "true", "false", "false"], SelectedFlags(firstDisabled));
            Assert.Equal("Beta", VisiblePanelText(firstDisabled));

            IRenderedComponent<SfTab<object>> cut = RenderDeclared(null, Four(0, 1, 2, 3));
            Assert.All(SelectedFlags(cut), flag => Assert.Equal("false", flag));
            Assert.All(cut.FindAll("[role=tab]"), tab => Assert.Equal("true", tab.GetAttribute("aria-disabled")));
        }

        [Fact(DisplayName = "U-TBS-210 AC-TBS-002 ChildContent and Items together throw before render")]
        public void BothSources_Throw()
        {
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "S").Add(x => x.Items, Records()).Add(x => x.ChildContent, Declare(Four()))));
            Assert.Contains("ChildContent", ex.Message, StringComparison.Ordinal);
            Assert.Contains("Items", ex.Message, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBS-143 AC-TBS-004 duplicate identities throw before tab markup is emitted")]
        public void Duplicates_Throw()
        {
            List<TabRecord> items = [new("same", "A"), new("same", "B")];
            Assert.Throws<InvalidOperationException>(() => RenderBound(items));
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(null, ("x", "A", false), ("x", "B", false)));
        }

        [Theory(DisplayName = "U-TBS-345 AC-TBS-063 neither or both names throw; a single name is applied to the tab list and tabs are named by their headers")]
        [InlineData(null, null, false)]
        [InlineData("Name", "label-id", false)]
        [InlineData("Settings", null, true)]
        [InlineData(null, "settings-heading", true)]
        public void AccessibleName_Required(string? label, string? labelledBy, bool valid)
        {
            if (!valid)
            {
                Assert.Throws<InvalidOperationException>(() => Render<SfTab<object>>(p => p
                    .Add(x => x.AriaLabel, label).Add(x => x.AriaLabelledBy, labelledBy).Add(x => x.ChildContent, Declare(Four()))));
                return;
            }
            IRenderedComponent<SfTab<object>> cut = Render<SfTab<object>>(p => p
                .Add(x => x.AriaLabel, label).Add(x => x.AriaLabelledBy, labelledBy).Add(x => x.ChildContent, Declare(Four())));
            var list = cut.Find("[role=tablist]");
            Assert.Equal(label, list.GetAttribute("aria-label"));
            Assert.Equal(labelledBy, list.GetAttribute("aria-labelledby"));
            Assert.All(cut.FindAll("[role=tab]"), tab => Assert.False(tab.HasAttribute("aria-label")));
            Assert.Equal(Headers, cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
        }

        [Fact(DisplayName = "API invalid configuration: reserved attributes, persistence key, query name, stable identity, field mapping")]
        public void InvalidConfiguration_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(p => p.AddUnmatched("role", "toolbar")));
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(p => p.AddUnmatched("tabindex", "0")));
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(p => p.Add(x => x.StatePersistence, TabStatePersistence.Local)));
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Query)));
            Assert.Throws<InvalidOperationException>(() => RenderDeclared(p => p.Add(x => x.AllowPin, true), (null, "No id", false)));
            Assert.Throws<InvalidOperationException>(() => Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "S").Add(x => x.Items, Records()).Add(x => x.AllowReorder, true)));
            InvalidOperationException field = Assert.Throws<InvalidOperationException>(() => Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "S").Add(x => x.Items, Records()).Add(x => x.DisabledField, "Title")));
            Assert.Contains("DisabledField", field.Message, StringComparison.Ordinal);
            Assert.Contains(nameof(TabRecord), field.Message, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBS-011 U-TBS-020 U-TBS-021 AC-TBS-006 selectors win over fields and templates replace built-in content")]
        public void Selectors_And_Templates()
        {
            IRenderedComponent<SfTab<TabRecord>> cut = Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "S").Add(x => x.Items, Records(2))
                .Add(x => x.HeaderField, "Key").Add(x => x.HeaderSelector, r => "Sel " + r.Title)
                .Add(x => x.ContentField, "Body"));
            Assert.Equal("Sel Tab 0", cut.FindAll("[role=tab]")[0].TextContent.Trim());
            Assert.Equal("Tab 0 body", VisiblePanelText(cut));

            IRenderedComponent<SfTab<TabRecord>> templated = Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "S").Add(x => x.Items, Records(2))
                .Add(x => x.HeaderTemplate, r => b => b.AddMarkupContent(0, "<b>" + r.Key + "</b>"))
                .Add(x => x.ContentTemplate, r => b => b.AddMarkupContent(0, "<i>" + r.Key + "</i>")));
            Assert.NotNull(templated.Find("[role=tab] b"));
            Assert.Equal("k0", templated.Find("[role=tabpanel]:not([hidden]) i").TextContent);
        }

        [Theory(DisplayName = "AC-TBS-007 header styles set the matching root class")]
        [InlineData(TabHeaderStyle.Default, "e-tab-style-default")]
        [InlineData(TabHeaderStyle.Fill, "e-tab-style-fill")]
        [InlineData(TabHeaderStyle.Background, "e-tab-style-background")]
        public void HeaderStyles(TabHeaderStyle style, string expected)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.HeaderStyle, style));
            Assert.Contains(expected, cut.Find("[data-testid=tab-root]").ClassList);
        }

        [Fact(DisplayName = "AC-TBS-046/059 before measurement no overflow or scroll control is rendered")]
        public void Unmeasured_NoOverflowControls()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            Assert.Empty(cut.FindAll(".e-tab-overflow"));
            Assert.Empty(cut.FindAll(".e-tab-scroll-left"));
            Assert.Equal("None", cut.Find("[data-testid=tab-root]").GetAttribute("data-overflow-mode"));
        }

        [Fact(DisplayName = "U-TBS-130 U-TBS-131 U-TBS-190 AC-TBS-070 isolated CSS: companion .razor.css, e-tab prefix, Forced Colors focus ring, reduced motion stops transitions and animation")]
        public void CssIsolation_Files()
        {
            string root = FindRepositoryRoot();
            string folder = Path.Combine(root, "src", "Components", "Navigations", "Tabs");
            foreach (string razor in Directory.GetFiles(folder, "*.razor"))
            {
                Assert.True(File.Exists(razor + ".css"), razor + " has no companion .razor.css");
            }
            string css = File.ReadAllText(Path.Combine(folder, "SfTab.razor.css"));
            Assert.Contains("@media (forced-colors: active)", css, StringComparison.Ordinal);
            Assert.Contains("@media (prefers-reduced-motion: reduce)", css, StringComparison.Ordinal);
            string forced = MediaBlock(css, "@media (forced-colors: active)");
            Assert.Matches(@"\.e-tab-header\s+::deep\s+\.e-tab-close\.e-tab-control\s*\{\s*forced-color-adjust:\s*none;\s*\}", forced);
            Assert.Contains(".e-tab-item:focus-visible", forced, StringComparison.Ordinal);
            Assert.Contains("outline: 2px solid Highlight", forced, StringComparison.Ordinal);
            Assert.Contains("color: ButtonText;", forced, StringComparison.Ordinal);
            Assert.Contains("background: Highlight;", forced, StringComparison.Ordinal);
            Assert.Contains("color: HighlightText;", forced, StringComparison.Ordinal);
            Assert.Contains("color: GrayText;", forced, StringComparison.Ordinal);
            Assert.Contains(".e-tab .e-tab-item .e-tab-text", forced, StringComparison.Ordinal);
            Assert.Contains("background: Canvas;", forced, StringComparison.Ordinal);
            Assert.Contains(".e-tab .e-tab-item:hover:not(.e-tab-disabled):not(.e-tab-active)", forced, StringComparison.Ordinal);
            Assert.Contains("user-select: none;", css, StringComparison.Ordinal);
            Assert.Contains(".e-tab-header ::deep .e-tab-control", forced, StringComparison.Ordinal);
            string reduced = MediaBlock(css, "@media (prefers-reduced-motion: reduce)");
            Assert.Contains("transition: none", reduced, StringComparison.Ordinal);
            Assert.Contains("animation: none", reduced, StringComparison.Ordinal);
            // Every selector that animates outside the media query must be reset inside it.
            Assert.Contains(".e-tab-item", reduced, StringComparison.Ordinal);
            Assert.Contains(".e-tab-content", reduced, StringComparison.Ordinal);
            foreach (System.Text.RegularExpressions.Match match in ClassNamePattern().Matches(css))
            {
                string name = match.Groups[1].Value;
                Assert.True(name.StartsWith("e-tab", StringComparison.Ordinal) || name is "e-dark-mode" or "e-light-mode", name);
            }
        }

        internal static string MediaBlock(string css, string query)
        {
            int start = css.IndexOf(query, StringComparison.Ordinal);
            Assert.True(start >= 0, query + " is missing");
            int open = css.IndexOf('{', start);
            int depth = 0;
            for (int i = open; i < css.Length; i++)
            {
                depth += css[i] == '{' ? 1 : css[i] == '}' ? -1 : 0;
                if (depth == 0)
                {
                    return css[open..i];
                }
            }
            throw new InvalidOperationException(query + " block is not closed.");
        }

        internal static string TabCss()
        {
            return File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "Components", "Navigations", "Tabs", "SfTab.razor.css"));
        }

        internal static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            {
                directory = directory.Parent;
            }
            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
