using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>
    /// Templates (step 9, TBC-AC-013), appearance API (step 10), attributes, keyboard, ARIA, RTL and localization (step 11,
    /// TBC-AC-011, TBC-AC-012, TBC-AC-014, TBC-AC-015).
    /// </summary>
    public class BreadcrumbPresentationTests : BreadcrumbTestBase
    {
        private static string[] Texts(IRenderedComponent<SfBreadcrumb> cut)
        {
            return [.. cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li .e-breadcrumb-text").Select(e => e.TextContent)];
        }

        private static IReadOnlyList<IElement> Separators(IRenderedComponent<SfBreadcrumb> cut)
        {
            return cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-separator");
        }

        private static RenderFragment<BreadcrumbItem> Template(string prefix)
        {
            return item => b =>
            {
                b.OpenElement(0, "em");
                b.AddAttribute(1, "class", "tpl");
                b.AddContent(2, prefix + item.Text);
                b.CloseElement();
            };
        }

        #region Templates (step 9)

        [Fact(DisplayName = "U-TBC-101 ItemTemplate receives the BreadcrumbItem context")]
        public void ItemTemplate_Context()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.ItemTemplate, Template(">")).Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.Equal([">Item 0", ">Item 1", ">Item 2"], cut.FindAll("ol:not(.e-breadcrumb-measure) em.tpl").Select(e => e.TextContent));
            Assert.Equal("A", cut.Find("#sf-breadcrumb-1-item-0").TagName);
        }

        [Fact(DisplayName = "U-TBC-102 SeparatorTemplate renders only between items and is a context-free fragment (U-TBC-103)")]
        public void SeparatorTemplate_Between()
        {
            Assert.Equal(typeof(RenderFragment), typeof(SfBreadcrumb).GetProperty(nameof(SfBreadcrumb.SeparatorTemplate))!.PropertyType);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p
                .Add(c => c.OverflowMode, BreadcrumbOverflowMode.None)
                .Add(c => c.SeparatorTemplate, (RenderFragment)(b => b.AddContent(0, "/"))));
            IReadOnlyList<IElement> seps = Separators(cut);
            Assert.Equal(2, seps.Count);
            Assert.All(seps, s => { Assert.Equal("/", s.TextContent); Assert.Equal("true", s.GetAttribute("aria-hidden")); });
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) > li:last-child .e-breadcrumb-separator"));
        }

        [Fact(DisplayName = "U-TBC-104 EmptyTemplate renders for zero items and hides once items exist (U-TBC-105, I-TBC-009)")]
        public void EmptyTemplate_Toggle()
        {
            RenderFragment empty = b => b.AddMarkupContent(0, "<p class=\"none\">Nothing</p>");
            IRenderedComponent<SfBreadcrumb> cut = RenderData([], p => p.Add(c => c.EmptyTemplate, empty));
            Assert.Single(cut.FindAll("p.none"));
            cut.Render(p => p.Add(c => c.DataSource, Items(2)));
            Assert.Empty(cut.FindAll("p.none"));
            Assert.Equal(2, Texts(cut).Length);
            cut.Render(p => p.Add(c => c.DataSource, Array.Empty<BreadcrumbItem>()));
            Assert.Single(cut.FindAll("p.none"));
        }

        [Fact(DisplayName = "U-TBC-106 ItemTemplate and SeparatorTemplate refresh reconcile in place (U-TBC-107, I-TBC-009)")]
        public void Templates_Refresh()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p
                .Add(c => c.OverflowMode, BreadcrumbOverflowMode.None)
                .Add(c => c.ItemTemplate, Template("a:"))
                .Add(c => c.SeparatorTemplate, (RenderFragment)(b => b.AddContent(0, ">"))));
            cut.Render(p => p.Add(c => c.ItemTemplate, Template("b:")).Add(c => c.SeparatorTemplate, (RenderFragment)(b => b.AddContent(0, "|"))));
            Assert.Equal(["b:Item 0", "b:Item 1", "b:Item 2"], cut.FindAll("ol:not(.e-breadcrumb-measure) em.tpl").Select(e => e.TextContent));
            Assert.All(Separators(cut), s => Assert.Equal("|", s.TextContent));
        }

        [Fact(DisplayName = "U-TBC-108 a template exception remains the host's exception and leaves no partial state")]
        public void Template_Throws()
        {
            RenderFragment<BreadcrumbItem> bad = _ => _ => throw new InvalidOperationException("template");
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => RenderData(Items(2), p => p.Add(c => c.ItemTemplate, bad)));
            Assert.Equal("template", ex.Message);
            IRenderedComponent<SfBreadcrumb> fresh = RenderData(Items(2), p => p.Add(c => c.Id, "fresh"));
            Assert.Equal(2, Texts(fresh).Length);
        }

        [Fact(DisplayName = "U-TBC-109 MarkupString in a template stays consumer-owned; Unicode text is unchanged (U-TBC-110)")]
        public void Template_MarkupAndUnicode()
        {
            RenderFragment<BreadcrumbItem> markup = item => b => b.AddContent(0, new MarkupString("<b class=\"raw\">" + item.Text + "</b>"));
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "مرحبا 日本 🚀" }], p => p.Add(c => c.ItemTemplate, markup));
            Assert.Equal("مرحبا 日本 🚀", cut.Find("ol:not(.e-breadcrumb-measure) b.raw").TextContent);
        }

        [Fact(DisplayName = "U-TBC-166 declarative ChildContent wins over ItemTemplate, which wins over DisplayMode")]
        public void TemplatePrecedence()
        {
            RenderFragment children = b =>
            {
                b.OpenComponent<SfBreadcrumbItem>(0);
                b.AddAttribute(1, nameof(SfBreadcrumbItem.Text), "A");
                b.AddAttribute(2, nameof(SfBreadcrumbItem.IconCss), "e-icons e-home");
                b.AddAttribute(3, nameof(SfBreadcrumbItem.ChildContent), (RenderFragment)(c => c.AddMarkupContent(0, "<i class=\"own\">Own</i>")));
                b.CloseComponent();
                b.OpenComponent<SfBreadcrumbItem>(4);
                b.AddAttribute(5, nameof(SfBreadcrumbItem.Text), "B");
                b.AddAttribute(6, nameof(SfBreadcrumbItem.IconCss), "e-icons e-folder");
                b.CloseComponent();
            };
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p
                .Add(c => c.ItemTemplate, Template("t:"))
                .Add(c => c.DisplayMode, BreadcrumbDisplayMode.IconOnly)
                .Add(c => c.Appearance, BreadcrumbAppearance.Outline)
                .AddChildContent(children));
            cut.WaitForAssertion(() => Assert.Equal("Own", cut.Find("ol:not(.e-breadcrumb-measure) i.own").TextContent));
            Assert.Equal("t:B", cut.Find("ol:not(.e-breadcrumb-measure) em.tpl").TextContent);
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-icon"));
            Assert.Contains("e-breadcrumb-appearance-outline", cut.Find("nav").ClassName);
            Assert.Contains("e-breadcrumb-display-icon-only", cut.Find("nav").ClassName);
        }

        #endregion

        #region Appearance (step 10)

        [Fact(DisplayName = "U-TBC-161 default appearance and link decoration render Ghost and no decoration")]
        public void Appearance_Defaults()
        {
            string cls = RenderData(Items(2)).Find("nav").ClassName!;
            Assert.Contains("e-breadcrumb-appearance-ghost", cls);
            Assert.Contains("e-breadcrumb-link-decoration-none", cls);
            Assert.Contains("e-breadcrumb-theme-default", cls);
            Assert.Contains("e-breadcrumb-size-medium", cls);
            Assert.Contains("e-breadcrumb-display-icon-and-text", cls);
        }

        [Theory(DisplayName = "U-TBC-176 supported appearances and invalid fallback render their class")]
        [InlineData(BreadcrumbAppearance.Solid, "solid")]
        [InlineData(BreadcrumbAppearance.Outline, "outline")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost")]
        [InlineData((BreadcrumbAppearance)77, "ghost")]
        public void Appearance_Values(BreadcrumbAppearance value, string token)
        {
            Assert.Contains("e-breadcrumb-appearance-" + token, RenderData(Items(2), p => p.Add(c => c.Appearance, value)).Find("nav").ClassName);
        }

        [Theory(DisplayName = "U-TBC-174 link decoration values render independently from appearance")]
        [InlineData(BreadcrumbLinkDecoration.None, "none")]
        [InlineData(BreadcrumbLinkDecoration.Underline, "underline")]
        [InlineData(BreadcrumbLinkDecoration.UnderlineOnHover, "underline-on-hover")]
        public void LinkDecoration_Values(BreadcrumbLinkDecoration value, string token)
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p.Add(c => c.LinkDecoration, value));
            Assert.Contains("e-breadcrumb-link-decoration-" + token, cut.Find("nav").ClassName);
            Assert.Single(cut.FindAll("ol:not(.e-breadcrumb-measure) a.e-breadcrumb-link"));
        }

        [Fact(DisplayName = "U-TBC-177 custom item content is marked for consumer-owned surface styling")]
        public void Template_OwnsSurface()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p
                .Add(c => c.Appearance, BreadcrumbAppearance.Solid)
                .Add(c => c.ItemTemplate, Template(">")));
            Assert.Contains("e-breadcrumb-custom-content", cut.Find("#sf-breadcrumb-1-item-0").ClassName);
        }

        [Theory(DisplayName = "U-TBC-163 every ThemeColor value renders its class")]
        [InlineData(BreadcrumbThemeColor.Default, "default")]
        [InlineData(BreadcrumbThemeColor.Primary, "primary")]
        [InlineData(BreadcrumbThemeColor.Success, "success")]
        [InlineData(BreadcrumbThemeColor.Warning, "warning")]
        [InlineData(BreadcrumbThemeColor.Danger, "danger")]
        [InlineData((BreadcrumbThemeColor)77, "primary")]
        public void ThemeColor_Values(BreadcrumbThemeColor value, string token)
        {
            Assert.Contains("e-breadcrumb-theme-" + token, RenderData(Items(2), p => p.Add(c => c.ThemeColor, value)).Find("nav").ClassName);
        }

        [Fact(DisplayName = "U-TBC-190 Default theme color preserves existing enum numeric values")]
        public void ThemeColor_NumericValuesRemainStable()
        {
            Assert.Equal(0, (int)BreadcrumbThemeColor.Primary);
            Assert.Equal(1, (int)BreadcrumbThemeColor.Success);
            Assert.Equal(2, (int)BreadcrumbThemeColor.Warning);
            Assert.Equal(3, (int)BreadcrumbThemeColor.Danger);
            Assert.Equal(4, (int)BreadcrumbThemeColor.Default);
        }

        [Theory(DisplayName = "U-TBC-164 every Size value renders its class")]
        [InlineData(BreadcrumbSize.Small, "small")]
        [InlineData(BreadcrumbSize.Medium, "medium")]
        [InlineData(BreadcrumbSize.Large, "large")]
        [InlineData(BreadcrumbSize.ExtraLarge, "extra-large")]
        [InlineData((BreadcrumbSize)77, "medium")]
        public void Size_Values(BreadcrumbSize value, string token)
        {
            Assert.Contains("e-breadcrumb-size-" + token, RenderData(Items(2), p => p.Add(c => c.Size, value)).Find("nav").ClassName);
        }

        [Fact(DisplayName = "U-TBC-165 IconAndText, TextOnly and IconOnly content; IconOnly keeps text and falls back without an icon")]
        public void DisplayModes()
        {
            List<BreadcrumbItem> items = [new() { Text = "Home", IconCss = "e-icons e-home", Url = "/" }, new() { Text = "Plain" }];
            IRenderedComponent<SfBreadcrumb> both = RenderData(items);
            Assert.Single(both.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-icon"));
            Assert.Contains("e-icon-item", both.Find("ol:not(.e-breadcrumb-measure) > li").ClassName);

            IRenderedComponent<SfBreadcrumb> text = RenderData(items, p => p.Add(c => c.DisplayMode, BreadcrumbDisplayMode.TextOnly).Add(c => c.Id, "t"));
            Assert.Empty(text.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-icon"));
            Assert.Equal(["Home", "Plain"], Texts(text));

            IRenderedComponent<SfBreadcrumb> icon = RenderData(items, p => p.Add(c => c.DisplayMode, BreadcrumbDisplayMode.IconOnly).Add(c => c.Id, "i"));
            IReadOnlyList<IElement> spans = icon.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-text");
            Assert.Contains("e-breadcrumb-text-hidden", spans[0].ClassName);
            Assert.Equal("Home", spans[0].TextContent);
            Assert.DoesNotContain("e-breadcrumb-text-hidden", spans[1].ClassName);
        }

        [Fact(DisplayName = "U-TBC-086 an IconOnly crumb keeps its text as the accessible name without aria-label (SR-TBC-013)")]
        public void IconOnly_Name()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new() { Text = "Home", IconCss = "e-icons e-home", Url = "/" }, new() { Text = "Here" }],
                p => p.Add(c => c.DisplayMode, BreadcrumbDisplayMode.IconOnly));
            IElement link = cut.Find("ol:not(.e-breadcrumb-measure) a");
            Assert.Null(link.GetAttribute("aria-label"));
            Assert.Equal("Home", link.TextContent);
            Assert.Equal("true", link.QuerySelector(".e-breadcrumb-icon")!.GetAttribute("aria-hidden"));
        }

        #endregion

        #region Attributes and CSS (step 10)

        [Fact(DisplayName = "U-TBC-111 CssClass and an item CssClass compose with the built-in classes (U-TBC-112, U-TBC-120)")]
        public void CssClasses()
        {
            RenderFragment children = b =>
            {
                b.OpenComponent<SfBreadcrumbItem>(0);
                b.AddAttribute(1, nameof(SfBreadcrumbItem.Text), "A");
                b.AddAttribute(2, nameof(SfBreadcrumbItem.CssClass), " mine ");
                b.CloseComponent();
            };
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.Add(c => c.CssClass, " custom ").AddChildContent(children));
            Assert.Equal("e-breadcrumb e-breadcrumb-appearance-ghost e-breadcrumb-link-decoration-none e-breadcrumb-theme-default e-breadcrumb-size-medium e-breadcrumb-display-icon-and-text e-breadcrumb-mode-none custom", cut.Find("nav").ClassName);
            cut.WaitForAssertion(() => Assert.Equal("e-breadcrumb-item e-active mine", cut.Find("ol:not(.e-breadcrumb-measure) > li").ClassName));
        }

        [Fact(DisplayName = "U-TBC-113 root attributes reach nav; aria-label cannot be overridden (U-TBC-115, U-TBC-123)")]
        public void RootAttributes()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p
                .Add(c => c.AriaLabel, "Docs path")
                .Add(c => c.HtmlAttributes, new Dictionary<string, object> { ["data-x"] = "1", ["aria-label"] = "hack", ["title"] = "t" }));
            IElement nav = cut.Find("nav");
            Assert.Equal("1", nav.GetAttribute("data-x"));
            Assert.Equal("t", nav.GetAttribute("title"));
            Assert.Equal("Docs path", nav.GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBC-114 item attributes reach the li; aria-current cannot be overridden (U-TBC-116)")]
        public void ItemAttributes()
        {
            RenderFragment children = b =>
            {
                b.OpenComponent<SfBreadcrumbItem>(0);
                b.AddAttribute(1, nameof(SfBreadcrumbItem.Text), "A");
                b.AddAttribute(2, nameof(SfBreadcrumbItem.Url), "/a");
                b.AddAttribute(3, nameof(SfBreadcrumbItem.HtmlAttributes), new Dictionary<string, object> { ["data-crumb"] = "a" });
                b.CloseComponent();
                b.OpenComponent<SfBreadcrumbItem>(4);
                b.AddAttribute(5, nameof(SfBreadcrumbItem.Text), "B");
                b.AddAttribute(6, nameof(SfBreadcrumbItem.HtmlAttributes), new Dictionary<string, object> { ["aria-current"] = "false" });
                b.CloseComponent();
            };
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.AddChildContent(children));
            cut.WaitForAssertion(() => Assert.Equal("a", cut.Find("ol:not(.e-breadcrumb-measure) > li").GetAttribute("data-crumb")));
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) [aria-current=false]").Where(e => e.TagName != "LI"));
        }

        [Fact(DisplayName = "U-TBC-117 disabled items carry aria-disabled; root Disabled adds e-disabled (U-TBC-118, U-TBC-127)")]
        public void DisabledState()
        {
            List<BreadcrumbItem> items = Items(3);
            items[0].Disabled = true;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items);
            IElement disabled = cut.Find("#sf-breadcrumb-1-item-0");
            Assert.Equal("true", disabled.GetAttribute("aria-disabled"));
            Assert.NotEqual("A", disabled.TagName);
            Assert.NotEqual("BUTTON", disabled.TagName);
            Assert.DoesNotContain("e-disabled", cut.Find("nav").ClassName);
            cut.Render(p => p.Add(c => c.Disabled, true));
            Assert.Contains("e-disabled", cut.Find("nav").ClassName);
        }

        [Fact(DisplayName = "U-TBC-181 an active disabled item remains current but has no activation semantics")]
        public async Task ActiveDisabledItem_RemainsCurrentAndInert()
        {
            List<BreadcrumbItem> items = Items(3);
            items[1].Disabled = true;
            int clickCount = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items, p => p
                .Add(c => c.ActiveItem, "/level1")
                .Add(c => c.EnableNavigation, false)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => clickCount++));

            IElement disabledActive = cut.Find("#sf-breadcrumb-1-item-1");

            Assert.Equal("span", disabledActive.TagName, ignoreCase: true);
            Assert.Equal("page", disabledActive.GetAttribute("aria-current"));
            Assert.Equal("true", disabledActive.GetAttribute("aria-disabled"));
            Assert.Contains("e-active", disabledActive.ParentElement!.ClassName);
            Assert.Contains("e-disabled", disabledActive.ParentElement.ClassName);

            await Assert.ThrowsAsync<MissingEventHandlerException>(() => disabledActive.ClickAsync(new MouseEventArgs()));

            Assert.Equal(0, clickCount);
        }

        [Fact(DisplayName = "U-TBC-119 an icon renders before the text inside the same crumb element")]
        public void IconAlignment()
        {
            IElement link = RenderData([new() { Text = "Home", IconCss = "e-icons e-home", Url = "/" }, new() { Text = "x" }]).Find("#sf-breadcrumb-1-item-0");
            Assert.Equal(["e-breadcrumb-icon", "e-breadcrumb-text"], link.Children.Select(c => c.ClassList[0]));
        }

        #endregion

        #region ARIA and keyboard (step 11)

        [Fact(DisplayName = "U-TBC-121 nav is the landmark with an ordered list of li items (U-TBC-124, U-TBC-125)")]
        public void Landmark()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
            IElement nav = cut.Find("nav");
            Assert.Null(nav.GetAttribute("role"));
            IElement ol = nav.QuerySelector(":scope > ol.e-breadcrumb-list")!;
            Assert.Equal(3, ol.Children.Count(c => c.TagName == "LI"));
            Assert.Single(cut.FindAll("ol:not(.e-breadcrumb-measure) [aria-current=page]"));
        }

        [Theory(DisplayName = "U-TBC-122 null, empty or whitespace AriaLabel uses the localized or invariant label (U-TBC-087)")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AriaLabel_Fallback(string? label)
        {
            Assert.Equal("Breadcrumb", RenderData(Items(2), p => p.Add(c => c.AriaLabel, label)).Find("nav").GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBC-126 separators are aria-hidden and hold no focusable content")]
        public void Separators_Hidden()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(4), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.All(Separators(cut), s =>
            {
                Assert.Equal("true", s.GetAttribute("aria-hidden"));
                Assert.Empty(s.QuerySelectorAll("a, button, [tabindex]"));
            });
        }

        [Fact(DisplayName = "U-TBC-129 enabled ancestors are links, app-handled ancestors buttons (U-TBC-130)")]
        public void Roles()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.Equal(2, cut.FindAll("ol:not(.e-breadcrumb-measure) a[href]").Count);
            cut.Render(p => p.Add(c => c.EnableNavigation, false));
            Assert.Equal(2, cut.FindAll("ol:not(.e-breadcrumb-measure) button[type=button].e-breadcrumb-button").Count);
        }

        [Fact(DisplayName = "U-TBC-055 the tab sequence holds enabled ancestors and the trigger only (U-TBC-056, U-TBC-057, U-TBC-058, U-TBC-059)")]
        public void TabSequence()
        {
            List<BreadcrumbItem> items = Items(6);
            items[4].Disabled = true;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items, p => p.Add(c => c.MaxItems, 3).Add(c => c.OverflowMode, BreadcrumbOverflowMode.Menu));
            string[] focusable = [.. cut.FindAll("ol:not(.e-breadcrumb-measure) a, ol:not(.e-breadcrumb-measure) button:not([tabindex='-1'])").Select(e => e.Id ?? string.Empty)];
            // Menu with MaxItems 3 shows first, the control and the last two; item 4 is disabled and item 5 is active.
            Assert.Equal(["sf-breadcrumb-1-item-0", "sf-breadcrumb-1-overflow"], focusable);
        }

        [Fact(DisplayName = "U-TBC-051 Enter and Space on native elements activate through click; Space does not activate a link (U-TBC-053, U-TBC-054)")]
        public void NativeKeyboard()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            IElement link = cut.Find("#sf-breadcrumb-1-item-0");
            Assert.Equal("A", link.TagName);
            Assert.NotNull(link.GetAttribute("href"));
            Assert.Null(link.GetAttribute("onkeydown"));
            cut.Render(p => p.Add(c => c.EnableNavigation, false));
            Assert.Equal("button", cut.Find("#sf-breadcrumb-1-item-0").GetAttribute("type"));
        }

        [Fact(DisplayName = "U-TBC-060 FocusAsync calls focusFirst on the root once interactive")]
        public async Task FocusAsync_Interop()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
            cut.WaitForAssertion(() => Assert.Contains(Module.Invocations, i => i.Identifier == "init"));
            await cut.InvokeAsync(() => cut.Instance.FocusAsync().AsTask());
            Assert.Single(Module.Invocations, i => i.Identifier == "focusFirst");
        }

        #endregion

        #region RTL and localization (step 11)

        [Fact(DisplayName = "U-TBC-131 EnableRtl null inherits; true forces rtl; false forces ltr (U-TBC-132, U-TBC-133, U-TBC-134)")]
        public void Direction()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2));
            Assert.Null(cut.Find("nav").GetAttribute("dir"));
            cut.Render(p => p.Add(c => c.EnableRtl, true));
            Assert.Equal("rtl", cut.Find("nav").GetAttribute("dir"));
            cut.Render(p => p.Add(c => c.EnableRtl, false));
            Assert.Equal("ltr", cut.Find("nav").GetAttribute("dir"));
            cut.Render(p => p.Add(c => c.EnableRtl, (bool?)null));
            Assert.Null(cut.Find("nav").GetAttribute("dir"));
        }

        [Fact(DisplayName = "U-TBC-135 RTL keeps source order; the separator and spacing flip through logical CSS (I-TBC-006)")]
        public void Rtl_Order()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.EnableRtl, true));
            Assert.Equal(["Item 0", "Item 1", "Item 2"], Texts(cut));
            string css = File.ReadAllText(Path.Combine(RepoRoot(), "src/Components/Navigations/Breadcrumb/SfBreadcrumb.razor.css"));
            Assert.Contains(":dir(rtl)", css, StringComparison.Ordinal);
            Assert.Contains("inline", css, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBC-136 localized labels come from Toolkit resources; consumer Text is not translated (U-TBC-138, U-TBC-140, I-TBC-007)")]
        public void Localized()
        {
            Services.AddSingleton<IStringLocalizer>(new FakeLocalizer(new Dictionary<string, string>
            {
                [BreadcrumbResources.LabelKey] = "مسار التنقل",
                [BreadcrumbResources.ShowMoreKey] = "إظهار المزيد",
            }));
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new() { Text = "Home" }, new() { Text = "a" }, new() { Text = "b" }, new() { Text = "Show more" }], p => p.Add(c => c.MaxItems, 2).Add(c => c.OverflowMode, BreadcrumbOverflowMode.Collapsed));
            Assert.Equal("مسار التنقل", cut.Find("nav").GetAttribute("aria-label"));
            Assert.Equal("إظهار المزيد", cut.Find("#sf-breadcrumb-1-overflow").GetAttribute("aria-label"));
            Assert.Equal(["Home", "Show more"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-137 a missing resource uses the invariant label; template markup is not rewritten (U-TBC-139)")]
        public void Localized_Missing()
        {
            Services.AddSingleton<IStringLocalizer>(new FakeLocalizer([]));
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p.Add(c => c.ItemTemplate, Template("Breadcrumb:")));
            Assert.Equal("Breadcrumb", cut.Find("nav").GetAttribute("aria-label"));
            Assert.Equal("Breadcrumb:Item 0", cut.Find("ol:not(.e-breadcrumb-measure) em.tpl").TextContent);
        }

        private static string RepoRoot()
        {
            string? dir = AppContext.BaseDirectory;
            while (dir is not null && !File.Exists(Path.Combine(dir, "src", "Syncfusion.Blazor.Toolkit.csproj")))
            {
                dir = Path.GetDirectoryName(dir);
            }
            return dir ?? throw new InvalidOperationException("Repository root not found.");
        }

        private sealed class FakeLocalizer(Dictionary<string, string> values) : IStringLocalizer
        {
            public LocalizedString this[string name] => values.TryGetValue(name, out string? v) ? new LocalizedString(name, v) : new LocalizedString(name, name, resourceNotFound: true);

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => values.Select(kv => new LocalizedString(kv.Key, kv.Value));
        }

        #endregion
    }
}
