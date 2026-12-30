using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    /// <summary>FEAT-0003 R7–R9: orientation-aware layout, keyboard, popup placement and run-time changes.</summary>
    public class TabOrientationTests : TabTestBase
    {
        [Theory(DisplayName = "FEAT-0003 R8.2 Left and Right move with ArrowUp/ArrowDown and wrap; ArrowLeft/ArrowRight do nothing")]
        [InlineData(TabOrientation.Left, false)]
        [InlineData(TabOrientation.Right, false)]
        [InlineData(TabOrientation.Left, true)]
        [InlineData(TabOrientation.Right, true)]
        public void Vertical_ArrowUpDown(TabOrientation orientation, bool rtl)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Orientation, orientation));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [44, 44, 44, 44], rtl));

            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("Beta", RovingTab(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
            Assert.Equal("Delta", RovingTab(cut));
            cut.FindAll("[role=tab]")[3].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal("Alpha", RovingTab(cut));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "End" });
            Assert.Equal("Delta", RovingTab(cut));
            cut.FindAll("[role=tab]")[3].KeyDown(new KeyboardEventArgs { Key = "Home" });
            Assert.Equal("Alpha", RovingTab(cut));
            Assert.Equal(["true", "false", "false", "false"], SelectedFlags(cut));
        }

        [Fact(DisplayName = "FEAT-0003 R8.1 Bottom keeps the horizontal keys, mirrored in RTL, and ignores ArrowUp/ArrowDown")]
        public void Bottom_HorizontalKeys()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Orientation, TabOrientation.Bottom));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
            Assert.Equal("Beta", RovingTab(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal("Beta", RovingTab(cut));

            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(800, 48, [80, 80, 80, 80], true));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
            Assert.Equal("Gamma", RovingTab(cut));
        }

        [Theory(DisplayName = "FEAT-0003 R8.3 Enter and Space select the focused tab in every orientation")]
        [InlineData(TabOrientation.Top, "ArrowRight")]
        [InlineData(TabOrientation.Bottom, "ArrowRight")]
        [InlineData(TabOrientation.Left, "ArrowDown")]
        [InlineData(TabOrientation.Right, "ArrowDown")]
        public void EnterSpace_Select(TabOrientation orientation, string nextKey)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Orientation, orientation));
            cut.FindAll("[role=tab]")[0].KeyDown(new KeyboardEventArgs { Key = nextKey });
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(["false", "true", "false", "false"], SelectedFlags(cut));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = nextKey });
            cut.FindAll("[role=tab]")[2].Click();
            Assert.Equal(["false", "false", "true", "false"], SelectedFlags(cut));
        }

        [Theory(DisplayName = "FEAT-0003 R8.2 Alt+Shift+ArrowUp/ArrowDown reorders a vertical tablist")]
        [InlineData(TabOrientation.Left)]
        [InlineData(TabOrientation.Right)]
        public void Vertical_KeyboardReorder(TabOrientation orientation)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Orientation, orientation)
                .Add(x => x.AllowReorder, true));

            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true, ShiftKey = true });
            Assert.Equal(["Alpha", "Gamma", "Beta", "Delta"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            cut.FindAll("[role=tab]")[2].KeyDown(new KeyboardEventArgs { Key = "ArrowUp", AltKey = true, ShiftKey = true });
            Assert.Equal(Headers, cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true, ShiftKey = true });
            Assert.Equal(Headers, cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
        }

        [Fact(DisplayName = "FEAT-0003 R7.2 A vertical strip lays one tab per grid row with its actions in the next column")]
        public void Vertical_GridRows()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Orientation, TabOrientation.Left)
                .Add(x => x.AllowClose, true));

            Assert.Equal("grid-template-columns:auto auto;grid-template-rows:repeat(4,auto)", cut.Find(".e-tab-strip").GetAttribute("style"));
            Assert.Equal("order:2;grid-row:2;grid-column:1", cut.FindAll(".e-tab-item-wrap")[1].GetAttribute("style"));
            Assert.Equal("order:3;grid-row:2;grid-column:2", cut.FindAll(".e-tab-action-wrap")[1].GetAttribute("style"));
        }

        [Theory(DisplayName = "FEAT-0003 R7.4 The More tabs popup opens toward the panels for each orientation, mirrored in RTL")]
        [InlineData(TabOrientation.Top, false, PopupPlacement.BottomEnd)]
        [InlineData(TabOrientation.Bottom, false, PopupPlacement.TopEnd)]
        [InlineData(TabOrientation.Left, false, PopupPlacement.RightStart)]
        [InlineData(TabOrientation.Right, false, PopupPlacement.LeftStart)]
        [InlineData(TabOrientation.Top, true, PopupPlacement.BottomEnd)]
        [InlineData(TabOrientation.Bottom, true, PopupPlacement.TopEnd)]
        [InlineData(TabOrientation.Left, true, PopupPlacement.LeftStart)]
        [InlineData(TabOrientation.Right, true, PopupPlacement.RightStart)]
        public void PopupPlacement_ByOrientation(TabOrientation orientation, bool rtl, PopupPlacement expected)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.OverflowMode, TabOverflowMode.Popup)
                .Add(x => x.Orientation, orientation));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], rtl));

            SfPopup popup = cut.FindComponent<SfPopup>().Instance;
            Assert.Equal(expected, popup.Placement);
            Assert.Equal(PopupCollision.FlipFit, popup.Collision);
            Assert.Equal(PopupCollisionBoundary.ClippingAncestors, popup.CollisionBoundary);
        }

        [Fact(DisplayName = "FEAT-0003 R9.1 R9.2 Changing Orientation at run time keeps selection, pins, mounted panels and focus, closes the popup and adds no listeners")]
        public void RuntimeChange_KeepsState()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.OverflowMode, TabOverflowMode.Popup)
                .Add(x => x.AllowPin, true)
                .Add(x => x.KeepAlive, true));
            cut.InvokeAsync(() => cut.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            cut.FindAll("[role=tab]")[1].Click();
            cut.Find("[data-testid=tab-pin]").Click();
            string pinnedBefore = string.Join(",", cut.FindAll("[data-testid=tab-pin]").Select(b => b.GetAttribute("aria-pressed")));
            string betaProbe = cut.Find(".probe[data-name=Beta]").GetAttribute("data-instance")!;
            cut.Find(".e-tab-overflow-button").Click();
            cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SfPopup>().Instance.Visible));
            int inits = module.Invocations.Count(i => i.Identifier == "init");
            int measures = module.Invocations.Count(i => i.Identifier == "measure");

            cut.Render(p => p.Add(x => x.Orientation, TabOrientation.Left));

            Assert.Equal("vertical", cut.Find("[role=tablist]").GetAttribute("aria-orientation"));
            Assert.Equal("Beta", cut.FindAll("[role=tab]").Single(t => t.GetAttribute("aria-selected") == "true").TextContent.Trim());
            Assert.Equal("Beta", VisiblePanelText(cut));
            Assert.Equal(betaProbe, cut.Find(".probe[data-name=Beta]").GetAttribute("data-instance"));
            Assert.Equal(pinnedBefore, string.Join(",", cut.FindAll("[data-testid=tab-pin]").Select(b => b.GetAttribute("aria-pressed"))));
            Assert.Equal("Beta", RovingTab(cut));
            cut.WaitForAssertion(() => Assert.False(cut.FindComponent<SfPopup>().Instance.Visible));
            Assert.Equal(inits, module.Invocations.Count(i => i.Identifier == "init"));
            cut.WaitForAssertion(() => Assert.True(module.Invocations.Count(i => i.Identifier == "measure") > measures));
        }
    }
}
