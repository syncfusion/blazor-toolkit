using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>Markup, sources, identity and refresh (step 5) and active item (step 6, TBC-AC-003, TBC-AC-004).</summary>
    public class BreadcrumbRenderingTests : BreadcrumbTestBase
    {
        private static string[] Texts(IRenderedComponent<SfBreadcrumb> cut)
        {
            return [.. cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) .e-breadcrumb-text").Select(e => e.TextContent)];
        }

        private static IReadOnlyList<IElement> Lis(IRenderedComponent<SfBreadcrumb> cut)
        {
            return cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li");
        }

        [Fact(DisplayName = "U-TBC-001 zero items render an empty labeled nav")]
        public void Empty_RendersLabeledNav()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb();
            IElement nav = cut.Find("nav.e-breadcrumb");
            Assert.Equal("Breadcrumb", nav.GetAttribute("aria-label"));
            Assert.Null(nav.GetAttribute("role"));
            Assert.Empty(cut.FindAll("ol"));
        }

        [Fact(DisplayName = "U-TBC-002 EmptyTemplate renders instead of an item list")]
        public void EmptyTemplate_Renders()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.Add(c => c.EmptyTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<p class=\"none\">No path</p>"))));
            Assert.Equal("No path", cut.Find("p.none").TextContent);
            Assert.Empty(cut.FindAll("ol"));
        }

        [Fact(DisplayName = "U-TBC-003 three declarative items render in declaration order")]
        public void Declarative_Order()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.AddChildContent(Declarative(("Home", "/"), ("Docs", "/docs"), ("API", null))));
            Assert.Equal(["Home", "Docs", "API"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-004 a single item renders without a separator")]
        public void SingleItem_NoSeparator()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(1));
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-separator"));
        }

        [Fact(DisplayName = "U-TBC-005 a three-item trail renders exactly two aria-hidden separators")]
        public void ThreeItems_TwoSeparators()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
            IReadOnlyList<IElement> separators = cut.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-separator");
            Assert.Equal(2, separators.Count);
            Assert.All(separators, s => Assert.Equal("true", s.GetAttribute("aria-hidden")));
            Assert.All(separators, s => Assert.Equal("LI", s.ParentElement!.TagName));
        }

        [Fact(DisplayName = "U-TBC-006 Text is rendered as encoded text")]
        public void Text_IsEncoded()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "<b>x</b>" }]);
            Assert.Empty(cut.FindAll("b"));
            Assert.Equal("<b>x</b>", cut.Find(".e-breadcrumb-text").TextContent);
        }

        [Fact(DisplayName = "U-TBC-007 IconCss renders an aria-hidden icon beside Text")]
        public void Icon_RendersBesideText()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "Home", IconCss = "e-icons e-home" }]);
            IElement icon = cut.Find(".e-breadcrumb-icon");
            Assert.Contains("e-home", icon.ClassName);
            Assert.Equal("true", icon.GetAttribute("aria-hidden"));
            Assert.Contains("e-icon-item", Lis(cut)[0].ClassName);
        }

        [Fact(DisplayName = "U-TBC-008 icon-only items get no synthesized label")]
        public void IconOnlyItem_NoLabel()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { IconCss = "e-home", Url = "/" }, new BreadcrumbItem { Text = "Now" }]);
            IElement link = cut.Find("a");
            Assert.Null(link.GetAttribute("aria-label"));
            Assert.Empty(link.QuerySelectorAll(".e-breadcrumb-text"));
        }

        [Fact(DisplayName = "U-TBC-009 a navigable Url renders an anchor")]
        public void Url_RendersAnchor()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2));
            Assert.Equal("/level0", cut.Find("li a").GetAttribute("href"));
        }

        [Fact(DisplayName = "U-TBC-010 a Urlless ancestor renders a non-link element")]
        public void NoUrl_RendersSpan()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "A" }, new BreadcrumbItem { Text = "B" }]);
            Assert.Empty(cut.FindAll("a"));
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) button"));
        }

        [Fact(DisplayName = "U-TBC-011 DataSource renders one li per item")]
        public void DataSource_OneLiPerItem()
        {
            Assert.Equal(4, Lis(RenderData(Items(4), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None))).Count);
        }

        [Fact(DisplayName = "U-TBC-012 relative and absolute Url values are preserved (U-TBC-013)")]
        public void Urls_Preserved()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "a", Url = "docs/x" }, new BreadcrumbItem { Text = "b", Url = "https://example.com/y" }, new BreadcrumbItem { Text = "c" }]);
            Assert.Equal(["docs/x", "https://example.com/y"], cut.FindAll("a").Select(a => a.GetAttribute("href")));
        }

        [Fact(DisplayName = "U-TBC-014 DataSource replacement removes stale items; in-place mutation shows after a parent render")]
        public void DataSource_Replacement()
        {
            List<BreadcrumbItem> items = Items(3);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items);
            cut.Render(p => p.Add(c => c.DataSource, Items(2)));
            Assert.Equal(["Item 0", "Item 1"], Texts(cut));

            List<BreadcrumbItem> mutable = Items(2);
            cut.Render(p => p.Add(c => c.DataSource, mutable));
            mutable.Add(new BreadcrumbItem { Text = "Added" });
            Assert.Equal(2, Texts(cut).Length);
            cut.Render(p => p.Add(c => c.DataSource, mutable));
            Assert.Equal("Added", Texts(cut)[^1]);
        }

        [Fact(DisplayName = "U-TBC-015 an empty DataSource overrides non-empty ChildContent (U-TBC-017)")]
        public void EmptyDataSource_Wins()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.Add(c => c.DataSource, Array.Empty<BreadcrumbItem>()).AddChildContent(Declarative(("Home", "/"))));
            Assert.Empty(Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-016 a null DataSource enables declarative ChildContent")]
        public void NullDataSource_UsesChildren()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.Add(c => c.DataSource, null).AddChildContent(Declarative(("Home", "/"))));
            Assert.Equal(["Home"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-018 null DataSource items are ignored")]
        public void NullItems_Ignored()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "a" }, null!, new BreadcrumbItem { Text = "b" }]);
            Assert.Equal(["a", "b"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-019 duplicate Url values remain separate items; duplicate keys do not throw (U-TBC-020)")]
        public void Duplicates_DoNotThrow()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(
            [
                new BreadcrumbItem { Text = "a", Url = "/x", ItemKey = 1 },
                new BreadcrumbItem { Text = "b", Url = "/x", ItemKey = 1 },
                new BreadcrumbItem { Text = "c", ItemKey = 1 },
            ], p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.Equal(["a", "b", "c"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-021 ItemKey preserves element identity across a reorder (U-TBC-025)")]
        public void ItemKey_PreservesIdentity()
        {
            BreadcrumbItem a = new() { Text = "a", ItemKey = "a" };
            BreadcrumbItem b = new() { Text = "b", ItemKey = "b" };
            BreadcrumbItem c = new() { Text = "c", ItemKey = "c" };
            IRenderedComponent<SfBreadcrumb> cut = RenderData([a, b, c], p => p.Add(x => x.OverflowMode, BreadcrumbOverflowMode.None));
            cut.Render(p => p.Add(x => x.DataSource, new[] { b, a, c }));
            // bUnit re-parses markup per query, so DOM node identity is checked in Playwright; here the keyed reorder renders.
            Assert.Equal(["b", "a", "c"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-023 unkeyed items fall back to position order after a refresh")]
        public void SequenceFallback()
        {
            List<BreadcrumbItem> data = Items(3);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(data, p => p.Add(x => x.OverflowMode, BreadcrumbOverflowMode.None));
            cut.Render(p => p.Add(x => x.DataSource, new[] { data[2], data[0], data[1] }));
            Assert.Equal(["Item 2", "Item 0", "Item 1"], Texts(cut));
            Assert.Equal("Item 1", cut.Find("[aria-current=page]").TextContent);
        }

        [Fact(DisplayName = "U-TBC-024 inserting a keyed item keeps the other keyed items in place")]
        public void Insert_KeepsKeyed()
        {
            BreadcrumbItem a = new() { Text = "a", ItemKey = "a" };
            BreadcrumbItem c = new() { Text = "c", ItemKey = "c" };
            IRenderedComponent<SfBreadcrumb> cut = RenderData([a, c], p => p.Add(x => x.OverflowMode, BreadcrumbOverflowMode.None));
            cut.Render(p => p.Add(x => x.DataSource, new[] { a, new BreadcrumbItem { Text = "b", ItemKey = "b" }, c }));
            Assert.Equal(["a", "b", "c"], Texts(cut));
            Assert.Equal(3, Lis(cut).Count);
        }

        [Fact(DisplayName = "U-TBC-143 a member change in the same DataSource instance rebuilds after a parent render")]
        public void Snapshot_DetectsMemberChange()
        {
            List<BreadcrumbItem> data = Items(2);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(data);
            data[1].Text = "Changed";
            Assert.Equal("Item 1", Texts(cut)[1]);
            cut.Render(p => p.Add(x => x.DataSource, data));
            Assert.Equal("Changed", Texts(cut)[1]);
        }

        [Fact(DisplayName = "U-TBC-144 declarative child parameter changes rebuild on the next render")]
        public void Declarative_RebuildOnce()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.AddChildContent(Declarative(("A", "/a"), ("B", null))));
            cut.Render(p => p.AddChildContent(Declarative(("A", "/a"), ("B2", null))));
            cut.WaitForAssertion(() => Assert.Equal(["A", "B2"], Texts(cut)));
            Assert.Equal(2, Lis(cut).Count);
        }

        [Fact(DisplayName = "U-TBC-022 Id is applied to the item element")]
        public void Id_OnItem()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new BreadcrumbItem { Text = "a", Id = "crumb-a" }]);
            Assert.Equal("LI", cut.Find("ol:not(.e-breadcrumb-measure) #crumb-a").TagName);
        }

        [Fact(DisplayName = "U-TBC-026 removing a declarative item unregisters it; adding registers once (U-TBC-027)")]
        public void Declarative_AddRemove()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.AddChildContent(Declarative(("A", "/a"), ("B", "/b"), ("C", null))));
            cut.Render(p => p.AddChildContent(Declarative(("A", "/a"), ("C", null))));
            cut.WaitForAssertion(() => Assert.Equal(["A", "C"], Texts(cut)));
            cut.Render(p => p.AddChildContent(Declarative(("A", "/a"), ("C", "/c"), ("D", null))));
            cut.WaitForAssertion(() => Assert.Equal(["A", "C", "D"], Texts(cut)));
        }

        [Fact(DisplayName = "U-TBC-028 Text, Url and Disabled refresh update the matching item (U-TBC-029, U-TBC-030)")]
        public void Declarative_Refresh()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.AddChildContent(Declarative(("A", "/a"), ("B", null))));
            cut.Render(p => p.AddChildContent(Declarative(("A2", "/a2"), ("B", null))));
            cut.WaitForAssertion(() =>
            {
                Assert.Equal("A2", Texts(cut)[0]);
                Assert.Equal("/a2", cut.Find("a").GetAttribute("href"));
            });

            List<BreadcrumbItem> data = Items(2);
            cut.Render(p => p.Add(c => c.DataSource, data));
            data[0].Disabled = true;
            cut.Render(p => p.Add(c => c.DataSource, data));
            Assert.Equal("true", cut.Find("ol:not(.e-breadcrumb-measure) li .e-disabled").GetAttribute("aria-disabled"));
        }

        [Fact(DisplayName = "U-TBC-031 the last item is active by default and exposes aria-current=page (U-TBC-032)")]
        public void Active_DefaultLast()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            IElement current = cut.Find("[aria-current=page]");
            Assert.Equal("Item 2", current.TextContent);
            Assert.Equal("SPAN", current.TagName);
            Assert.Contains("e-active", Lis(cut)[2].ClassName);
        }

        [Fact(DisplayName = "U-TBC-033 ActiveItem matches Url first, then key (U-TBC-034, U-TBC-035)")]
        public void Active_UrlThenKey()
        {
            List<BreadcrumbItem> items =
            [
                new BreadcrumbItem { Text = "a", Url = "/a", ItemKey = "k" },
                new BreadcrumbItem { Text = "b", Url = "k" },
                new BreadcrumbItem { Text = "c", Url = "/c", ItemKey = "c-key" },
            ];
            Assert.Equal(1, BreadcrumbActiveResolver.Resolve(items, "k"));
            Assert.Equal(2, BreadcrumbActiveResolver.Resolve(items, "c-key"));
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items, p => p.Add(c => c.ActiveItem, "/a").Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.Equal("a", cut.Find("[aria-current=page]").TextContent);
            Assert.Contains("e-active", Lis(cut)[0].ClassName);
        }

        [Fact(DisplayName = "U-TBC-036 duplicate Url and key ActiveItem resolve to the first match (U-TBC-037)")]
        public void Active_DuplicatesFirst()
        {
            List<BreadcrumbItem> items = [new() { Url = "/x", ItemKey = 5 }, new() { Url = "/x", ItemKey = 5 }];
            Assert.Equal(0, BreadcrumbActiveResolver.Resolve(items, "/x"));
            Assert.Equal(0, BreadcrumbActiveResolver.Resolve(items, "5"));
        }

        [Fact(DisplayName = "U-TBC-038 an unmatched ActiveItem has no aria-current; whitespace defaults to last (U-TBC-039)")]
        public void Active_Unmatched()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p.Add(c => c.ActiveItem, "/nope"));
            Assert.Empty(cut.FindAll("[aria-current]"));
            Assert.Equal(2, BreadcrumbActiveResolver.Resolve(Items(3), "  "));
        }

        [Fact(DisplayName = "U-TBC-040 ActiveItemChanged reports Url, else key text, else null")]
        public void ActiveValue()
        {
            Assert.Equal("/u", BreadcrumbActiveResolver.ValueOf(new BreadcrumbItem { Url = "/u", ItemKey = 3 }));
            Assert.Equal("3", BreadcrumbActiveResolver.ValueOf(new BreadcrumbItem { ItemKey = 3 }));
            Assert.Null(BreadcrumbActiveResolver.ValueOf(new BreadcrumbItem()));
        }

        [Fact(DisplayName = "U-TBC-047 R4.2 element table: disabled, current, link, button, plain")]
        public void ElementTable()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(
            [
                new BreadcrumbItem { Text = "d", Url = "/d", Disabled = true },
                new BreadcrumbItem { Text = "l", Url = "/l" },
                new BreadcrumbItem { Text = "p" },
                new BreadcrumbItem { Text = "c", Url = "/c" },
            ], p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            Assert.Equal("SPAN", cut.Find("#sf-breadcrumb-1-item-0").TagName);
            Assert.Equal("true", cut.Find("#sf-breadcrumb-1-item-0").GetAttribute("aria-disabled"));
            Assert.Equal("A", cut.Find("#sf-breadcrumb-1-item-1").TagName);
            Assert.Equal("SPAN", cut.Find("#sf-breadcrumb-1-item-2").TagName);
            Assert.Equal("SPAN", cut.Find("#sf-breadcrumb-1-item-3").TagName);

            cut.Render(p => p.Add(c => c.EnableNavigation, false).Add(c => c.EnableActiveItemNavigation, true));
            Assert.Equal("BUTTON", cut.Find("#sf-breadcrumb-1-item-1").TagName);
            Assert.Equal("BUTTON", cut.Find("#sf-breadcrumb-1-item-3").TagName);
        }

        [Fact(DisplayName = "U-TBC-121 root id, class, dir and attributes are owned by the component")]
        public void RootAttributes()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p
                .Add(c => c.CssClass, "mine")
                .Add(c => c.EnableRtl, true)
                .AddUnmatched("class", "extra")
                .AddUnmatched("data-x", "1"));
            IElement nav = cut.Find("nav");
            Assert.Contains("mine", nav.ClassName);
            Assert.Contains("extra", nav.ClassName);
            Assert.Equal("rtl", nav.GetAttribute("dir"));
            Assert.Equal("1", nav.GetAttribute("data-x"));

            cut.Render(p => p.Add(c => c.EnableRtl, null));
            Assert.Null(cut.Find("nav").GetAttribute("dir"));
        }
    }
}
