using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>Close, pin, reorder, overflow, URL, persistence and disposal.</summary>
    public class TabActionTests : TabTestBase
    {
        [Fact(DisplayName = "U-TBS-060 U-TBS-094 AC-TBS-032/027 close buttons render with AllowClose as localized siblings of the tab trigger, outside its roving sequence")]
        public void CloseButtons_AreSiblings()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true), Four(3));
            var closes = cut.FindAll(".e-tab-close");
            Assert.Equal(3, closes.Count);
            Assert.Equal("Close Alpha", closes[0].GetAttribute("aria-label"));
            Assert.Empty(cut.FindAll("[role=tab] button, [role=tab] .e-tab-close"));
            Assert.All(closes, close => Assert.NotEqual("tab", close.GetAttribute("role")));
        }

        [Fact(DisplayName = "AC-TBS-001 the tablist owns only tabs: close and pin buttons sit outside it (axe aria-required-children)")]
        public void Tablist_OwnsOnlyTabs()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true), Four(3));
            var tablist = cut.Find("[role=tablist]");
            Assert.Empty(tablist.QuerySelectorAll("button:not([role=tab])"));
            Assert.Equal(4, tablist.QuerySelectorAll("[role=tab]").Length);
            Assert.Equal(3, cut.FindAll(".e-tab-actions .e-tab-close").Count);
            Assert.Equal(3, cut.FindAll(".e-tab-actions .e-tab-pin").Count); // the disabled tab has no pin
        }

        [Fact(DisplayName = "U-TBS-062 U-TBS-217 AC-TBS-033 Closing is raised and a cancelled close leaves focus, selection and the rendered view unchanged")]
        public void Close_Cancelled()
        {
            int closing = 0;
            IRenderedComponent<SfTab<object>> raised = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.Closing, _ => closing++));
            raised.FindAll(".e-tab-close")[1].Click();
            Assert.Equal(1, closing);
            int focusBefore = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            int closed = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.AllowClose, true)
                .Add(x => x.Closing, args => args.Cancel = true)
                .Add(x => x.Closed, _ => closed++));
            cut.FindAll(".e-tab-close")[0].Click();
            Assert.Equal(4, cut.FindAll("[role=tab]").Count);
            Assert.Equal(0, closed);
            Assert.Equal("Alpha", VisiblePanelText(cut));
            Assert.Equal("Alpha", RovingTab(cut));
            Assert.Equal(focusBefore, JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier));
        }

        [Fact(DisplayName = "U-TBS-063 U-TBS-064 U-TBS-066 U-TBS-067 U-TBS-213 AC-TBS-034/035 closing the selected tab: removal, next tab selected, Closed last, caller list untouched, suppression and ReopenAsync")]
        public async Task Close_Selected_Order()
        {
            List<TabRecord> items = Records(3);
            List<string> log = [];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p
                .Add(x => x.AllowClose, true)
                .Add(x => x.Closing, args => log.Add("closing " + args.ClosingIndex))
                .Add(x => x.Selecting, args => log.Add($"selecting {args.PreviousIndex}->{args.SelectingIndex}"))
                .Add(x => x.SelectedIndexChanged, value => log.Add("bind " + value))
                .Add(x => x.Selected, args => log.Add("selected " + args.SelectedIndex))
                .Add(x => x.Closed, args => log.Add("closed " + args.ClosedIndex)));
            log.Clear();
            cut.FindAll(".e-tab-close")[0].Click();
            Assert.Equal(["closing 0", "selecting 0->0", "bind 0", "selected 0", "closed 0"], log);
            Assert.Equal(3, items.Count);
            Assert.Equal(["Tab 1", "Tab 2"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));

            cut.Render(p => p.Add(x => x.Items, new List<TabRecord>(items)));
            Assert.Equal(2, cut.FindAll("[role=tab]").Count);
            await cut.InvokeAsync(() => cut.Instance.ReopenAsync("k0").AsTask());
            Assert.Equal(3, cut.FindAll("[role=tab]").Count);
        }

        [Fact(DisplayName = "U-TBS-069 AC-TBS-035 cancelling the replacement Selecting cancels the whole close")]
        public void Close_ReplacementCancelled()
        {
            int closed = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.AllowClose, true)
                .Add(x => x.Selecting, args => args.Cancel = true)
                .Add(x => x.Closed, _ => closed++));
            cut.FindAll(".e-tab-close")[0].Click();
            Assert.Equal(4, cut.FindAll("[role=tab]").Count);
            Assert.Equal(0, closed);
        }

        [Fact(DisplayName = "U-TBS-065 AC-TBS-036 closing the last enabled tab clears selection without Selected")]
        public void Close_Last()
        {
            int selected = 0;
            int bound = 5;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.AllowClose, true)
                .Add(x => x.SelectedIndexChanged, v => bound = v)
                .Add(x => x.Selected, _ => selected++), ("only", "Only", false));
            cut.Find(".e-tab-close").Click();
            Assert.Empty(cut.FindAll("[role=tab]"));
            Assert.Equal(-1, bound);
            Assert.Equal(0, selected);
        }

        [Fact(DisplayName = "U-TBS-068 U-TBS-074 U-TBS-085 AC-TBS-037/020 CloseAsync, CloseItemAsync and Delete use the same flow; invalid calls throw")]
        public async Task Close_Methods()
        {
            List<TabRecord> items = Records(4);
            int closing = 0;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.AllowClose, true).Add(x => x.Closing, _ => closing++));
            await cut.InvokeAsync(() => cut.Instance.CloseAsync(3).AsTask());
            await cut.InvokeAsync(() => cut.Instance.CloseItemAsync(items[2]).AsTask());
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "Delete" });
            Assert.Equal(3, closing);
            Assert.Single(cut.FindAll("[role=tab]"));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cut.InvokeAsync(() => cut.Instance.CloseAsync(5).AsTask()));
            await Assert.ThrowsAsync<ArgumentException>(() => cut.InvokeAsync(() => cut.Instance.CloseItemAsync(new TabRecord("zz", "Z")).AsTask()));
            await Assert.ThrowsAsync<ArgumentException>(() => cut.InvokeAsync(() => cut.Instance.ReopenAsync("missing").AsTask()));

            IRenderedComponent<SfTab<object>> plain = RenderDeclared();
            await Assert.ThrowsAsync<InvalidOperationException>(() => plain.InvokeAsync(() => plain.Instance.CloseAsync(0).AsTask()));
            await Assert.ThrowsAsync<InvalidOperationException>(() => plain.InvokeAsync(() => plain.Instance.PinAsync("alpha", true).AsTask()));
            await Assert.ThrowsAsync<InvalidOperationException>(() => plain.InvokeAsync(() => plain.Instance.ReorderAsync("alpha", 1).AsTask()));
        }

        [Fact(DisplayName = "U-TBS-260 U-TBS-262 AC-TBS-038/039 pinning moves tabs to the leading group; cancellation keeps order and pin state")]
        public async Task Pin_Flow()
        {
            List<string> log = [];
            bool cancel = true;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.AllowPin, true)
                .Add(x => x.PinChanging, args => { log.Add("changing " + args.ItemId); args.Cancel = cancel; })
                .Add(x => x.PinnedChanged, args => log.Add("changed " + args.ItemId + " " + args.IsPinned)));
            await cut.InvokeAsync(() => cut.Instance.PinAsync("gamma", true).AsTask());
            Assert.Equal(Headers, cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            Assert.All(cut.FindAll(".e-tab-pin"), pin => Assert.Equal("false", pin.GetAttribute("aria-pressed")));
            cancel = false;
            await cut.InvokeAsync(() => cut.Instance.PinAsync("gamma", true).AsTask());
            cut.FindAll(".e-tab-pin")[3].Click();
            Assert.Equal(["Gamma", "Delta", "Alpha", "Beta"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            Assert.Equal(["changing gamma", "changing gamma", "changed gamma True", "changing delta", "changed delta True"], log);
            Assert.Equal("true", cut.FindAll(".e-tab-pin")[0].GetAttribute("aria-pressed"));
            Assert.Equal("Unpin Gamma", cut.FindAll(".e-tab-pin")[0].GetAttribute("aria-label"));
            Assert.Equal("Alpha", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-255 U-TBS-256 U-TBS-257 AC-TBS-041/021 reorder keeps selection and focus on the moved tab, reports ordered stable IDs, respects groups and the caller list")]
        public async Task Reorder_Flow()
        {
            List<TabRecord> items = [new("a", "A", Pin: true), new("b", "B"), new("c", "C"), new("d", "D")];
            TabReorderedEventArgs? reordered = null;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p
                .Add(x => x.AllowReorder, true)
                .Add(x => x.SelectedIndex, 1)
                .Add(x => x.Reordered, args => reordered = args));
            await cut.InvokeAsync(() => cut.Instance.ReorderAsync("b", 3).AsTask());
            Assert.Equal(["a", "c", "d", "b"], reordered!.OrderedItemIds);
            Assert.Equal("B body", VisiblePanelText(cut));
            Assert.Equal("b", items[1].Key);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cut.InvokeAsync(() => cut.Instance.ReorderAsync("b", 0).AsTask()));

            Assert.Equal(["a", "b", "c", "d"], items.Select(i => i.Key));
            cut.FindAll("[role=tab]")[3].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", AltKey = true, ShiftKey = true });
            Assert.Equal(["A", "C", "B", "D"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            Assert.Equal("B", RovingTab(cut));
            Assert.Equal("B body", VisiblePanelText(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", AltKey = true, ShiftKey = true });
            Assert.Equal(["A", "C", "B", "D"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
        }

        [Fact(DisplayName = "U-TBS-251 U-TBS-252 AC-TBS-040 pointer drag reorders inside the unpinned group; a drop into the other pin group is rejected with a non-colour marker")]
        public void Drag_CrossGroupRejected()
        {
            List<TabRecord> items = [new("a", "A", Pin: true), new("b", "B"), new("c", "C")];
            int reordering = 0;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p.Add(x => x.AllowReorder, true).Add(x => x.Reordering, _ => reordering++));
            var wraps = cut.FindAll(".e-tab-item-wrap");
            wraps[2].DragStart();
            cut.FindAll(".e-tab-item-wrap")[0].DragEnter();
            Assert.Contains("e-tab-drop-invalid", cut.FindAll(".e-tab-item-wrap")[0].ClassList);
            cut.FindAll(".e-tab-item-wrap")[0].Drop();
            Assert.Equal(0, reordering);
            cut.FindAll(".e-tab-item-wrap")[2].DragStart();
            cut.FindAll(".e-tab-item-wrap")[1].DragEnter();
            Assert.Contains("e-tab-drop-target", cut.FindAll(".e-tab-item-wrap")[1].ClassList);
            cut.FindAll(".e-tab-item-wrap")[1].Drop();
            Assert.Equal(["A", "C", "B"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
        }

        [Fact(DisplayName = "U-TBS-344 AC-TBS-022 Shift+F10 opens the actions menu; Escape returns to the tab")]
        public void ActionsMenu()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "F10", ShiftKey = true });
            var items = cut.FindAll("[role=menuitem]");
            Assert.Equal(["Pin Beta", "Close Beta"], items.Select(i => i.TextContent.Trim()));
            items[0].KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Empty(cut.FindAll("[role=menu]"));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "F10", ShiftKey = true });
            cut.FindAll("[role=menuitem]")[1].Click();
            Assert.Equal(3, cut.FindAll("[role=tab]").Count);
        }

        [Fact(DisplayName = "AC-TBS-027 AC-TBS-032 D13 close and pin buttons name their owning tab through aria-describedby, stay out of the roving sequence and share the selected tab's active state")]
        public void Actions_AssociatedWithOwningTab()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true));
            var tabs = cut.FindAll("[role=tab]");
            var closes = cut.FindAll("[data-testid=tab-close]");
            var pins = cut.FindAll("[data-testid=tab-pin]");
            Assert.Equal(tabs.Count, closes.Count);
            for (int i = 0; i < tabs.Count; i++)
            {
                Assert.Equal(tabs[i].Id, closes[i].GetAttribute("aria-describedby"));
                Assert.Equal(tabs[i].Id, pins[i].GetAttribute("aria-describedby"));
            }
            Assert.Empty(cut.FindAll("[role=tablist] [data-testid=tab-close], [role=tablist] [data-testid=tab-pin]"));
            Assert.All(closes.Concat(pins), button => Assert.NotEqual("tab", button.GetAttribute("role")));
            Assert.Single(cut.FindAll(".e-tab-action-wrap-active"));
            Assert.Equal(cut.Find(".e-tab-item-wrap-active").GetAttribute("data-key"), cut.Find(".e-tab-action-wrap-active").GetAttribute("data-key"));
            Assert.All(cut.FindAll(".e-tab-item-wrap"), wrap => Assert.Contains("e-tab-item-wrap-has-actions", wrap.ClassList));
        }

        [Fact(DisplayName = "A-TBS-025 the menu has one tab stop on the focused item, so its scrollable list is keyboard reachable")]
        public void Menu_RovingTabStop()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.AllowClose, true).Add(x => x.AllowPin, true));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "F10", ShiftKey = true });
            Assert.Equal(["0", "-1"], cut.FindAll("[role=menuitem]").Select(i => i.GetAttribute("tabindex")));
            cut.FindAll("[role=menuitem]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal(["-1", "0"], cut.FindAll("[role=menuitem]").Select(i => i.GetAttribute("tabindex")));
        }

        [Theory(DisplayName = "U-TBS-243 AC-TBS-045 Auto uses Popup below 256 CSS px and Scroll from 256 CSS px")]
        [InlineData(255, TabOverflowMode.Popup)]
        [InlineData(256, TabOverflowMode.Scroll)]
        [InlineData(255.99, TabOverflowMode.Popup)]
        public void AutoThreshold(double width, TabOverflowMode expected)
        {
            Assert.Equal(expected, SfTab<object>.ResolveAutoMode(width));
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(width, 48, [100, 100, 100, 100], false));
            Assert.Equal(expected.ToString(), cut.Find("[data-testid=tab-root]").GetAttribute("data-overflow-mode"));
        }

        [Fact(DisplayName = "AC-TBS-042 headers that fit render no overflow control")]
        public void Fits_NoControl()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [100, 100, 100, 100], false));
            Assert.Empty(cut.FindAll(".e-tab-overflow"));
            Assert.Empty(cut.FindAll(".e-tab-scroll-left"));
        }

        [Fact(DisplayName = "U-TBS-070 U-TBS-071 U-TBS-095 U-TBS-240 I-TBS-003 AC-TBS-043 Scroll mode shows SfButton scroll controls only on overflow, as separate tab stops, disabled at each boundary")]
        public void ScrollButtons()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Scroll));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [100, 100, 100, 100], false));
            Assert.Empty(cut.FindAll(".e-tab-scroll-left, .e-tab-scroll-right, .e-tab-overflow"));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(300, 48, [100, 100, 100, 100], false));
            var scrollButtons = cut.FindComponents<SfButton>().Where(b => b.Instance.CssClass?.Contains("e-tab-scroll", StringComparison.Ordinal) == true).ToList();
            Assert.Equal(2, scrollButtons.Count);
            Assert.All(cut.FindAll(".e-tab-scroll-left, .e-tab-scroll-right"), button =>
            {
                Assert.Equal("BUTTON", button.TagName);
                Assert.Null(button.GetAttribute("role"));
                Assert.NotEqual("-1", button.GetAttribute("tabindex"));
                Assert.Null(button.Closest("[role=tablist]"));
            });
            Assert.Empty(cut.FindAll(".e-tab-overflow"));
            Assert.True(cut.Find(".e-tab-scroll-left").HasAttribute("disabled"));
            Assert.False(cut.Find(".e-tab-scroll-right").HasAttribute("disabled"));
            Assert.Equal("Scroll tabs backward", cut.Find(".e-tab-scroll-left").GetAttribute("aria-label"));
            cut.InvokeAsync(() => cut.Instance.ApplyScrollState(true, false));
            Assert.False(cut.Find(".e-tab-scroll-left").HasAttribute("disabled"));
            Assert.True(cut.Find(".e-tab-scroll-right").HasAttribute("disabled"));
        }

        [Fact(DisplayName = "U-TBS-241 U-TBS-242 U-TBS-332 AC-TBS-044/023/029 Popup lists overflowed tabs as menu items (not duplicate tabs), selects through the normal flow and returns focus; aria-expanded follows the menu")]
        public void PopupMenu()
        {
            int selecting = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.OverflowMode, TabOverflowMode.Popup)
                .Add(x => x.Selecting, _ => selecting++));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            var trigger = cut.Find(".e-tab-overflow-button");
            Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
            Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
            Assert.Equal(2, cut.FindAll(".e-tab-overflowed").Count);
            trigger.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("true", cut.Find(".e-tab-overflow-button").GetAttribute("aria-expanded"));
            var items = cut.FindAll("[role=menu] > *");
            Assert.All(items, item => Assert.Equal("menuitem", item.GetAttribute("role")));
            Assert.Equal(["Gamma", "Delta"], items.Select(i => i.TextContent.Trim()));
            Assert.Empty(cut.FindAll("[role=menu] [role=tab]"));
            Assert.Equal(4, cut.FindAll("[role=tab]").Count);
            int focusBefore = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            cut.FindAll("[role=menuitem]")[1].Click();
            Assert.Equal(1, selecting);
            Assert.Equal("Delta", VisiblePanelText(cut));
            Assert.Empty(cut.FindAll("[role=menu]"));
            Assert.Equal("false", cut.Find(".e-tab-overflow-button").GetAttribute("aria-expanded"));
            Assert.Equal("Delta", RovingTab(cut));
            Assert.True(JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier) > focusBefore);
        }

        [Fact(DisplayName = "FEAT-0003 R1.1 The More tabs menu is hosted by SfPopup anchored to the overflow trigger; the actions menu is not")]
        public void PopupMenu_HostedBySfPopup()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.OverflowMode, TabOverflowMode.Popup)
                .Add(x => x.AllowPin, true));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            SfPopup popup = cut.FindComponent<SfPopup>().Instance;
            Assert.False(popup.Visible);
            Assert.Empty(cut.FindAll("[data-testid=tab-overflow-menu]"));

            cut.Find(".e-tab-overflow-button").Click();

            cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SfPopup>().Instance.Visible));
            popup = cut.FindComponent<SfPopup>().Instance;
            Assert.Equal(PopupAnchorKind.Element, popup.Anchor!.Kind);
            Assert.Equal(PopupPlacement.BottomEnd, popup.Placement);
            Assert.Equal(PopupCollision.FlipFit, popup.Collision);
            Assert.Equal(PopupCollisionBoundary.ClippingAncestors, popup.CollisionBoundary);
            Assert.Equal(PopupRenderMode.Inline, popup.RenderMode);
            Assert.True(popup.DismissOnOutsideClick);
            Assert.False(popup.CloseOnEscape);
            Assert.Null(popup.Role);
            var menu = cut.Find("[data-testid=tab-overflow-menu]");
            Assert.Equal("menu", menu.GetAttribute("role"));
            Assert.Equal("More tabs", menu.GetAttribute("aria-label"));
            Assert.NotNull(menu.Closest("[data-testid=popup-root]"));

            // The actions menu keeps its own placement.
            cut.Find("[data-testid=tab-overflow-menu] [role=menuitem]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=tab-overflow-menu]")));
            cut.InvokeAsync(() => cut.Instance.OpenActionsMenu("alpha"));
            var actions = cut.Find("[data-testid=tab-actions-menu]");
            Assert.Null(actions.Closest("[data-testid=popup-root]"));
            Assert.NotNull(actions.Closest(".e-tab-actions-menu"));
        }

        [Fact(DisplayName = "FEAT-0003 R1.3 Escape and an outside press close the More tabs menu and return focus to the trigger")]
        public async Task PopupMenu_DismissReturnsFocus()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            await cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));

            cut.Find(".e-tab-overflow-button").Click();
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=tab-overflow-menu]")));
            int focusBefore = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            await cut.InvokeAsync(() => PopupCallbacks().OnDismissRequested("OutsideClick"));
            cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=tab-overflow-menu]")));
            Assert.Equal("false", cut.Find(".e-tab-overflow-button").GetAttribute("aria-expanded"));
            Assert.True(JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier) > focusBefore);

            cut.Find(".e-tab-overflow-button").Click();
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=tab-overflow-menu]")));
            focusBefore = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);
            cut.Find("[data-testid=tab-overflow-menu] [role=menuitem]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=tab-overflow-menu]")));
            Assert.True(JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier) > focusBefore);
        }

        [Fact(DisplayName = "FEAT-0003 R1.4 Menu focus waits until SfPopup has shown the surface")]
        public void PopupMenu_FocusAfterOpened()
        {
            PopupModule.Setup<string>("position", _ => true);
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            int focusBefore = JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier);

            cut.Find(".e-tab-overflow-button").Click();

            // The engine has not answered, so the surface is still hidden and no item takes focus yet.
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=tab-overflow-menu]")));
            Assert.Equal(focusBefore, JSInterop.Invocations.Count(i => i.Identifier == FocusIdentifier));
        }

        [Fact(DisplayName = "Popup overflow keeps the selected tab in the strip")]
        public void PopupKeepsSelected()
        {
            HashSet<int> hidden = SfTab<object>.ComputePopupOverflow(260, 48, [100, 100, 100, 100], 3);
            Assert.DoesNotContain(3, hidden);
            Assert.Equal([1, 2], hidden.OrderBy(i => i));
            Assert.Empty(SfTab<object>.ComputePopupOverflow(400, 48, [100, 100, 100, 100], 0));
        }

        [Fact(DisplayName = "U-TBS-270 U-TBS-271 AC-TBS-055 Hash mode writes only the stable ID; Query keeps other values and the fragment")]
        public void Url_Writes()
        {
            var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
            navigation.NavigateTo("http://localhost/page?x=1#top");
            IRenderedComponent<SfTab<object>> hash = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
            hash.FindAll("[role=tab]")[2].Click();
            Assert.Equal("http://localhost/page?x=1#gamma", navigation.Uri);

            navigation.NavigateTo("http://localhost/page?x=1#top");
            IRenderedComponent<SfTab<object>> query = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Query).Add(x => x.UrlParameterName, "tab"));
            query.FindAll("[role=tab]")[1].Click();
            Assert.Equal("http://localhost/page?x=1&tab=beta#top", navigation.Uri);
        }

        [Fact(DisplayName = "U-TBS-272 AC-TBS-012/056 URL selects on init and on back/forward; controlled selection wins and writes nothing")]
        public void Url_Reads()
        {
            var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
            navigation.NavigateTo("http://localhost/page#delta");
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
            Assert.Equal("Delta", VisiblePanelText(cut));
            navigation.NavigateTo("http://localhost/page#beta");
            cut.WaitForAssertion(() => Assert.Equal("Beta", VisiblePanelText(cut)));

            navigation.NavigateTo("http://localhost/page#delta");
            int index = 1;
            IRenderedComponent<SfTab<object>> controlled = RenderDeclared(p => p
                .Add(x => x.UrlBinding, TabUrlBindingMode.Hash)
                .Add(x => x.SelectedIndex, index)
                .Add(x => x.SelectedIndexChanged, v => index = v));
            Assert.Equal("Beta", VisiblePanelText(controlled));
            controlled.FindAll("[role=tab]")[0].Click();
            Assert.Equal("http://localhost/page#delta", navigation.Uri);
        }

        [Fact(DisplayName = "U-TBS-280 U-TBS-285 U-TBS-286 AC-TBS-057/058 session persistence restores the stored ID, stores only the stable ID and reports storage failures")]
        public void Persistence()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            module.Setup<string?>("storageGet", _ => true).SetResult("gamma");
            module.SetupVoid("storageSet", _ => true).SetException(new JSException("QuotaExceeded"));
            TabPersistenceFailedEventArgs? failure = null;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.StatePersistence, TabStatePersistence.Session)
                .Add(x => x.PersistenceKey, "settings")
                .Add(x => x.PersistenceFailed, args => failure = args));
            cut.WaitForAssertion(() => Assert.Equal("Gamma", VisiblePanelText(cut)));
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal("Beta", VisiblePanelText(cut));
            Assert.NotNull(failure);
            Assert.Equal("write", failure!.Operation);
            var write = module.Invocations.Single(i => i.Identifier == "storageSet");
            Assert.Equal(["session", "sftab:settings", "beta"], write.Arguments.Select(a => a?.ToString()));
        }

        [Fact(DisplayName = "U-TBS-160 U-TBS-161 AC-TBS-075/062 disposal is idempotent and releases the script instance once")]
        public async Task Dispose_Idempotent()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash));
            Assert.Single(module.Invocations, i => i.Identifier == "init");
            await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
            Assert.Single(module.Invocations, i => i.Identifier == "dispose");
        }

        [Fact(DisplayName = "U-TBS-314 AC-TBS-075 100 mount/dispose cycles leave no live component-owned script instance")]
        public async Task Dispose_Cycles()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            for (int i = 0; i < 100; i++)
            {
                IRenderedComponent<SfTab<object>> cut = RenderDeclared();
                await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
            }
            Assert.Equal(module.Invocations.Count(i => i.Identifier == "init"), module.Invocations.Count(i => i.Identifier == "dispose"));
        }
    }
}
