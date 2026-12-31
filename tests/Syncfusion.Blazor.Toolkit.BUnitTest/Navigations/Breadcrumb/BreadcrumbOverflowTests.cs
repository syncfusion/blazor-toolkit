using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>
    /// Overflow calculator, modes and lifecycle (step 12), measurement and Scroll (step 13) and the Menu on SfPopup
    /// (step 14). TBC-AC-006, TBC-AC-007, TBC-AC-008, TBC-AC-009, TBC-AC-010.
    /// </summary>
    public class BreadcrumbOverflowTests : BreadcrumbTestBase
    {
        private const string Trigger = "#sf-breadcrumb-1-overflow";

        private static string[] Texts(IRenderedComponent<SfBreadcrumb> cut)
        {
            return [.. cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li .e-breadcrumb-text").Select(e => e.TextContent)];
        }

        private static string[] MenuTexts(IRenderedComponent<SfBreadcrumb> cut)
        {
            return [.. cut.FindAll(".e-breadcrumb-menu [role=menuitem]").Select(e => e.TextContent)];
        }

        private IRenderedComponent<SfBreadcrumb> RenderMode(BreadcrumbOverflowMode mode, int count, int maxItems, Action<ComponentParameterCollectionBuilder<SfBreadcrumb>>? more = null)
        {
            return RenderData(Items(count), p =>
            {
                p.Add(c => c.OverflowMode, mode).Add(c => c.MaxItems, maxItems);
                more?.Invoke(p);
            });
        }

        private int Calls(string identifier)
        {
            return Module.Invocations.Count(i => i.Identifier == identifier);
        }

        private string? LastFocusId()
        {
            return Module.Invocations.Where(i => i.Identifier == "focusById").Select(i => i.Arguments.Count > 0 ? i.Arguments[0] as string : null).LastOrDefault();
        }

        #region Calculator (step 12)

        [Theory(DisplayName = "U-TBC-061 calculator table: mode, count, MaxItems and widths give the documented layout")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 5, 0, "0,1,2,3,4", "")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 5, 9, "0,1,2,3,4", "")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 5, 1, "0,4", "1,2,3")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 5, 3, "0,4", "1,2,3")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 2, 1, "0,1", "")]
        [InlineData(BreadcrumbOverflowMode.Hidden, 5, 2, "0,4", "1,2,3")]
        [InlineData(BreadcrumbOverflowMode.Menu, 6, 3, "0,4,5", "1,2,3")]
        [InlineData(BreadcrumbOverflowMode.Menu, 6, 1, "0,5", "1,2,3,4")]
        [InlineData(BreadcrumbOverflowMode.None, 6, 2, "0,1,2,3,4,5", "")]
        [InlineData(BreadcrumbOverflowMode.Wrap, 6, 2, "0,1,2,3,4,5", "")]
        [InlineData(BreadcrumbOverflowMode.Scroll, 6, 2, "0,1,2,3,4,5", "")]
        public void Calculator_CountRules(BreadcrumbOverflowMode mode, int count, int maxItems, string visible, string hidden)
        {
            BreadcrumbLayout layout = BreadcrumbOverflowCalculator.Calculate(mode, count, maxItems, null);
            Assert.Equal(visible, string.Join(',', layout.Visible));
            Assert.Equal(hidden, string.Join(',', layout.Hidden));
        }

        [Theory(DisplayName = "U-TBC-170 Hidden keeps a capped path ending at the resolved active item")]
        [InlineData(6, "Item 0,Item 4,Item 5", true)]
        [InlineData(5, "Item 0,Item 3,Item 4", true)]
        [InlineData(4, "Item 0,Item 2,Item 3", true)]
        [InlineData(3, "Item 0,Item 1,Item 2", false)]
        [InlineData(2, "Item 0,Item 1", false)]
        [InlineData(1, "Item 0", false)]
        public void Hidden_MaxItemsThree_VisiblePath(int count, string expected, bool hasHiddenAncestors)
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Hidden, count, 3);

            Assert.Equal(expected.Split(','), Texts(cut));
            Assert.Equal(hasHiddenAncestors, cut.FindAll(".e-breadcrumb-hidden-indicator").Count == 1);
            Assert.True(Texts(cut).Length <= 3);
        }

        [Fact(DisplayName = "U-TBC-171 Hidden follows an earlier active item and falls back to the last endpoint for unmatched values")]
        public void Hidden_ActiveEndpoint()
        {
            IRenderedComponent<SfBreadcrumb> active = RenderMode(BreadcrumbOverflowMode.Hidden, 6, 3, p => p.Add(c => c.ActiveItem, "/level3"));
            Assert.Equal(["Item 0", "Item 2", "Item 3"], Texts(active));
            Assert.Single(active.FindAll(".e-breadcrumb-hidden-indicator"));

            IRenderedComponent<SfBreadcrumb> unmatched = RenderMode(BreadcrumbOverflowMode.Hidden, 6, 3, p => p.Add(c => c.ActiveItem, "/missing"));
            Assert.Equal(["Item 0", "Item 4", "Item 5"], Texts(unmatched));
            Assert.Empty(unmatched.FindAll(".e-active"));
        }

        public static IEnumerable<object[]> ActiveEndpointCases()
        {
            foreach (BreadcrumbOverflowMode mode in Enum.GetValues<BreadcrumbOverflowMode>())
            {
                foreach (int activeIndex in new[] { 1, 3 })
                {
                    foreach (bool enableNavigation in new[] { false, true })
                    {
                        yield return [mode, activeIndex, enableNavigation];
                    }
                }
            }
        }

        public static IEnumerable<object[]> OverflowModes()
        {
            foreach (BreadcrumbOverflowMode mode in Enum.GetValues<BreadcrumbOverflowMode>())
            {
                yield return [mode];
            }
        }

        [Theory(DisplayName = "U-TBC-174 every overflow mode stops the rendered path at the resolved active item")]
        [MemberData(nameof(ActiveEndpointCases))]
        public void EveryMode_StopsAtResolvedActiveItem(BreadcrumbOverflowMode mode, int activeIndex, bool enableNavigation)
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(mode, 6, 2, p => p
                .Add(c => c.ActiveItem, "/level" + activeIndex)
                .Add(c => c.EnableNavigation, enableNavigation));

            IEnumerable<string> renderedIds = cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li")
                .SelectMany(item => item.QuerySelectorAll("[id^='sf-breadcrumb-1-item-']"))
                .Select(item => item.GetAttribute("id")!)
                .Concat(cut.FindAll(".e-breadcrumb-menu [id^='sf-breadcrumb-1-menu-item-']").Select(item => item.GetAttribute("id")!));
            Assert.All(renderedIds, id =>
            {
                int itemIndex = int.Parse(id[(id.LastIndexOf('-') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(itemIndex <= activeIndex, $"Item index {itemIndex} rendered after active index {activeIndex} in {mode} mode.");
            });
            Assert.Contains($"sf-breadcrumb-1-item-{activeIndex}", renderedIds);
            Assert.Equal("page", cut.Find($"#sf-breadcrumb-1-item-{activeIndex}").GetAttribute("aria-current"));
        }

        [Theory(DisplayName = "U-TBC-175 unmatched ActiveItem keeps no current item and the last-item display fallback")]
        [MemberData(nameof(OverflowModes))]
        public void EveryMode_UnmatchedActiveItemUsesLastDisplayFallback(BreadcrumbOverflowMode mode)
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(mode, 6, 3, p => p.Add(c => c.ActiveItem, "/missing"));

            Assert.Empty(cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) [aria-current]"));
            Assert.Contains(cut.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li")
                .SelectMany(item => item.QuerySelectorAll("[id^='sf-breadcrumb-1-item-']"))
                .Select(item => item.GetAttribute("id")), id => id == "sf-breadcrumb-1-item-5");
            if (mode == BreadcrumbOverflowMode.Hidden)
            {
                Assert.Equal(["Item 0", "Item 4", "Item 5"], Texts(cut));
            }
        }

        [Theory(DisplayName = "U-TBC-176 width-based modes keep measured overflow decisions inside the active endpoint")]
        [InlineData(BreadcrumbOverflowMode.Collapsed)]
        [InlineData(BreadcrumbOverflowMode.Menu)]
        public void WidthMode_UsesMeasurementWithinActivePath(BreadcrumbOverflowMode mode)
        {
            BreadcrumbMeasurement measurement = new() { Available = 190, Control = 30, Items = [80, 80, 80, 80, 80, 80] };

            BreadcrumbLayout layout = BreadcrumbOverflowCalculator.Calculate(mode, 6, 0, measurement, activeIndex: 3);

            Assert.Equal("0,3", string.Join(',', layout.Visible));
            Assert.Equal("1,2", string.Join(',', layout.Hidden));
        }

        [Fact(DisplayName = "U-TBC-172 Hidden with zero or negative MaxItems has no count limit")]
        public void Hidden_NoCountLimit()
        {
            Assert.Equal(6, Texts(RenderMode(BreadcrumbOverflowMode.Hidden, 6, 0)).Length);
            Assert.Equal(6, Texts(RenderMode(BreadcrumbOverflowMode.Hidden, 6, -1)).Length);
            Assert.Empty(RenderMode(BreadcrumbOverflowMode.Hidden, 6, 0).FindAll(".e-breadcrumb-hidden-indicator"));
        }

        [Fact(DisplayName = "U-TBC-173 default and invalid OverflowMode render all items without overflow UI")]
        public void None_DefaultAndInvalid_All()
        {
            IRenderedComponent<SfBreadcrumb> defaults = RenderData(Items(6));
            IRenderedComponent<SfBreadcrumb> invalid = RenderMode((BreadcrumbOverflowMode)99, 6, 1);

            Assert.Equal(6, Texts(defaults).Length);
            Assert.Equal(6, Texts(invalid).Length);
            Assert.Empty(defaults.FindAll(Trigger));
            Assert.Empty(invalid.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-061 calculator width rules: Collapsed, Menu from the end, Hidden keeps the first item")]
        public void Calculator_WidthRules()
        {
            BreadcrumbMeasurement narrow = new() { Available = 250, Control = 30, Items = [60, 60, 60, 60, 60] };
            Assert.Equal("1,2,3", string.Join(',', BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Collapsed, 5, 0, narrow).Hidden));
            Assert.Equal("1,2", string.Join(',', BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Menu, 5, 0, narrow).Hidden));
            Assert.Equal("0,1,2,3,4", string.Join(',', BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Hidden, 5, 0, narrow).Visible));
            BreadcrumbMeasurement tiny = new() { Available = 10, Control = 30, Items = [60, 60, 60] };
            Assert.Equal("0,1,2", string.Join(',', BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Hidden, 3, 0, tiny).Visible));
            BreadcrumbMeasurement wide = new() { Available = 1000, Control = 30, Items = [60, 60, 60, 60, 60] };
            Assert.Empty(BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Collapsed, 5, 0, wide).Hidden);
            BreadcrumbMeasurement stale = new() { Available = 10, Items = [60] };
            Assert.Empty(BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Collapsed, 5, 0, stale).Hidden);
        }

        [Theory(DisplayName = "U-TBC-061 terminal and neighbor widths keep the Menu trail inside 540px")]
        [InlineData(536.0, 44.0, 44.0, 44.0, 44.0, 44.0, "0,1,2,3,4", "")]
        [InlineData(535.0, 44.0, 44.0, 44.0, 44.0, 44.0, "0,1,2,3,4", "")]
        [InlineData(390.0, 70.0, 80.0, 90.0, 100.0, 110.0, "0,3,4", "1,2")]
        public void Menu_540NeighborWidths(double available, double w0, double w1, double w2, double w3, double w4, string visible, string hidden)
        {
            BreadcrumbMeasurement measurement = new() { Available = available, Control = 58.5, Items = [w0, w1, w2, w3, w4] };
            BreadcrumbLayout layout = BreadcrumbOverflowCalculator.Calculate(BreadcrumbOverflowMode.Menu, 5, 0, measurement);

            Assert.Equal(visible, string.Join(',', layout.Visible));
            Assert.Equal(hidden, string.Join(',', layout.Hidden));
        }

        [Fact(DisplayName = "U-TBC-061 MaxItems zero with no measurement shows every item")]
        public void MaxItemsZero_All()
        {
            Assert.Equal(6, Texts(RenderMode(BreadcrumbOverflowMode.Collapsed, 6, 0)).Length);
        }

        [Fact(DisplayName = "U-TBC-062 MaxItems greater than count renders every item and no control")]
        public void MaxItemsGreater_All()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 4, 10);
            Assert.Equal(4, Texts(cut).Length);
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-063 negative MaxItems normalizes to zero")]
        public void NegativeMaxItems()
        {
            Assert.Equal(0, BreadcrumbOverflowCalculator.NormalizeMaxItems(-4));
            Assert.Equal(5, Texts(RenderMode(BreadcrumbOverflowMode.Collapsed, 5, -4)).Length);
        }

        [Fact(DisplayName = "U-TBC-064 MaxItems 1 in Collapsed keeps first and last; MaxItems 3 keeps first, control and last (U-TBC-065)")]
        public void Collapsed_KeepsEnds()
        {
            IRenderedComponent<SfBreadcrumb> one = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 1);
            Assert.Equal(["Item 0", "Item 4"], Texts(one));
            Assert.Single(one.FindAll(Trigger));
            IRenderedComponent<SfBreadcrumb> three = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 3);
            Assert.Equal(["Item 0", "Item 4"], Texts(three));
            IReadOnlyList<IElement> lis = three.FindAll("ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li");
            Assert.Contains("e-breadcrumb-collapsed-item", lis[1].ClassName);
        }

        [Fact(DisplayName = "U-TBC-066 MaxItems applies after item assembly: null DataSource entries do not count")]
        public void MaxItems_AfterAssembly()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new() { Text = "a" }, null!, null!, new() { Text = "b" }, new() { Text = "c" }],
                p => p.Add(c => c.MaxItems, 3));
            Assert.Equal(["a", "b", "c"], Texts(cut));
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-067 MaxItems never truncates Text and is independent of its length (U-TBC-069)")]
        public void MaxItems_NoTruncation()
        {
            string longText = new('x', 400);
            IRenderedComponent<SfBreadcrumb> cut = RenderData([new() { Text = longText }, new() { Text = "b" }], p => p.Add(c => c.MaxItems, 2));
            Assert.Equal([longText, "b"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-068 count overflow updates on refresh, and an item change collapses Collapsed expansion (U-TBC-145, I-TBC-017)")]
        public async Task Refresh_ResetsExpansion()
        {
            List<BreadcrumbOverflowCloseReason> reasons = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2,
                p => p.Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => reasons.Add(e.Reason)));
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            Assert.Equal(5, Texts(cut).Length);
            cut.Render(p => p.Add(c => c.DataSource, Items(6)));
            Assert.Equal(["Item 0", "Item 5"], Texts(cut));
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
            Assert.Equal([BreadcrumbOverflowCloseReason.Programmatic], reasons);
        }

        [Fact(DisplayName = "U-TBC-070 a larger MaxItems removes the control; a mode change resets Collapsed expansion")]
        public async Task ModeChange_Resets()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2);
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            cut.Render(p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Menu));
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
            cut.Render(p => p.Add(c => c.MaxItems, 10));
            Assert.Empty(cut.FindAll(Trigger));
            Assert.Equal(5, Texts(cut).Length);
        }

        #endregion

        #region Modes (step 12)

        [Fact(DisplayName = "U-TBC-071 None renders every item and no overflow control")]
        public void None_All()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.None, 8, 2);
            Assert.Equal(8, Texts(cut).Length);
            Assert.Empty(cut.FindAll(Trigger));
            Assert.Contains("e-breadcrumb-mode-none", cut.Find("nav").ClassName);
        }

        [Fact(DisplayName = "None keeps a long label and every item in the rendered trail")]
        public void None_LongLabelRemainsInDom()
        {
            string longText = new('x', 400);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(
                [new() { Text = "Home" }, new() { Text = longText }, new() { Text = "Book" }],
                p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));

            Assert.Equal(["Home", longText, "Book"], Texts(cut));
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-072 Hidden renders at most MaxItems items and no reveal control (U-TBC-073)")]
        public void Hidden_NoControl()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Hidden, 6, 3);
            Assert.Equal(["Item 0", "Item 4", "Item 5"], Texts(cut));
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) button.e-breadcrumb-collapsed, ol:not(.e-breadcrumb-measure) button.e-breadcrumb-menu-trigger"));
        }

        [Fact(DisplayName = "U-TBC-074 Collapsed renders a named overflow button with aria-expanded=false (U-TBC-128)")]
        public void Collapsed_NamedButton()
        {
            IElement trigger = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2).Find(Trigger);
            Assert.Equal("BUTTON", trigger.TagName);
            Assert.Equal("button", trigger.GetAttribute("type"));
            Assert.Equal("Show more breadcrumb items", trigger.GetAttribute("aria-label"));
            Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
            Assert.Null(trigger.GetAttribute("aria-haspopup"));
        }

        [Fact(DisplayName = "U-TBC-075 Collapsed activation reveals middle items inline and they stay after an item activation (U-TBC-076)")]
        public void Collapsed_Reveal()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p.Add(c => c.EnableNavigation, false));
            cut.Find(Trigger).Click();
            Assert.Equal(["Item 0", "Item 1", "Item 2", "Item 3", "Item 4"], Texts(cut));
            Assert.Empty(cut.FindAll(Trigger));
            Assert.Equal(3, cut.FindAll("li.e-breadcrumb-revealed").Count);
            cut.Find("#sf-breadcrumb-1-item-2").Click();
            Assert.Equal(["Item 0", "Item 1", "Item 2"], Texts(cut));
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-2").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3, #sf-breadcrumb-1-item-4"));
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-077 Collapsed Escape moves focus to the control before hiding a focused revealed item (U-TBC-159)")]
        public void Collapsed_EscapeFocus()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2);
            cut.Find(Trigger).Click();
            Assert.Equal(1, Calls("focusFirstRevealed"));
            cut.Find("li.e-breadcrumb-revealed").FocusIn();
            cut.Find("nav").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Equal("sf-breadcrumb-1-overflow", LastFocusId());
            Assert.Empty(cut.FindAll("li.e-breadcrumb-revealed"));
        }

        [Fact(DisplayName = "T-028 Collapsed Escape restores focus to the control after it returns")]
        public void Collapsed_EscapeRestoresControl()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2);
            cut.Find(Trigger).Click();
            cut.Find("li.e-breadcrumb-revealed").FocusIn();
            cut.Find("nav").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Equal("sf-breadcrumb-1-overflow", LastFocusId());
            Assert.Single(cut.FindAll(Trigger));
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
        }

        [Fact(DisplayName = "U-TBC-078 Menu renders a transient menu trigger with aria-haspopup=menu")]
        public void Menu_Trigger()
        {
            IElement trigger = RenderMode(BreadcrumbOverflowMode.Menu, 6, 3).Find(Trigger);
            Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
            Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
            Assert.Null(trigger.GetAttribute("aria-controls"));
            Assert.Contains("e-breadcrumb-menu-trigger", trigger.ClassName);
        }

        [Fact(DisplayName = "U-TBC-080 Wrap renders every item in one wrapping list")]
        public void Wrap_All()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Wrap, 9, 2);
            Assert.Equal(9, Texts(cut).Length);
            Assert.Contains("e-breadcrumb-mode-wrap", cut.Find("nav").ClassName);
            Assert.Empty(cut.FindAll(Trigger));
        }

        #endregion

        #region Lifecycle (step 12)

        [Fact(DisplayName = "U-TBC-147 open requests are no-ops for unsupported modes, unchanged state or no hidden items")]
        public async Task Open_NoOps()
        {
            int opening = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Wrap, 5, 2, p => p.Add(c => c.OverflowOpening, (BreadcrumbOverflowOpeningEventArgs _) => opening++));
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            cut.Render(p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Collapsed).Add(c => c.MaxItems, 10));
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.HideOverflowAsync().AsTask());
            Assert.Equal(0, opening);
        }

        [Fact(DisplayName = "U-TBC-148 opening awaits OverflowOpening, renders open, then raises OverflowOpened")]
        public async Task Open_Order()
        {
            List<string> order = [];
            IRenderedComponent<SfBreadcrumb>? cut = null;
            cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowOpening, async (BreadcrumbOverflowOpeningEventArgs _) => { await Task.Yield(); order.Add("opening"); })
                .Add(c => c.OverflowOpenChanged, (bool v) => order.Add("changed:" + v))
                .Add(c => c.OverflowOpened, (BreadcrumbOverflowOpenedEventArgs _) => order.Add("opened:" + cut!.FindAll(Trigger).Count)));
            await cut.InvokeAsync(() => cut.Instance.ToggleOverflowAsync().AsTask());
            cut.WaitForAssertion(() => Assert.Equal("opening|changed:True|opened:0", string.Join('|', order)));
        }

        [Fact(DisplayName = "U-TBC-150 cancelling OverflowOpening leaves state, markup and focus unchanged")]
        public async Task Open_Cancel()
        {
            int opened = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowOpening, (BreadcrumbOverflowOpeningEventArgs e) => e.Cancel = true)
                .Add(c => c.OverflowOpened, (BreadcrumbOverflowOpenedEventArgs _) => opened++));
            string before = cut.Markup;
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            Assert.Equal(before, cut.Markup);
            Assert.Equal(0, opened);
            Assert.Equal(0, Calls("focusFirstRevealed"));
        }

        [Fact(DisplayName = "U-TBC-151 the close reason reaches OverflowClosing and OverflowClosed; cancel keeps it open")]
        public async Task Close_ReasonAndCancel()
        {
            bool cancel = true;
            List<string> log = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs e) => { log.Add("closing:" + e.Reason); e.Cancel = cancel; })
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => log.Add("closed:" + e.Reason)));
            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.HideOverflowAsync().AsTask());
            Assert.Empty(cut.FindAll(Trigger));
            cancel = false;
            await cut.InvokeAsync(() => cut.Instance.HideOverflowAsync().AsTask());
            Assert.Equal(["closing:Programmatic", "closing:Programmatic", "closed:Programmatic"], log);
            Assert.Single(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "ToggleOverflowAsync closes after a cancelled close is allowed")]
        public async Task Toggle_AfterCancelledClose()
        {
            bool cancel = true;
            List<string> log = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Menu, 6, 3, p => p
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs e) => { log.Add("closing:" + e.Reason); e.Cancel = cancel; })
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => log.Add("closed:" + e.Reason)));

            await cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.HideOverflowAsync().AsTask());
            Assert.Equal("true", cut.Find("#sf-breadcrumb-1-overflow").GetAttribute("aria-expanded"));

            cancel = false;
            await cut.InvokeAsync(() => cut.Instance.ToggleOverflowAsync().AsTask());

            Assert.Equal("false", cut.Find("#sf-breadcrumb-1-overflow").GetAttribute("aria-expanded"));
            Assert.Equal(["closing:Programmatic", "closing:Programmatic", "closed:Programmatic"], log);
        }

        [Fact(DisplayName = "U-TBC-152 a lifecycle handler exception propagates without a state change")]
        public async Task Lifecycle_Throws()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowOpening, (BreadcrumbOverflowOpeningEventArgs _) => throw new InvalidOperationException("no")));
            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.ShowOverflowAsync().AsTask()));
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
        }

        [Fact(DisplayName = "U-TBC-153 concurrent requests serialize; only the latest waiting request runs")]
        public async Task Requests_Serialize()
        {
            TaskCompletionSource gate = new();
            int opening = 0;
            int closing = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowOpening, async (BreadcrumbOverflowOpeningEventArgs _) => { opening++; await gate.Task; })
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs _) => closing++));
            SfBreadcrumb b = cut.Instance;
            Task first = cut.InvokeAsync(() => b.ShowOverflowAsync().AsTask());
            Task second = cut.InvokeAsync(() => b.HideOverflowAsync().AsTask());
            Task third = cut.InvokeAsync(() => b.ShowOverflowAsync().AsTask());
            gate.SetResult();
            await Task.WhenAll(first, second, third);
            Assert.Equal(1, opening);
            Assert.Equal(0, closing);
            Assert.Equal(5, Texts(cut).Length);
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-149 a parent OverflowOpen change syncs state without cancellable callbacks (I-TBC-016)")]
        public void Controlled_OverflowOpen()
        {
            int opening = 0;
            int closing = 0;
            List<BreadcrumbOverflowCloseReason> closed = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 2, p => p
                .Add(c => c.OverflowOpening, (BreadcrumbOverflowOpeningEventArgs _) => opening++)
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs _) => closing++)
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => closed.Add(e.Reason)));
            cut.Render(p => p.Add(c => c.OverflowOpen, true));
            Assert.Equal(5, Texts(cut).Length);
            Assert.Empty(cut.FindAll(Trigger));
            cut.Render(p => p.Add(c => c.OverflowOpen, false));
            Assert.Single(cut.FindAll(Trigger));
            Assert.Equal(0, opening);
            Assert.Equal(0, closing);
            Assert.Equal([BreadcrumbOverflowCloseReason.Programmatic], closed);
        }

        [Fact(DisplayName = "U-TBC-154 every overflow method throws ObjectDisposedException after disposal; dispose twice is safe")]
        public async Task Disposed_Throws()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Menu, 6, 3);
            SfBreadcrumb b = cut.Instance;
            await cut.InvokeAsync(async () => await b.DisposeAsync());
            await cut.InvokeAsync(async () => await b.DisposeAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.ShowOverflowAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.HideOverflowAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.ToggleOverflowAsync());
            await b.FocusAsync();
        }

        [Fact(DisplayName = "U-TBC-146 removing every hidden item closes an open Menu and restores focus only when it was inside (I-TBC-015)")]
        public void HiddenSetGone_ClosesMenu()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Menu, 6, 3);
            cut.Find(Trigger).Click();
            Assert.Equal("true", cut.Find(Trigger).GetAttribute("aria-expanded"));
            cut.Find(".e-breadcrumb-menu").FocusIn();
            int before = Calls("focusFirst");
            cut.Render(p => p.Add(c => c.MaxItems, 10));
            Assert.Empty(cut.FindAll(Trigger));
            Assert.Equal(before + 1, Calls("focusFirst"));
        }

        #endregion

        #region Scroll and measurement (step 13)

        [Fact(DisplayName = "U-TBC-091 Scroll renders its region markup with the e-breadcrumb-scroll class (U-TBC-098)")]
        public void Scroll_Markup()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Scroll, 8, 2);
            IElement region = cut.Find("nav > .e-breadcrumb-scroll");
            Assert.NotNull(region.QuerySelector("ol.e-breadcrumb-list"));
            Assert.Null(region.GetAttribute("tabindex"));
            Assert.Null(region.GetAttribute("role"));
        }

        [Fact(DisplayName = "U-TBC-099 an overflowing Scroll region is a named, focusable region")]
        public void Scroll_RegionWhenOverflowing()
        {
            Measure(100, 0, true, 60, 60, 60);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Scroll, 3, 0);
            cut.WaitForAssertion(() => Assert.Equal("0", cut.Find(".e-breadcrumb-scroll").GetAttribute("tabindex")));
            IElement region = cut.Find(".e-breadcrumb-scroll");
            Assert.Equal("region", region.GetAttribute("role"));
            Assert.Equal("Scrollable breadcrumb trail", region.GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBC-092 Scroll ArrowRight and ArrowLeft send scrollBy through the interop boundary (U-TBC-093)")]
        public void Scroll_Keys()
        {
            Measure(100, 0, true, 60, 60, 60);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Scroll, 3, 0, p => p.Add(c => c.EnableRtl, true));
            cut.WaitForAssertion(() => Assert.Equal("0", cut.Find(".e-breadcrumb-scroll").GetAttribute("tabindex")));
            cut.Find(".e-breadcrumb-scroll").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            cut.Find(".e-breadcrumb-scroll").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            cut.Find(".e-breadcrumb-scroll").KeyDown(new KeyboardEventArgs { Key = "Home" });
            string[] keys = [.. Module.Invocations.Where(i => i.Identifier == "scrollBy").Select(i => (string)i.Arguments[1]!)];
            Assert.Equal(["ArrowRight", "ArrowLeft"], keys);
            Assert.Equal("rtl", cut.Find("nav").GetAttribute("dir"));
        }

        [Fact(DisplayName = "U-TBC-094 Scroll keeps every item with MaxItems set and renders no overflow control (U-TBC-095)")]
        public void Scroll_AllItems()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Scroll, 7, 2);
            Assert.Equal(7, Texts(cut).Length);
            Assert.Empty(cut.FindAll(".e-breadcrumb-collapsed, .e-breadcrumb-menu-trigger"));
        }

        [Fact(DisplayName = "U-TBC-096 Scroll keeps aria-current on the resolved item; disabled items stay inert (U-TBC-097)")]
        public void Scroll_ActiveAndDisabled()
        {
            List<BreadcrumbItem> items = Items(4);
            items[1].Disabled = true;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items, p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Scroll).Add(c => c.ActiveItem, "/level2"));
            Assert.Equal("Item 2", cut.Find("[aria-current=page]").TextContent);
            Assert.Equal("true", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-disabled"));
            Assert.Equal("SPAN", cut.Find("#sf-breadcrumb-1-item-1").TagName);
        }

        [Fact(DisplayName = "U-TBC-100 Scroll keeps source order after a DataSource refresh")]
        public void Scroll_Refresh()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Scroll, 3, 0);
            List<BreadcrumbItem> next = Items(4);
            next.Reverse();
            cut.Render(p => p.Add(c => c.DataSource, next));
            Assert.Equal(["Item 3", "Item 2", "Item 1", "Item 0"], Texts(cut));
        }

        [Fact(DisplayName = "U-TBC-158 one measurement per layout pass, and an unchanged visible set does not render")]
        public async Task Measure_OnePerPass()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 0);
            cut.WaitForAssertion(() => Assert.Equal(1, Calls("measure")));
            int renders = cut.RenderCount;
            await cut.InvokeAsync(() => cut.Instance.OnResizedAsync());
            Assert.Equal(2, Calls("measure"));
            Assert.Equal(renders, cut.RenderCount);
        }

        [Fact(DisplayName = "U-TBC-158 a narrower measurement collapses the trail; a wider one restores it (I-TBC-008)")]
        public async Task Resize_Recalculates()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 0);
            cut.WaitForAssertion(() => Assert.Equal(1, Calls("measure")));
            Assert.Equal(5, Texts(cut).Length);
            Measure(120, 30, false, 50, 50, 50, 50, 50);
            await cut.InvokeAsync(() => cut.Instance.OnResizedAsync());
            Assert.Equal(["Item 0", "Item 4"], Texts(cut));
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            await cut.InvokeAsync(() => cut.Instance.OnResizedAsync());
            Assert.Equal(5, Texts(cut).Length);
            Assert.Empty(cut.FindAll(Trigger));
        }

        [Fact(DisplayName = "U-TBC-160 init runs once per instance and dispose disconnects it")]
        public async Task Observer_PerInstance()
        {
            IRenderedComponent<SfBreadcrumb> a = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 0);
            IRenderedComponent<SfBreadcrumb> b = RenderMode(BreadcrumbOverflowMode.Collapsed, 5, 0);
            a.WaitForAssertion(() => Assert.Equal(2, Calls("init")));
            await a.InvokeAsync(async () => await a.Instance.DisposeAsync());
            Assert.Equal(1, Calls("dispose"));
            Assert.NotEqual(a.Instance, b.Instance);
        }

        [Fact(DisplayName = "U-TBC-157 ShouldRender skips a render when every performance-relevant input is unchanged")]
        public void ShouldRender_Skips()
        {
            List<BreadcrumbItem> data = Items(3);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(data);
            int renders = cut.RenderCount;
            cut.Render(p => p.Add(c => c.DataSource, data));
            Assert.Equal(renders, cut.RenderCount);
            cut.Render(p => p.Add(c => c.ActiveItem, "/level0"));
            Assert.Equal(renders + 1, cut.RenderCount);
        }

        #endregion

        #region Menu (step 14)

        private IRenderedComponent<SfBreadcrumb> OpenMenu(Action<ComponentParameterCollectionBuilder<SfBreadcrumb>>? more = null, List<BreadcrumbItem>? items = null)
        {
            Measure(1000, 30, false, [.. Enumerable.Repeat(50.0, items?.Count ?? 7)]);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items ?? Items(7), p =>
            {
                p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Menu).Add(c => c.MaxItems, 3);
                more?.Invoke(p);
            });
            cut.WaitForAssertion(() => Assert.True(Calls("init") > 0));
            cut.Find(Trigger).Click();
            cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".e-breadcrumb-menu")));
            return cut;
        }

        [Fact(DisplayName = "U-TBC-081 Menu opens on activation with menu and menuitem roles and aria-controls (U-TBC-088, U-TBC-089)")]
        public void Menu_Markup()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu();
            IElement trigger = cut.Find(Trigger);
            Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
            Assert.Equal("sf-breadcrumb-1-menu", trigger.GetAttribute("aria-controls"));
            IElement menu = cut.Find("#sf-breadcrumb-1-menu");
            Assert.Equal("menu", menu.GetAttribute("role"));
            Assert.Equal("sf-breadcrumb-1-overflow", menu.GetAttribute("aria-labelledby"));
            Assert.Equal(["Item 1", "Item 2", "Item 3", "Item 4"], MenuTexts(cut));
            Assert.All(cut.FindAll(".e-breadcrumb-menu > li"), li => Assert.Equal("none", li.GetAttribute("role")));
            Assert.Empty(cut.FindAll("ol[role], ol > li[role]"));
            Assert.Equal(["0", "-1", "-1", "-1"], cut.FindAll("[role=menuitem]").Select(e => e.GetAttribute("tabindex")));
        }

        [Fact(DisplayName = "U-TBC-082 Menu ArrowDown, ArrowUp, Home and End move the roving item and wrap (U-TBC-083, U-TBC-084, U-TBC-085)")]
        public void Menu_Keys()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu();
            IElement menu() => cut.Find(".e-breadcrumb-menu");
            menu().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("sf-breadcrumb-1-menuitem-2", LastFocusId());
            menu().KeyDown(new KeyboardEventArgs { Key = "End" });
            Assert.Equal("sf-breadcrumb-1-menuitem-4", LastFocusId());
            menu().KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("sf-breadcrumb-1-menuitem-1", LastFocusId());
            menu().KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
            Assert.Equal("sf-breadcrumb-1-menuitem-4", LastFocusId());
            menu().KeyDown(new KeyboardEventArgs { Key = "Home" });
            Assert.Equal("sf-breadcrumb-1-menuitem-1", LastFocusId());
            Assert.Equal("0", cut.Find("#sf-breadcrumb-1-menuitem-1").GetAttribute("tabindex"));
        }

        [Fact(DisplayName = "U-TBC-082 Menu keys skip disabled items; disabled menuitems are aria-disabled buttons")]
        public void Menu_SkipsDisabled()
        {
            List<BreadcrumbItem> items = Items(7);
            items[1].Disabled = true;
            items[4].Disabled = true;
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(items: items);
            IElement disabled = cut.Find("#sf-breadcrumb-1-menuitem-1");
            Assert.Equal("BUTTON", disabled.TagName);
            Assert.Equal("true", disabled.GetAttribute("aria-disabled"));
            Assert.Equal("0", cut.Find("#sf-breadcrumb-1-menuitem-2").GetAttribute("tabindex"));
            cut.Find(".e-breadcrumb-menu").KeyDown(new KeyboardEventArgs { Key = "End" });
            Assert.Equal("sf-breadcrumb-1-menuitem-3", LastFocusId());
        }

        [Fact(DisplayName = "U-TBC-081 trigger ArrowDown opens on the first item and ArrowUp on the last enabled item")]
        public void Trigger_Arrows()
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50, 50, 50);
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(BreadcrumbOverflowMode.Menu, 7, 3);
            cut.WaitForAssertion(() => Assert.True(Calls("init") > 0));
            cut.Find(Trigger).KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
            cut.WaitForAssertion(() => Assert.Equal("0", cut.Find("#sf-breadcrumb-1-menuitem-4").GetAttribute("tabindex")));
        }

        [Fact(DisplayName = "U-TBC-079 Menu Escape closes with the Escape reason and restores trigger focus (U-TBC-090, I-TBC-020)")]
        public void Menu_Escape()
        {
            List<BreadcrumbOverflowCloseReason> reasons = [];
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p.Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => reasons.Add(e.Reason)));
            cut.Find(".e-breadcrumb-menu").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Equal([BreadcrumbOverflowCloseReason.Escape], reasons);
            Assert.Equal("sf-breadcrumb-1-overflow", LastFocusId());
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
            Assert.Null(cut.Find(Trigger).GetAttribute("aria-controls"));
        }

        [Fact(DisplayName = "U-TBC-079 Escape from the script guard closes the open menu")]
        public async Task Menu_EscapeFromScript()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu();
            Assert.Equal("true", cut.Find("nav").GetAttribute("data-overflow-open"));
            await cut.Instance.OnEscapeFromScriptAsync();
            cut.WaitForAssertion(() => Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded")));
        }

        [Fact(DisplayName = "U-TBC-079 Tab closes the menu with the Tab reason and does not move focus")]
        public void Menu_Tab()
        {
            List<BreadcrumbOverflowCloseReason> reasons = [];
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p.Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => reasons.Add(e.Reason)));
            int focusCalls = Calls("focusById");
            cut.Find(".e-breadcrumb-menu").KeyDown(new KeyboardEventArgs { Key = "Tab" });
            Assert.Equal([BreadcrumbOverflowCloseReason.Tab], reasons);
            Assert.Equal(focusCalls, Calls("focusById"));
        }

        [Fact(DisplayName = "U-TBC-086 a menu link activation navigates and closes with ItemActivated (U-TBC-087)")]
        public void Menu_Activation()
        {
            List<BreadcrumbOverflowCloseReason> reasons = [];
            List<int> clicks = [];
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => reasons.Add(e.Reason))
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs e) => clicks.Add(e.Index)));
            IElement link = cut.Find("#sf-breadcrumb-1-menuitem-2");
            Assert.Equal("A", link.TagName);
            link.Click();
            Assert.Equal([2], clicks);
            Assert.Equal([BreadcrumbOverflowCloseReason.ItemActivated], reasons);
            Assert.EndsWith("/level2", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBC-090 a cancelled menu activation closes and returns focus to the trigger")]
        public void Menu_CancelledActivation_FocusTrigger()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p.Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs e) => e.Cancel = true));
            cut.Find("#sf-breadcrumb-1-menuitem-1").Click();
            Assert.Equal("sf-breadcrumb-1-overflow", LastFocusId());
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
        }

        [Fact(DisplayName = "Menu app-handled activation that removes the trigger focuses the preceding interactive crumb")]
        public void Menu_AppHandledActivation_WhenTriggerDisappears_FocusesPreviousInteractiveCrumb()
        {
            List<BreadcrumbItem> items = Items(7);
            items[2].Url = null;
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(items: items);

            cut.Find("#sf-breadcrumb-1-menuitem-2").Click();

            Assert.Equal(["Item 0", "Item 1", "Item 2"], Texts(cut));
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-2").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll(Trigger));
            Assert.Equal("sf-breadcrumb-1-item-1", LastFocusId());
        }

        [Fact(DisplayName = "U-TBC-155 Menu leaves placement and collision defaults to SfPopup")]
        public void Menu_UsesPopupDefaults()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu();
            IRenderedComponent<SfPopup> popup = cut.FindComponent<SfPopup>();
            Assert.Equal(default, popup.Instance.Placement);
            Assert.Equal(PopupPlacement.Auto, popup.Instance.Placement);
            Assert.Equal(PopupCollision.FlipFit, popup.Instance.Collision);
            Assert.Equal(PopupCollisionBoundary.Viewport, popup.Instance.CollisionBoundary);
        }

        [Theory(DisplayName = "U-TBC-178 Menu popup receives all appearance and semantic theme presentation classes")]
        [InlineData(BreadcrumbAppearance.Solid, "solid", BreadcrumbThemeColor.Default, "default")]
        [InlineData(BreadcrumbAppearance.Solid, "solid", BreadcrumbThemeColor.Primary, "primary")]
        [InlineData(BreadcrumbAppearance.Solid, "solid", BreadcrumbThemeColor.Success, "success")]
        [InlineData(BreadcrumbAppearance.Solid, "solid", BreadcrumbThemeColor.Warning, "warning")]
        [InlineData(BreadcrumbAppearance.Solid, "solid", BreadcrumbThemeColor.Danger, "danger")]
        [InlineData(BreadcrumbAppearance.Outline, "outline", BreadcrumbThemeColor.Default, "default")]
        [InlineData(BreadcrumbAppearance.Outline, "outline", BreadcrumbThemeColor.Primary, "primary")]
        [InlineData(BreadcrumbAppearance.Outline, "outline", BreadcrumbThemeColor.Success, "success")]
        [InlineData(BreadcrumbAppearance.Outline, "outline", BreadcrumbThemeColor.Warning, "warning")]
        [InlineData(BreadcrumbAppearance.Outline, "outline", BreadcrumbThemeColor.Danger, "danger")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle", BreadcrumbThemeColor.Default, "default")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle", BreadcrumbThemeColor.Primary, "primary")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle", BreadcrumbThemeColor.Success, "success")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle", BreadcrumbThemeColor.Warning, "warning")]
        [InlineData(BreadcrumbAppearance.Subtle, "subtle", BreadcrumbThemeColor.Danger, "danger")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost", BreadcrumbThemeColor.Default, "default")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost", BreadcrumbThemeColor.Primary, "primary")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost", BreadcrumbThemeColor.Success, "success")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost", BreadcrumbThemeColor.Warning, "warning")]
        [InlineData(BreadcrumbAppearance.Ghost, "ghost", BreadcrumbThemeColor.Danger, "danger")]
        public void Menu_PresentationClasses(BreadcrumbAppearance appearance, string appearanceToken, BreadcrumbThemeColor theme, string themeToken)
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p
                .Add(c => c.Appearance, appearance)
                .Add(c => c.ThemeColor, theme)
                .Add(c => c.LinkDecoration, BreadcrumbLinkDecoration.Underline)
                .Add(c => c.Size, BreadcrumbSize.Large)
                .Add(c => c.DisplayMode, BreadcrumbDisplayMode.TextOnly)
                .Add(c => c.CssClass, "outside-nav-hook")
                .Add(c => c.EnableRtl, true)
                .Add(c => c.HtmlAttributes, new Dictionary<string, object> { ["style"] = "--e-breadcrumb-font-size: 19px" }));
            IRenderedComponent<SfPopup> popup = cut.FindComponent<SfPopup>();
            IElement menuScope = cut.Find(".e-breadcrumb-menu-scope");
            string menuScopeClass = menuScope.GetAttribute("class")!;

            Assert.Contains("e-popup-breadcrumb", popup.Instance.CssClass);
            Assert.Contains("e-breadcrumb", menuScopeClass);
            Assert.Contains("e-breadcrumb-appearance-" + appearanceToken, menuScopeClass);
            Assert.Contains("e-breadcrumb-theme-" + themeToken, menuScopeClass);
            Assert.Contains("e-breadcrumb-link-decoration-underline", menuScopeClass);
            Assert.Contains("e-breadcrumb-size-large", menuScopeClass);
            Assert.Contains("e-breadcrumb-display-text-only", menuScopeClass);
            Assert.Contains("outside-nav-hook", menuScopeClass);
            Assert.Equal("rtl", menuScope.GetAttribute("dir"));
            Assert.Contains("--e-breadcrumb-font-size: 19px", menuScope.GetAttribute("style"));
            Assert.NotEmpty(cut.FindAll(".e-breadcrumb-menu .e-breadcrumb-menu-link"));
        }

        [Fact(DisplayName = "U-TBC-151 outside dismissal routes through OverflowClosing; cancel keeps the popup open")]
        public async Task OutsideDismiss_Cancellable()
        {
            bool cancel = true;
            List<BreadcrumbOverflowCloseReason> closed = [];
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs e) => e.Cancel = cancel)
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => closed.Add(e.Reason)));
            IRenderedComponent<SfPopup> popup = cut.FindComponent<SfPopup>();
            PopupClosingEventArgs first = new() { Reason = PopupCloseReason.OutsideClick };
            await cut.InvokeAsync(() => popup.Instance.Closing.InvokeAsync(first));
            Assert.True(first.Cancel);
            Assert.Equal("true", cut.Find(Trigger).GetAttribute("aria-expanded"));
            cancel = false;
            PopupClosingEventArgs second = new() { Reason = PopupCloseReason.OutsideClick };
            await cut.InvokeAsync(() => popup.Instance.Closing.InvokeAsync(second));
            Assert.False(second.Cancel);
            Assert.Equal([BreadcrumbOverflowCloseReason.OutsideClick], closed);
        }

        [Fact(DisplayName = "U-TBC-050 disabling the root closes an open menu and focuses the trigger when focus was inside")]
        public void DisabledRoot_ClosesMenu()
        {
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu();
            cut.Find(".e-breadcrumb-menu").FocusIn();
            cut.Render(p => p.Add(c => c.Disabled, true));
            Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded"));
            Assert.Equal("sf-breadcrumb-1-overflow", LastFocusId());
            Assert.Empty(cut.FindAll(".e-breadcrumb-menu"));
        }

        [Theory(DisplayName = "U-TBC-167 MaxItems -1, 0, 1, 2, 3 and n give the documented count layout in every mode")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, -1, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 0, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 1, "A0,A5")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 2, "A0,A5")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 3, "A0,A5")]
        [InlineData(BreadcrumbOverflowMode.Collapsed, 6, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Menu, -1, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Menu, 2, "A0,A5")]
        [InlineData(BreadcrumbOverflowMode.Menu, 3, "A0,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Menu, 6, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Hidden, -1, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Hidden, 1, "A0")]
        [InlineData(BreadcrumbOverflowMode.Hidden, 2, "A0,A5")]
        [InlineData(BreadcrumbOverflowMode.Hidden, 6, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.None, 2, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Wrap, 2, "A0,A1,A2,A3,A4,A5")]
        [InlineData(BreadcrumbOverflowMode.Scroll, 2, "A0,A1,A2,A3,A4,A5")]
        public void MaxItems_EveryMode(BreadcrumbOverflowMode mode, int maxItems, string visible)
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderMode(mode, 6, maxItems);
            // Items(n) names the items "Item 0" … "Item n-1"; the data rows write them as A0 … A5.
            Assert.Equal(visible, string.Join(',', Texts(cut).Select(t => t.Replace("Item ", "A", StringComparison.Ordinal))));
        }

        [Fact(DisplayName = "U-TBC-169 switching to Menu after the script loads anchors the popup to the current trigger")]
        public void ModeSwitch_AnchorsCurrentTrigger()
        {
            Measure(1000, 30, false, [.. Enumerable.Repeat(50.0, 7)]);
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(7), p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Collapsed).Add(c => c.MaxItems, 3));
            cut.WaitForAssertion(() => Assert.True(Calls("init") > 0));
            cut.Render(p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.Menu));
            cut.Find(Trigger).Click();
            cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".e-breadcrumb-menu")));
            PopupAnchor? anchor = cut.FindComponent<SfPopup>().Instance.Anchor;
            Assert.NotNull(anchor);
            string? triggerRef = cut.Find(Trigger).GetAttribute("blazor:elementReference");
            bool anchored = (anchor.Selector is { } selector && cut.Find(selector).Id == cut.Find(Trigger).Id)
                || (anchor.Element is ElementReference element && !string.IsNullOrEmpty(element.Id) && element.Id == triggerRef);
            Assert.True(anchored, $"anchor {anchor.Kind} {anchor.Selector} {anchor.Element?.Id} does not reference the trigger {triggerRef}");
        }

        [Fact(DisplayName = "U-TBC-168 a trigger click on the open menu closes it with TriggerClick after the ordered lifecycle")]
        public void TriggerClick_ClosesWithReason()
        {
            List<string> log = [];
            IRenderedComponent<SfBreadcrumb> cut = OpenMenu(p => p
                .Add(c => c.OverflowOpening, (BreadcrumbOverflowOpeningEventArgs _) => log.Add("Opening"))
                .Add(c => c.OverflowOpened, (BreadcrumbOverflowOpenedEventArgs _) => log.Add("Opened"))
                .Add(c => c.OverflowClosing, (BreadcrumbOverflowClosingEventArgs e) => log.Add("Closing:" + e.Reason))
                .Add(c => c.OverflowClosed, (BreadcrumbOverflowClosedEventArgs e) => log.Add("Closed:" + e.Reason)));
            cut.WaitForAssertion(() => Assert.Contains("Opened", log));
            cut.Find(Trigger).Click();
            cut.WaitForAssertion(() => Assert.Equal("false", cut.Find(Trigger).GetAttribute("aria-expanded")));
            Assert.Equal(["Opening", "Opened", "Closing:TriggerClick", "Closed:TriggerClick"], log);
        }

        #endregion
    }
}
