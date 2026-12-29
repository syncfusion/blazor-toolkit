using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>Selection, binding, cancellation, dynamic updates, keyboard and focus.</summary>
    public class TabSelectionTests : TabTestBase
    {
        [Fact(DisplayName = "U-TBS-030 U-TBS-040 AC-TBS-011/015 click selects with Selecting (before state), state, bind, Selected; a parent index change selects without events")]
        public void Click_RunsEventOrder()
        {
            List<string> log = [];
            int bound = 0;
            IRenderedComponent<SfTab<object>> cut = null!;
            cut = RenderDeclared(p => p
                .Add(x => x.SelectedIndex, bound)
                .Add(x => x.Selecting, args => log.Add($"selecting {args.PreviousIndex}->{args.SelectingIndex} state {cut.Instance.CurrentIndex}"))
                .Add(x => x.SelectedIndexChanged, value => { bound = value; log.Add($"bind {value} state {cut.Instance.CurrentIndex}"); })
                .Add(x => x.Selected, args => log.Add($"selected {args.PreviousIndex}->{args.SelectedIndex}")));
            cut.FindAll("[role=tab]")[2].Click();
            Assert.Equal(["selecting 0->2 state 0", "bind 2 state 2", "selected 0->2"], log);
            Assert.Equal(2, bound);

            log.Clear();
            cut.Render(p => p.Add(x => x.SelectedIndex, 3));
            Assert.Equal("Delta", VisiblePanelText(cut));
            Assert.Empty(log);
        }

        [Fact(DisplayName = "U-TBS-032 controlled SelectedIndex stays authoritative when the parent does not accept the change")]
        public void Controlled_ParentWins()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.SelectedIndex, 1)
                .Add(x => x.SelectedIndexChanged, _ => { }));
            cut.FindAll("[role=tab]")[3].Click();
            cut.Render(p => p.Add(x => x.SelectedIndex, 1));
            Assert.Equal("Beta", VisiblePanelText(cut));
            Assert.Equal(["false", "true", "false", "false"], SelectedFlags(cut));
        }

        [Fact(DisplayName = "U-TBS-033 an equal external SelectedIndex update raises no event or bind callback")]
        public void EqualExternalUpdate_NoEvents()
        {
            int events = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.SelectedIndex, 2)
                .Add(x => x.SelectedIndexChanged, _ => events++)
                .Add(x => x.Selecting, _ => events++)
                .Add(x => x.Selected, _ => events++));
            cut.Render(p => p.Add(x => x.SelectedIndex, 2));
            Assert.Equal(0, events);
            Assert.Equal("Gamma", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-034 SelectedIndex becomes -1 when the bound collection becomes empty")]
        public void CollectionBecomesEmpty()
        {
            List<int> changes = [];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(Records(3), p => p.Add(x => x.SelectedIndex, 1).Add(x => x.SelectedIndexChanged, v => changes.Add(v)));
            cut.Render(p => p.Add(x => x.Items, new List<TabRecord>()));
            Assert.Empty(cut.FindAll("[role=tab]"));
            Assert.Equal(-1, cut.Instance.CurrentIndex);
            Assert.Equal([-1], changes);
        }

        [Fact(DisplayName = "U-TBS-041 U-TBS-042 I-TBS-007 AC-TBS-016 a parent handler cancelling Selecting changes nothing and suppresses Selected and bind")]
        public void Cancel_LeavesState()
        {
            int later = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Selecting, args => args.Cancel = true)
                .Add(x => x.SelectedIndexChanged, _ => later++)
                .Add(x => x.Selected, _ => later++));
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
            Assert.Equal("Alpha", VisiblePanelText(cut));
            Assert.Equal(0, later);
        }

        [Fact(DisplayName = "U-TBS-052 U-TBS-330 AC-TBS-011/013 disabled and already-selected tabs are no-ops; disabled state is exposed")]
        public void Disabled_And_Same_NoEvents()
        {
            int events = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Selecting, _ => events++)
                .Add(x => x.Selected, _ => events++)
                .Add(x => x.SelectedIndexChanged, _ => events++), Four(1));
            var disabled = cut.FindAll("[role=tab]")[1];
            Assert.Equal("true", disabled.GetAttribute("aria-disabled"));
            Assert.Contains("e-tab-disabled", disabled.ClassList);
            Assert.Null(cut.FindAll("[role=tab]")[0].GetAttribute("aria-disabled"));
            disabled.Click();
            cut.FindAll("[role=tab]")[0].Click();
            Assert.Equal(0, events);
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
        }

        [Fact(DisplayName = "U-TBS-331 Enter or Space on the already-selected tab raises no events and writes no URL or stored state")]
        public void SameTabKeys_NoSideEffects()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            var navigation = Services.GetRequiredService<NavigationManager>();
            navigation.NavigateTo("http://localhost/page");
            int events = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.UrlBinding, TabUrlBindingMode.Hash)
                .Add(x => x.StatePersistence, TabStatePersistence.Local)
                .Add(x => x.PersistenceKey, "same")
                .Add(x => x.Selecting, _ => events++)
                .Add(x => x.Selected, _ => events++));
            cut.WaitForAssertion(() => Assert.Equal("Alpha", VisiblePanelText(cut)));
            int writes = module.Invocations.Count(i => i.Identifier == "storageSet");
            // Enter and Space activate a native <button> through its click event.
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "Enter" });
            cut.FindAll("[role=tab]")[0].Click();
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = " " });
            cut.FindAll("[role=tab]")[0].Click();
            Assert.Equal(0, events);
            Assert.Equal("http://localhost/page", navigation.Uri);
            Assert.Equal(writes, module.Invocations.Count(i => i.Identifier == "storageSet"));
        }

        [Fact(DisplayName = "U-TBS-031 AC-TBS-017 @bind-SelectedItem follows user and parent changes")]
        public void BindSelectedItem_TwoWay()
        {
            List<TabRecord> items = Records();
            TabRecord? selected = items[1];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p
                .Add(x => x.SelectedItem, selected)
                .Add(x => x.SelectedItemChanged, value => selected = value));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));
            cut.FindAll("[role=tab]")[3].Click();
            Assert.Same(items[3], selected);
            cut.Render(p => p.Add(x => x.SelectedItem, items[2]));
            Assert.Equal("Tab 2 body", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-050 a controlled index naming a disabled tab normalizes to the first enabled tab")]
        public void ControlledDisabled_Normalizes()
        {
            List<int> changes = [];
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.SelectedIndex, 2)
                .Add(x => x.SelectedIndexChanged, value => changes.Add(value)), Four(0, 2));
            Assert.Equal([1], changes);
            Assert.Equal("Beta", VisiblePanelText(cut));
        }

        [Fact(DisplayName = "U-TBS-035 AC-TBS-014 an out-of-range controlled index normalizes once, logs a diagnostic, and raises no Selecting or Selected")]
        public void InvalidControlled_Normalizes()
        {
            List<string> logs = CaptureLogs();
            List<int> changes = [];
            int events = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.SelectedIndex, 9)
                .Add(x => x.SelectedIndexChanged, value => changes.Add(value))
                .Add(x => x.Selecting, _ => events++)
                .Add(x => x.Selected, _ => events++), Four(0));
            Assert.Equal([1], changes);
            Assert.Equal(0, events);
            Assert.Equal("Beta", VisiblePanelText(cut));
            Assert.Single(logs, message => message.Contains("normalized", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-TBS-140 U-TBS-141 U-TBS-142 U-TBS-145 I-TBS-006 AC-TBS-010 parent Items changes: insertion and other removals keep identity; selected removal goes to successor then predecessor")]
        public void DynamicUpdates_PreserveIdentity()
        {
            List<TabRecord> items = Records(3);
            int selecting = 0;
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items, p => p
                .Add(x => x.SelectedIndex, 1).Add(x => x.Selecting, _ => selecting++));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));

            List<TabRecord> after = [items[0], items[1], new("late", "Late"), items[2]];
            cut.Render(p => p.Add(x => x.Items, after));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));
            Assert.Equal(4, cut.FindAll("[role=tab]").Count);
            cut.Render(p => p.Add(x => x.Items, items));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));
            Assert.Equal(3, cut.FindAll("[role=tab]").Count);

            List<TabRecord> inserted = [new("new", "New"), .. items];
            cut.Render(p => p.Add(x => x.Items, inserted));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));
            Assert.Equal(2, cut.Instance.CurrentIndex);

            List<TabRecord> removed = [inserted[0], items[0], items[2]];
            cut.Render(p => p.Add(x => x.Items, removed));
            Assert.Equal("Tab 2 body", VisiblePanelText(cut));

            cut.Render(p => p.Add(x => x.Items, (List<TabRecord>)[inserted[0], items[0]]));
            Assert.Equal("Tab 0 body", VisiblePanelText(cut));
            Assert.Equal(0, selecting);
        }

        [Fact(DisplayName = "U-TBS-051 U-TBS-080 U-TBS-081 U-TBS-082 U-TBS-083 U-TBS-086 U-TBS-087 U-TBS-090 U-TBS-091 U-TBS-215 AC-TBS-018/026 arrows move focus and the roving stop only, wrap both ways, Home and End, disabled skipped")]
        public void Keyboard_MovesFocusOnly()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(null, Four(2));
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Beta", RovingTab(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Delta", RovingTab(cut));
            cut.FindAll("[role=tab]")[3].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal("Delta", RovingTab(cut));
            cut.FindAll("[role=tab]")[3].KeyDown(new KeyboardEventArgs { Key = "Home" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "End" });
            Assert.Equal("Delta", RovingTab(cut));
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
            Assert.Single(cut.FindAll("[role=tab]"), tab => tab.GetAttribute("tabindex") == "0");
        }

        [Fact(DisplayName = "SR-TBS-011 AC-TBS-018 an arrow key moves .NET focus to the next tab, but when the browser already focused it (tab.js) only the roving stop is updated")]
        public void Keyboard_BrowserMovedFocus_NotFocusedAgain()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");

            // tab.js moved focus to Gamma before .NET handled the key that came from Beta.
            cut.FindAll("[role=tab]")[2].Focus();
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Gamma", RovingTab(cut));
            Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
        }

        [Fact(DisplayName = "SR-TBS-001 the strip lays tabs and their actions out in grid columns so the tab list keeps a layout box")]
        public void Strip_UsesGridColumns()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            Assert.Equal("grid-template-columns:repeat(8,auto)", cut.Find(".e-tab-strip").GetAttribute("style"));
            Assert.Equal("order:2;grid-column:3", cut.FindAll(".e-tab-item-wrap")[1].GetAttribute("style"));
        }

        [Fact(DisplayName = "U-TBS-100 U-TBS-101 U-TBS-102 AC-TBS-019 under an inherited rtl direction Right moves to the previous tab, Left to the next, and the root takes the rtl layout")]
        public void Keyboard_Rtl()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [80, 80, 80, 80], true));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal("Beta", RovingTab(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Alpha", RovingTab(cut));
            Assert.Contains("e-tab-rtl", cut.Find("[data-testid=tab-root]").ClassList);
        }

        [Fact(DisplayName = "U-TBS-180 U-TBS-181 AC-TBS-030 FocusAsync completes without throwing before render and focuses the selected tab after render")]
        public async Task FocusAsync_Safe()
        {
            await using SfTab<object> unrendered = new();
            await unrendered.FocusAsync();
            Assert.Empty(JSInterop.Invocations);

            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.SelectedIndex, 2));
            await cut.InvokeAsync(() => cut.Instance.FocusAsync().AsTask());
            Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
            Assert.Equal("Gamma", RovingTab(cut));
        }

        [Fact(DisplayName = "U-TBS-096 the selected enabled tab is the initial tab stop")]
        public void InitialTabStop_IsSelected()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.SelectedIndex, 2));
            Assert.Equal("Gamma", RovingTab(cut));
            Assert.Equal(["-1", "-1", "0", "-1"], cut.FindAll("[role=tab]").Select(t => t.GetAttribute("tabindex")));
        }

        [Fact(DisplayName = "U-TBS-093 hidden and disabled tabs are absent from the roving sequence")]
        public void HiddenAndDisabled_NotRoving()
        {
            List<TabRecord> items = [new("a", "A"), new("b", "B", Off: true), new("c", "C", Shown: false), new("d", "D")];
            IRenderedComponent<SfTab<TabRecord>> cut = RenderBound(items);
            Assert.Equal(["A", "B", "D"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("D", RovingTab(cut));
            Assert.Equal("-1", cut.FindAll("[role=tab]")[1].GetAttribute("tabindex"));
        }

        [Fact(DisplayName = "AC-TBS-028 after a selection change the script re-checks whether the shown panel needs its own tab stop")]
        public void PanelTabStop_SyncedAfterSelection()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            int before = module.Invocations.Count(i => i.Identifier == "syncPanel");
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(before + 1, module.Invocations.Count(i => i.Identifier == "syncPanel"));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal(before + 1, module.Invocations.Count(i => i.Identifier == "syncPanel"));
        }

        [Fact(DisplayName = "U-TBS-182 U-TBS-208 AC-TBS-028 the panel is outside the roving sequence; hidden panels are out of the tab order and hidden from assistive technology")]
        public void Panel_TabIndex()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();
            var panels = cut.FindAll("[role=tabpanel]");
            Assert.Equal("0", panels[0].GetAttribute("tabindex"));
            Assert.All(panels.Skip(1), panel =>
            {
                Assert.True(panel.HasAttribute("hidden"));
                Assert.False(panel.HasAttribute("tabindex"));
            });
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Beta", RovingTab(cut));
            Assert.Equal("0", cut.FindAll("[role=tabpanel]")[0].GetAttribute("tabindex"));
            Assert.Empty(cut.FindAll("[role=tabpanel][tabindex='-1']"));
        }

        [Fact(DisplayName = "U-TBS-207 U-TBS-335 U-TBS-336 AC-TBS-025 Arrow, Home, End and Delete in a nested SfTab, and keys in a panel input, do not affect the parent")]
        public void Nested_IsIndependent()
        {
            RenderFragment inner = builder =>
            {
                builder.OpenComponent<SfTab<object>>(0);
                builder.AddAttribute(1, nameof(SfTab<object>.AriaLabel), "Inner");
                builder.AddAttribute(2, nameof(SfTab<object>.ChildContent), Declare(("i1", "One", false), ("i2", "Two", false), ("i3", "Three", false)));
                builder.AddAttribute(3, nameof(SfTab<object>.AllowClose), true);
                builder.CloseComponent();
                builder.OpenElement(3, "input");
                builder.AddAttribute(4, "id", "field");
                builder.CloseElement();
            };
            RenderFragment outer = builder =>
            {
                builder.OpenComponent<SfTabItem>(0);
                builder.AddAttribute(1, "Id", "o1");
                builder.AddAttribute(2, "Header", "Outer one");
                builder.AddAttribute(3, "ChildContent", inner);
                builder.CloseComponent();
                builder.OpenComponent<SfTabItem>(4);
                builder.AddAttribute(5, "Id", "o2");
                builder.AddAttribute(6, "Header", "Outer two");
                builder.CloseComponent();
            };
            IRenderedComponent<SfTab<object>> cut = Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "Outer").Add(x => x.AllowClose, true).Add(x => x.ChildContent, outer));
            var innerTabs = cut.FindAll("[aria-label=Inner] [role=tab]");
            innerTabs[0].KeyDown(new KeyboardEventArgs { Key = "End" });
            cut.FindAll("[aria-label=Inner] [role=tab]")[2].KeyDown(new KeyboardEventArgs { Key = "Home" });
            cut.FindAll("[aria-label=Inner] [role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "Delete" });
            Assert.Equal(2, cut.FindAll("[aria-label=Inner] [role=tab]").Count);
            Assert.Equal(2, cut.FindAll("[role=tablist][aria-label=Outer] > .e-tab-item-wrap > [role=tab]").Count);
            cut.FindAll("[aria-label=Inner] [role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            cut.FindAll("[aria-label=Inner] [role=tab]")[1].Click();
            // No ancestor of panel content listens for keys, so a key typed in the input cannot reach the outer tabs.
            Assert.Throws<MissingEventHandlerException>(() => cut.Find("#field").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }));
            var outerTabs = cut.FindAll("[role=tablist][aria-label=Outer] > .e-tab-item-wrap > [role=tab]");
            Assert.Equal("true", outerTabs[0].GetAttribute("aria-selected"));
            Assert.Equal("0", outerTabs[0].GetAttribute("tabindex"));
            Assert.Equal("true", cut.FindAll("[aria-label=Inner] [role=tab]")[1].GetAttribute("aria-selected"));
        }

        [Fact(DisplayName = "U-TBS-200 U-TBS-218 AC-TBS-047 LoadOnDemand mounts only activated content; false mounts all and KeepAlive=false unmounts after the first switch")]
        public void LoadOnDemand()
        {
            IRenderedComponent<SfTab<object>> lazy = RenderDeclared();
            Assert.Equal(["Alpha"], lazy.FindAll(".probe").Select(p => p.GetAttribute("data-name")));
            IRenderedComponent<SfTab<object>> eager = RenderDeclared(p => p.Add(x => x.LoadOnDemand, false));
            Assert.Equal(4, eager.FindAll(".probe").Count);
            eager.FindAll("[role=tab]")[1].Click();
            Assert.Equal(["Beta"], eager.FindAll(".probe").Select(p => p.GetAttribute("data-name")));
        }

        [Fact(DisplayName = "U-TBS-201 U-TBS-206 U-TBS-212 U-TBS-315 AC-TBS-048 KeepAlive keeps visited panel state under hidden shells and never mounts unvisited panels")]
        public void KeepAlive()
        {
            IRenderedComponent<SfTab<object>> off = RenderDeclared();
            string first = off.Find(".probe").GetAttribute("data-instance")!;
            off.FindAll("[role=tab]")[1].Click();
            off.FindAll("[role=tab]")[0].Click();
            Assert.NotEqual(first, off.Find(".probe").GetAttribute("data-instance"));

            IRenderedComponent<SfTab<object>> on = RenderDeclared(p => p.Add(x => x.KeepAlive, true));
            string kept = on.Find("[data-name=Alpha]").GetAttribute("data-instance")!;
            on.FindAll("[role=tab]")[1].Click();
            Assert.Equal(2, on.FindAll(".probe").Count);
            on.FindAll("[role=tab]")[0].Click();
            Assert.Equal(kept, on.Find("[data-name=Alpha]").GetAttribute("data-instance"));
            Assert.Empty(on.FindAll("[data-name=Gamma]"));
            Assert.True(on.Find("[data-name=Beta]").ParentElement!.HasAttribute("hidden"));
        }

        [Fact(DisplayName = "U-TBS-293 a cancelled Selecting prevents swipe navigation")]
        public async Task Swipe_Cancellable()
        {
            int selected = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Selecting, args => args.Cancel = true)
                .Add(x => x.Selected, _ => selected++));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-80, 0));
            Assert.Equal("Alpha", VisiblePanelText(cut));
            Assert.Equal(0, selected);
        }

        [Fact(DisplayName = "U-TBS-290 U-TBS-292 U-TBS-294 U-TBS-295 U-TBS-337 U-TBS-338 AC-TBS-052/053/054 swipe thresholds, one enabled step, disabled skip, no wrap and RTL")]
        public async Task Swipe_Rules()
        {
            int selecting = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Selecting, _ => selecting++), Four(1));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-47, 0));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-60, 41));
            Assert.Equal(0, selecting);
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(48, 0));
            Assert.Equal(0, selecting);
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-48, 32));
            Assert.Equal("Gamma", VisiblePanelText(cut));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-80, 0));
            Assert.Equal("Delta", VisiblePanelText(cut));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-80, 0));
            Assert.Equal(2, selecting);

            await cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [80, 80, 80, 80], true));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(80, 0));
            Assert.Equal("Delta", VisiblePanelText(cut));
            await cut.InvokeAsync(() => cut.Instance.ApplySwipeAsync(-80, 0));
            Assert.Equal("Gamma", VisiblePanelText(cut));
        }
    }
}
