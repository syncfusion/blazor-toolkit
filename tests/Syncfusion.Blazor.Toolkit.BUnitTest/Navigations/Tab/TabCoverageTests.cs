using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>Records every navigation with its history mode.</summary>
    public sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager(string uri = "http://localhost/page")
        {
            Initialize("http://localhost/", uri);
        }

        public List<(string Uri, bool Replace)> History { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            Uri = ToAbsoluteUri(uri).ToString();
            History.Add((Uri, options.ReplaceHistoryEntry));
            NotifyLocationChanged(false);
        }
    }

    /// <summary>Serves only the given strings; every other key reports ResourceNotFound.</summary>
    public sealed class MapLocalizer(Dictionary<string, string> map) : IStringLocalizer
    {
        public LocalizedString this[string name] => map.TryGetValue(name, out string? value)
            ? new LocalizedString(name, value)
            : new LocalizedString(name, name, resourceNotFound: true);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => map.Select(pair => new LocalizedString(pair.Key, pair.Value));
    }

    /// <summary>Data-bound fields, templates, styles, theme, localization, pin, reorder, URL and persistence rows.</summary>
    public partial class TabCoverageTests : TabTestBase
    {
        [GeneratedRegex("\"(Tab_[A-Za-z]+)\"")]
        private static partial Regex ResourceKeyPattern();

        [GeneratedRegex(@"(--[\w-]+)\s*:")]
        private static partial Regex DeclarationPattern();

        [GeneratedRegex(@"var\(\s*(--[\w-]+)")]
        private static partial Regex UsagePattern();

        [GeneratedRegex(@"--e-tab-[\w-]+:\s*var\((--color-sf-[\w-]+)")]
        private static partial Regex ThemedTokenPattern();

        [GeneratedRegex(@"(--e-tab-[\w-]+):\s*(?:var\([\w-]+,\s*)?(#[0-9a-fA-F]{6})")]
        private static partial Regex ColourTokenPattern();

        private static string[] HeaderTexts<T>(IRenderedComponent<SfTab<T>> cut) => [.. cut.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim())];

        private RecordingNavigationManager UseNavigation(string uri = "http://localhost/page")
        {
            RecordingNavigationManager navigation = new(uri);
            Services.AddSingleton<NavigationManager>(navigation);
            return navigation;
        }

        private BunitJSModuleInterop LooseModule()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            return module;
        }

        #region data binding and templates

        [Fact(DisplayName = "U-TBS-010 data-bound headers are generated from HeaderField")]
        public void HeaderField_GeneratesHeaders()
        {
            IRenderedComponent<SfTab<TabRecord>> cut = Render<SfTab<TabRecord>>(p => p
                .Add(x => x.AriaLabel, "Records")
                .Add(x => x.Items, Records(3))
                .Add(x => x.ItemKey, r => r.Key)
                .Add(x => x.HeaderField, nameof(TabRecord.Title)));
            Assert.Equal(["Tab 0", "Tab 1", "Tab 2"], HeaderTexts(cut));
        }

        [Fact(DisplayName = "U-TBS-012 ItemKey is the identity: new instances with the same key keep selection and DOM IDs after a reorder")]
        public void ItemKey_IsIdentity()
        {
            List<TabRecord> items = Records(3);
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.SelectedIndex, 1).Add(x => x.Id, "rec"));
            string id = cut.FindAll("[role=tab]")[1].Id!;
            Assert.Contains("k1", id, StringComparison.Ordinal);

            List<TabRecord> fresh = [items[2] with { Title = "Two" }, items[0] with { Title = "Zero" }, items[1] with { Title = "One" }];
            cut.Render(p => p.Add(x => x.Items, fresh));
            Assert.Equal(["Two", "Zero", "One"], HeaderTexts(cut));
            Assert.Equal("One body", VisiblePanelText(cut));
            Assert.Equal(id, cut.Find("[role=tab][aria-selected=true]").Id);
        }

        [Fact(DisplayName = "U-TBS-022 declarative HeaderTemplate and ContentTemplate on SfTabItem render in the tab and the panel")]
        public void Declarative_Templates()
        {
            RenderFragment items = builder =>
            {
                builder.OpenComponent<SfTabItem>(0);
                builder.AddAttribute(1, nameof(SfTabItem.Id), "tpl");
                builder.AddAttribute(2, nameof(SfTabItem.Header), "Plain");
                builder.AddAttribute(3, nameof(SfTabItem.HeaderTemplate), (RenderFragment)(h => h.AddMarkupContent(0, "<em class=\"ht\">Rich</em>")));
                builder.AddAttribute(4, nameof(SfTabItem.ContentTemplate), (RenderFragment)(c => c.AddMarkupContent(0, "<p class=\"ct\">Body</p>")));
                builder.CloseComponent();
            };
            IRenderedComponent<SfTab<object>> cut = Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "T").Add(x => x.ChildContent, items));
            Assert.Equal("Rich", cut.Find("[role=tab] em.ht").TextContent);
            Assert.Equal("Body", cut.Find("[role=tabpanel] p.ct").TextContent);
        }

        [Fact(DisplayName = "U-TBS-144 @key drives render-tree reconciliation only: re-keyed SfTabItems with the same Id keep selection and tab IDs")]
        public void Key_IsNotIdentity()
        {
            RenderFragment Keyed(string suffix) => builder =>
            {
                foreach (string header in Headers)
                {
                    builder.OpenComponent<SfTabItem>(0);
                    builder.SetKey(header + suffix);
                    builder.AddAttribute(1, nameof(SfTabItem.Id), header.ToLowerInvariant());
                    builder.AddAttribute(2, nameof(SfTabItem.Header), header);
                    builder.AddAttribute(3, nameof(SfTabItem.ChildContent), (RenderFragment)(c => c.AddContent(0, header)));
                    builder.CloseComponent();
                }
            };
            IRenderedComponent<SfTab<object>> cut = Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "K").Add(x => x.ChildContent, Keyed("-1")));
            cut.FindAll("[role=tab]")[2].Click();
            string[] ids = [.. cut.FindAll("[role=tab]").Select(t => t.Id!)];
            cut.Render(p => p.Add(x => x.ChildContent, Keyed("-2")));
            Assert.Equal(ids, cut.FindAll("[role=tab]").Select(t => t.Id!));
            Assert.Equal("Gamma", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-341 header text containing markup is rendered HTML-encoded")]
        public void Header_IsEncoded()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(null, ("x", "<b>Bold</b>", false));
            var tab = cut.Find("[role=tab]");
            Assert.Empty(tab.QuerySelectorAll("b"));
            Assert.Equal("<b>Bold</b>", tab.TextContent.Trim());
            Assert.Contains("&lt;b&gt;", tab.InnerHtml, StringComparison.Ordinal);
        }

        #endregion

        #region close button and activation

        [Fact(DisplayName = "U-TBS-061 I-TBS-002 each close control is an SfButton instance whose click runs the close flow")]
        public void Close_IsSfButton()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true));
            List<IRenderedComponent<SfButton>> closers = [.. cut.FindComponents<SfButton>().Where(b => b.Instance.CssClass?.Contains("e-tab-close", StringComparison.Ordinal) == true)];
            Assert.Equal(4, closers.Count);
            Assert.Equal("Close Beta", closers[1].Find("button").GetAttribute("aria-label"));
            closers[1].Find("button").Click();
            Assert.Equal(["Alpha", "Gamma", "Delta"], HeaderTexts(cut));
        }

        [Fact(DisplayName = "U-TBS-084 U-TBS-092 arrows never activate; Enter/Space (native button click) on a focused or programmatically focused tab runs the selection sequence once")]
        public async Task ManualActivation()
        {
            List<string> log = [];
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Selecting, a => log.Add("selecting " + a.SelectingIndex))
                .Add(x => x.Selected, a => log.Add("selected " + a.SelectedIndex)));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Alpha", VisiblePanelText(cut));
            Assert.Empty(log);
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(["selecting 1", "selected 1"], log);

            log.Clear();
            await cut.InvokeAsync(() => cut.Instance.FocusAsync().AsTask());
            cut.FindAll("[role=tab]")[3].Focus();
            cut.FindAll("[role=tab]")[3].Click();
            Assert.Equal(["selecting 3", "selected 3"], log);
            Assert.Equal("Delta", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-214 closing the focused tab restores focus to the replacement, or to the tab strip when none remains")]
        public void Close_RestoresFocus()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true));
            int focus = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "Delete" });
            Assert.Equal("Beta", RovingTab(cut));
            Assert.Equal("Beta", VisiblePanelText(cut));
            Assert.True(JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier) > focus);

            IRenderedComponent<SfTab<object>> solo = RenderDeclared(p => p.Add(x => x.AllowClose, true), ("solo", "Solo", false));
            focus = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            solo.Find("[role=tab]").KeyDown(new KeyboardEventArgs { Key = "Delete" });
            Assert.Empty(solo.FindAll("[role=tab]"));
            Assert.True(JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier) > focus);
        }

        #endregion

        #region localization

        private static readonly Dictionary<string, string> French = new()
        {
            ["Tab_Close"] = "Fermer {0}",
            ["Tab_MoreTabs"] = "Plus d'onglets",
            ["Tab_ScrollPrevious"] = "Défiler vers l'arrière",
            ["Tab_ScrollNext"] = "Défiler vers l'avant",
        };

        [Fact(DisplayName = "U-TBS-110 U-TBS-111 built-in close, scroll and overflow strings are localizable; a missing key falls back to English")]
        public void Strings_AreLocalizable()
        {
            Services.AddSingleton<IStringLocalizer>(new MapLocalizer(French));
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true).Add(x => x.OverflowMode, TabOverflowMode.Scroll));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(300, 48, [100, 100, 100, 100], false));
            Assert.Equal("Fermer Beta", cut.FindAll(".e-tab-close")[1].GetAttribute("aria-label"));
            Assert.Equal("Défiler vers l'arrière", cut.Find(".e-tab-scroll-left").GetAttribute("aria-label"));
            Assert.Equal("Défiler vers l'avant", cut.Find(".e-tab-scroll-right").GetAttribute("aria-label"));
            Assert.Equal("Pin Beta", cut.FindAll(".e-tab-pin")[1].GetAttribute("aria-label"));

            IRenderedComponent<SfTab<object>> popup = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            popup.InvokeAsync(() => popup.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            Assert.Equal("Plus d'onglets", popup.Find(".e-tab-overflow-button").GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBS-322 every built-in action name resolves from SfToolkitResources with an English value")]
        public void Strings_ExistInResources()
        {
            string root = TabRenderingTests.FindRepositoryRoot();
            string folder = Path.Combine(root, "src", "Components", "Navigations", "Tabs");
            string source = string.Join('\n', Directory.GetFiles(folder, "*.razor").Concat(Directory.GetFiles(folder, "*.cs")).Select(File.ReadAllText));
            string[] keys = [.. ResourceKeyPattern().Matches(source).Select(m => m.Groups[1].Value).Distinct()];
            Assert.Equal(9, keys.Length);
            string resx = File.ReadAllText(Path.Combine(root, "src", "Base", "SfToolkitResources.resx"));
            Assert.All(keys, key => Assert.Matches("<data name=\"" + key + "\" xml:space=\"preserve\">\\s*<value>[^<]+</value>", resx));

            // With the default services the labels come from the resource file.
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true));
            Assert.Equal("Close Alpha", cut.FindAll(".e-tab-close")[0].GetAttribute("aria-label"));
            Assert.Equal("Pin Alpha", cut.FindAll(".e-tab-pin")[0].GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBS-323 an RTL locale localizes strings and keeps the RTL layout and key mapping")]
        public void RtlLocale()
        {
            Services.AddSingleton<IStringLocalizer>(new MapLocalizer(new() { ["Tab_Close"] = "إغلاق {0}" }));
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [80, 80, 80, 80], true));
            Assert.Contains("e-tab-rtl", cut.Find("[data-testid=tab-root]").ClassList);
            Assert.Equal("إغلاق Alpha", cut.FindAll(".e-tab-close")[0].GetAttribute("aria-label"));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal("Beta", RovingTab(cut));
        }

        #endregion

        #region styles and themes

        private static string Rule(string css, string selector)
        {
            Match match = Regex.Match(css, "(?m)^" + Regex.Escape(selector) + @"\s*(?:,[^{}]*)?\{(?<body>[^}]*)\}");
            Assert.True(match.Success, "missing CSS rule " + selector);
            return match.Groups["body"].Value;
        }

        [Fact(DisplayName = "U-TBS-120 CssClass is applied to the root element")]
        public void CssClass_OnRoot()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.CssClass, "my-tabs e-dark-mode"));
            var root = cut.Find("[data-testid=tab-root]");
            Assert.Contains("e-tab", root.ClassList);
            Assert.Contains("my-tabs", root.ClassList);
            Assert.Contains("e-dark-mode", root.ClassList);
        }

        [Theory(DisplayName = "U-TBS-122 U-TBS-123 U-TBS-124 header styles: Default indicator under the active tab, Fill active fill, Background active-area background")]
        [InlineData(TabHeaderStyle.Default, "e-tab-style-default", "border-block-end-color: var(--e-tab-indicator-color)")]
        [InlineData(TabHeaderStyle.Fill, "e-tab-style-fill", "background: var(--e-tab-active-fill)")]
        [InlineData(TabHeaderStyle.Background, "e-tab-style-background", "background: var(--e-tab-active-bg)")]
        public void HeaderStyles(TabHeaderStyle style, string rootClass, string declaration)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.HeaderStyle, style));
            Assert.Contains(rootClass, cut.Find("[data-testid=tab-root]").ClassList);
            Assert.Contains("e-tab-active", cut.Find("[role=tab][aria-selected=true]").ClassList);
            Assert.DoesNotContain("e-tab-active", cut.FindAll("[role=tab]")[1].ClassList);
            Assert.Contains(declaration, Rule(TabRenderingTests.TabCss(), "." + rootClass + " .e-tab-active"), StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBS-121 U-TBS-320 I-TBS-004 tab tokens consume SfThemeRoot variables (all declared by the theme payload) and every component variable resolves")]
        public void Theme_TokensResolve()
        {
            string css = TabRenderingTests.TabCss();
            string payload = File.ReadAllText(Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "Base", "SfThemeRoot.Payload.cs"));
            HashSet<string> declared = [.. DeclarationPattern().Matches(css + "\n" + payload).Select(m => m.Groups[1].Value)];
            string[] unresolved = [.. UsagePattern().Matches(css).Select(m => m.Groups[1].Value).Where(v => !declared.Contains(v)).Distinct()];
            Assert.Empty(unresolved);
            string[] themed = [.. ThemedTokenPattern().Matches(Rule(css, ".e-tab")).Select(m => m.Groups[1].Value)];
            Assert.True(themed.Length >= 8, "light tokens must come from SfThemeRoot");
            Assert.Contains("background: var(--e-tab-bg)", Rule(css, ".e-tab"), StringComparison.Ordinal);
        }

        private static double Luminance(string hex)
        {
            double Channel(int offset)
            {
                double c = int.Parse(hex.AsSpan(1 + offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }
            return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
        }

        private static double Contrast(string a, string b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static Dictionary<string, string> Tokens(string block)
        {
            return ColourTokenPattern().Matches(block)
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        }

        [Fact(DisplayName = "U-TBS-321 light and dark themes define every colour token and keep text (4.5:1) and focus/indicator (3:1) contrast")]
        public void Theme_Contrast()
        {
            string css = TabRenderingTests.TabCss();
            Dictionary<string, string> light = Tokens(Rule(css, ".e-tab"));
            Dictionary<string, string> dark = Tokens(Rule(css, ".e-tab.e-dark-mode"));
            Assert.Equal(light.Keys.Order(), dark.Keys.Order());
            foreach (Dictionary<string, string> theme in new[] { light, dark })
            {
                Assert.True(Contrast(theme["--e-tab-fg"], theme["--e-tab-bg"]) >= 4.5);
                Assert.True(Contrast(theme["--e-tab-muted"], theme["--e-tab-bg"]) >= 4.5);
                Assert.True(Contrast(theme["--e-tab-active-fill-text"], theme["--e-tab-active-fill"]) >= 4.5);
                Assert.True(Contrast(theme["--e-tab-fg"], theme["--e-tab-active-bg"]) >= 4.5);
                Assert.True(Contrast(theme["--e-tab-focus-ring"], theme["--e-tab-bg"]) >= 3);
                Assert.True(Contrast(theme["--e-tab-indicator-color"], theme["--e-tab-bg"]) >= 3);
            }
        }

        #endregion

        #region overflow

        [Fact(DisplayName = "U-TBS-244 overflow is re-measured only when the item set or selection changes, not on unrelated re-renders")]
        public void Measure_OnlyOnChange()
        {
            BunitJSModuleInterop module = LooseModule();
            List<TabRecord> items = Records(3);
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items);
            int Measures() => module.Invocations.Count(i => i.Identifier == "measure");
            int baseline = Measures();
            cut.Render(p => p.Add(x => x.AriaLabel, "Records"));
            cut.Render(p => p.Add(x => x.Width, "400px"));
            Assert.Equal(baseline, Measures());
            cut.Render(p => p.Add(x => x.Items, Records(4)));
            Assert.Equal(baseline + 1, Measures());
        }

        [Fact(DisplayName = "U-TBS-244 changing OverflowMode or HeaderStyle at run time re-measures, so the new mode applies without a resize")]
        public void Measure_OnModeOrStyleChange()
        {
            BunitJSModuleInterop module = LooseModule();
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(Records(3));
            int Measures() => module.Invocations.Count(i => i.Identifier == "measure");
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(480, 48, [100, 100, 100], false));
            Assert.Equal("Scroll", cut.Find("[data-testid=tab-root]").GetAttribute("data-overflow-mode"));
            int baseline = Measures();
            cut.Render(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            Assert.Equal(baseline + 1, Measures());
            cut.Render(p => p.Add(x => x.HeaderStyle, TabHeaderStyle.Background));
            Assert.Equal(baseline + 2, Measures());
        }

        [Fact(DisplayName = "U-TBS-245 the active and focused tabs stay reachable: Scroll scrolls the selection into view; Popup never overflows the selected or a focusable tab")]
        public void Overflow_KeepsActiveReachable()
        {
            BunitJSModuleInterop module = LooseModule();
            IRenderedComponent<SfTab<object>> scroll = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Scroll).Add(x => x.Id, "sc"));
            scroll.InvokeAsync(() => scroll.Instance.ApplyMeasurement(300, 48, [100, 100, 100, 100], false));
            scroll.FindAll("[role=tab]")[3].Click();
            string deltaId = scroll.FindAll("[role=tab]")[3].Id!;
            Assert.Contains(module.Invocations, i => i.Identifier == "scrollIntoView" && Equals(i.Arguments[1], deltaId));

            IRenderedComponent<SfTab<object>> popup = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            popup.InvokeAsync(() => popup.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            for (int i = 0; i < 4; i++)
            {
                string roving = RovingTab(popup)!;
                popup.FindAll("[role=tab]").Single(t => t.TextContent.Trim() == roving).KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
                string moved = RovingTab(popup)!;
                Assert.DoesNotContain("e-tab-overflowed", popup.FindAll("[role=tab]").Single(t => t.TextContent.Trim() == moved).ParentElement!.ClassList);
            }
            popup.Find(".e-tab-overflow-button").Click();
            popup.FindAll("[role=menuitem]")[0].Click();
            Assert.DoesNotContain("e-tab-overflowed", popup.Find("[role=tab][aria-selected=true]").ParentElement!.ClassList);
        }

        [Fact(DisplayName = "U-TBS-333 Escape closes the More tabs menu and returns focus to its trigger without a selection")]
        public void Menu_Escape()
        {
            int selecting = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup).Add(x => x.Selecting, _ => selecting++));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            cut.Find(".e-tab-overflow-button").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            int focus = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Empty(cut.FindAll("[role=menu]"));
            Assert.Equal(0, selecting);
            Assert.Equal("Alpha", VisiblePanelText(cut));
            Assert.Equal("false", cut.Find(".e-tab-overflow-button").GetAttribute("aria-expanded"));
            Assert.Equal(focus + 1, JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier));
        }

        [Fact(DisplayName = "U-TBS-334 Up/Down wrap, Home and End move between More tabs items; Tab closes the menu without selecting")]
        public void Menu_Keys()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            cut.Find(".e-tab-overflow-button").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            int count = cut.FindAll("[role=menuitem]").Count;
            Assert.Equal(2, count);
            Assert.Equal(0, cut.Instance.MenuFocusIndex);
            cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
            Assert.Equal(1, cut.Instance.MenuFocusIndex);
            cut.FindAll("[role=menuitem]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal(0, cut.Instance.MenuFocusIndex);
            cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "End" });
            Assert.Equal(1, cut.Instance.MenuFocusIndex);
            cut.FindAll("[role=menuitem]")[1].KeyDown(new KeyboardEventArgs { Key = "Home" });
            Assert.Equal(0, cut.Instance.MenuFocusIndex);
            cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "Tab" });
            Assert.Empty(cut.FindAll("[role=menu]"));
            Assert.Equal("Alpha", VisiblePanelText(cut));
        }

        #endregion

        #region pin and reorder

        [Fact(DisplayName = "U-TBS-250 pointer drag reorders within the pinned group and preserves item identity")]
        public void Drag_PinnedGroup()
        {
            List<TabRecord> items = [new("a", "A", Pin: true), new("b", "B", Pin: true), new("c", "C")];
            TabReorderedEventArgs? reordered = null;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.AllowReorder, true).Add(x => x.SelectedIndex, 1).Add(x => x.Reordered, a => reordered = a));
            string bId = cut.FindAll("[role=tab]")[1].Id!;
            cut.FindAll(".e-tab-item-wrap")[1].DragStart();
            cut.FindAll(".e-tab-item-wrap")[0].DragEnter();
            cut.FindAll(".e-tab-item-wrap")[0].Drop();
            Assert.Equal(["B", "A", "C"], HeaderTexts(cut));
            Assert.Equal(["b", "a", "c"], reordered!.OrderedItemIds);
            Assert.Equal(bId, cut.FindAll("[role=tab]")[0].Id);
            Assert.Equal("B body", VisiblePanelText(cut));
            Assert.Equal(["a", "b", "c"], items.Select(i => i.Key));
        }

        [Fact(DisplayName = "U-TBS-253 keyboard reorder follows visual order in RTL (Alt+Shift+Left moves forward)")]
        public void KeyboardReorder_Rtl()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowReorder, true));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [80, 80, 80, 80], true));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", AltKey = true, ShiftKey = true });
            Assert.Equal(["Alpha", "Gamma", "Beta", "Delta"], HeaderTexts(cut));
            Assert.Equal("Beta", RovingTab(cut));
            cut.FindAll("[role=tab]")[2].KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true, ShiftKey = true });
            Assert.Equal(Headers, HeaderTexts(cut));
        }

        [Fact(DisplayName = "U-TBS-254 a cancelled Reordering leaves order and focus unchanged and raises no Reordered")]
        public void Reorder_Cancelled()
        {
            int reordered = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.AllowReorder, true)
                .Add(x => x.Reordering, a => a.Cancel = true)
                .Add(x => x.Reordered, _ => reordered++));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true, ShiftKey = true });
            Assert.Equal(Headers, HeaderTexts(cut));
            Assert.Equal("Beta", RovingTab(cut));
            Assert.Equal(0, reordered);
        }

        [Fact(DisplayName = "U-TBS-261 U-TBS-265 unpinning restores the item to the unpinned group in its original relative order without mutating caller models")]
        public async Task Unpin_RestoresOrder()
        {
            List<TabRecord> items = [new("a", "A"), new("b", "B"), new("c", "C"), new("d", "D")];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.AllowPin, true));
            await cut.InvokeAsync(() => cut.Instance.PinAsync("c", true).AsTask());
            Assert.Equal(["C", "A", "B", "D"], HeaderTexts(cut));
            await cut.InvokeAsync(() => cut.Instance.PinAsync("c", false).AsTask());
            Assert.Equal(["A", "B", "C", "D"], HeaderTexts(cut));
            Assert.Equal(["a", "b", "c", "d"], items.Select(i => i.Key));
            Assert.All(items, i => Assert.False(i.Pin));
        }

        [Fact(DisplayName = "U-TBS-263 pinned state is announced (aria-pressed, Unpin label) and uses the E923 pin / E924 unpin font glyphs, which draw in the text colour so they stay visible in Forced Colors")]
        public async Task Pinned_Announced()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowPin, true));
            Assert.Contains("e-pin", cut.FindAll(".e-tab-pin")[0].QuerySelector(".e-tab-pin-icon")!.ClassList);
            await cut.InvokeAsync(() => cut.Instance.PinAsync("gamma", true).AsTask());
            var pin = cut.FindAll(".e-tab-pin")[0];
            Assert.Equal("true", pin.GetAttribute("aria-pressed"));
            Assert.Equal("Unpin Gamma", pin.GetAttribute("aria-label"));
            var icon = pin.QuerySelector(".e-tab-pin-icon")!;
            Assert.Contains("e-toolkit-icons", icon.ClassList);
            Assert.Contains("e-unpin", icon.ClassList);
            // The pin button shows the state, so the header has no second pin icon.
            Assert.Empty(cut.FindAll("[role=tab] .e-tab-pinned-marker"));

            // Without a pin button (AllowPin off), the header marker is the only sign of the pinned state.
            cut.Render(p => p.Add(x => x.AllowPin, false));
            Assert.Empty(cut.FindAll(".e-tab-pin"));
            var marker = cut.FindAll("[role=tab]")[0].QuerySelector(".e-tab-pinned-marker")!;
            Assert.Contains("e-pin", marker.ClassList);
            Assert.Equal("true", marker.GetAttribute("aria-hidden"));
            Assert.Single(cut.FindAll("[role=tab] .e-tab-pinned-marker"));
            Assert.DoesNotContain("color:", Rule(TabRenderingTests.TabCss(), ".e-tab-pinned-marker"), StringComparison.Ordinal);

            string payload = File.ReadAllText(Path.Combine(TabRenderingTests.FindRepositoryRoot(), "src", "Base", "SfThemeRoot.Payload.cs"));
            Assert.Contains(".e-toolkit-icons.e-pin::before {\n  content: \"\"\\e923\"\";", payload.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.Contains(".e-toolkit-icons.e-unpin::before {\n  content: \"\"\\e924\"\";", payload.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBS-052 P-TBS-010 the e-tab-disabled class uses the theme's disabled text colour and a not-allowed cursor, never strikethrough or opacity, and GrayText in Forced Colors")]
        public void Disabled_Styling()
        {
            string css = TabRenderingTests.TabCss();
            string rule = Rule(css, ".e-tab-disabled");
            Assert.Contains("cursor: not-allowed", rule, StringComparison.Ordinal);
            Assert.Contains("color: var(--e-tab-disabled-fg)", rule, StringComparison.Ordinal);
            Assert.DoesNotContain("line-through", css, StringComparison.Ordinal);
            Assert.DoesNotContain("opacity", rule, StringComparison.Ordinal);
            Assert.Matches(@"(?s)@media \(forced-colors: active\).*?\.e-tab \.e-tab-item\.e-tab-disabled[^{]*\{[^}]*color: GrayText", css);
        }

        [Fact(DisplayName = "U-TBS-264 a pinned tab stays closable when close and pin are both enabled")]
        public void Pinned_Closable()
        {
            List<TabRecord> items = [new("a", "A", Pin: true), new("b", "B")];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.AllowPin, true).Add(x => x.AllowClose, true));
            var close = cut.Find(".e-tab-action-wrap[data-key=a] .e-tab-close");
            Assert.Equal("Close A", close.GetAttribute("aria-label"));
            close.Click();
            Assert.Equal(["B"], HeaderTexts(cut));
        }

        #endregion

        #region url

        [Fact(DisplayName = "U-TBS-273 an invalid, hidden or disabled URL identity normalizes to the first enabled tab and rewrites the URL")]
        public void Url_Normalizes()
        {
            RecordingNavigationManager navigation = UseNavigation("http://localhost/page#k1");
            List<TabRecord> items = [new("k0", "A"), new("k1", "B", Off: true), new("k2", "C", Shown: false), new("k3", "D")];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
            cut.WaitForAssertion(() => Assert.Equal("A body", VisiblePanelText(cut)));
            Assert.Equal("http://localhost/page#k0", navigation.Uri);

            foreach (string bad in new[] { "#k2", "#missing" })
            {
                navigation.NavigateTo("http://localhost/page" + bad);
                IRenderedComponent<SfTab<TabRecord>> other = RenderBound(items, p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
                Assert.Equal("A body", VisiblePanelText(other));
            }
        }

        [Fact(DisplayName = "U-TBS-274 Replace mode replaces the history entry; Push mode adds one")]
        public void Url_HistoryMode()
        {
            RecordingNavigationManager navigation = UseNavigation();
            IRenderedComponent<SfTab<object>> replace = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
            replace.FindAll("[role=tab]")[1].Click();
            Assert.Equal(("http://localhost/page#beta", true), navigation.History[^1]);
            IRenderedComponent<SfTab<object>> push = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash).Add(x => x.UrlUpdateMode, TabUrlUpdateMode.Push));
            push.FindAll("[role=tab]")[2].Click();
            Assert.Equal(("http://localhost/page#gamma", false), navigation.History[^1]);
        }

        [Fact(DisplayName = "U-TBS-275 the URL carries only the stable ID, never header text or item content")]
        public void Url_OnlyId()
        {
            RecordingNavigationManager navigation = UseNavigation();
            List<TabRecord> items = [new("k0", "Secret A"), new("k1", "Secret B")];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Query).Add(x => x.UrlParameterName, "t"));
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal("http://localhost/page?t=k1", navigation.Uri);
            Assert.DoesNotContain("Secret", navigation.Uri, StringComparison.Ordinal);
            Assert.DoesNotContain("body", navigation.Uri, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBS-276 with URL binding disabled selection leaves the current URL unchanged")]
        public void Url_None()
        {
            RecordingNavigationManager navigation = UseNavigation("http://localhost/page#delta");
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            Assert.Equal("Alpha", VisiblePanelText(cut));
            cut.FindAll("[role=tab]")[2].Click();
            Assert.Empty(navigation.History);
            Assert.Equal("http://localhost/page#delta", navigation.Uri);
        }

        #endregion

        #region persistence

        [Fact(DisplayName = "U-TBS-281 local persistence reads the stable ID from localStorage and restores it")]
        public void Persistence_Local()
        {
            BunitJSModuleInterop module = LooseModule();
            module.Setup<string?>("storageGet", _ => true).SetResult("delta");
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.StatePersistence, TabStatePersistence.Local).Add(x => x.PersistenceKey, "dash"));
            cut.WaitForAssertion(() => Assert.Equal("Delta", VisiblePanelText(cut)));
            var read = module.Invocations.Single(i => i.Identifier == "storageGet");
            Assert.Equal(["local", "sftab:dash"], read.Arguments.Select(a => a?.ToString()));
        }

        [Fact(DisplayName = "U-TBS-282 controlled binding takes precedence over URL and persisted values, which are neither read nor written")]
        public void Controlled_WinsOverUrlAndStorage()
        {
            RecordingNavigationManager navigation = UseNavigation("http://localhost/page#delta");
            BunitJSModuleInterop module = LooseModule();
            module.Setup<string?>("storageGet", _ => true).SetResult("gamma");
            int index = 1;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.UrlBinding, TabUrlBindingMode.Hash)
                .Add(x => x.StatePersistence, TabStatePersistence.Session)
                .Add(x => x.PersistenceKey, "c")
                .Add(x => x.SelectedIndex, index)
                .Add(x => x.SelectedIndexChanged, v => index = v));
            Assert.Equal("Beta", VisiblePanelText(cut));
            cut.FindAll("[role=tab]")[0].Click();
            Assert.Equal(0, index);
            Assert.DoesNotContain(module.Invocations, i => i.Identifier is "storageGet" or "storageSet");
            Assert.Empty(navigation.History);
        }

        [Fact(DisplayName = "U-TBS-283 persisted selection applies after the first render and keeps every DOM ID")]
        public void Persistence_KeepsIds()
        {
            IRenderedComponent<SfTab<object>> plain = RenderDeclared(p => p.Add(x => x.Id, "keep"));
            string[] ids = [.. plain.FindAll("[role=tab], [role=tabpanel]").Select(e => e.Id!)];
            BunitJSModuleInterop module = LooseModule();
            module.Setup<string?>("storageGet", _ => true).SetResult("gamma");
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Id, "keep")
                .Add(x => x.StatePersistence, TabStatePersistence.Session)
                .Add(x => x.PersistenceKey, "ids"));
            cut.WaitForAssertion(() => Assert.Equal("Gamma", VisiblePanelText(cut)));
            Assert.Equal(ids, cut.FindAll("[role=tab], [role=tabpanel]").Select(e => e.Id!));
            Assert.True(module.Invocations.ToList().FindIndex(i => i.Identifier == "init") < module.Invocations.ToList().FindIndex(i => i.Identifier == "storageGet"));
        }

        [Theory(DisplayName = "U-TBS-284 a missing or disabled persisted item normalizes to the first enabled visible item")]
        [InlineData("beta")]
        [InlineData("missing")]
        public void Persistence_Normalizes(string stored)
        {
            BunitJSModuleInterop module = LooseModule();
            module.Setup<string?>("storageGet", _ => true).SetResult(stored);
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.StatePersistence, TabStatePersistence.Session)
                .Add(x => x.PersistenceKey, "n"), Four(0, 1));
            Assert.Single(module.Invocations, i => i.Identifier == "storageGet");
            Assert.Equal("Gamma", VisiblePanelText(cut));
        }

        #endregion
    }
}
