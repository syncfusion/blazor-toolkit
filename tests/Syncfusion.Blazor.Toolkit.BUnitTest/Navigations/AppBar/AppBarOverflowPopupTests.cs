using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit.Tests;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    /// <summary>FEAT-0003 R3: the AppBar overflow menu is hosted by SfPopup in an interactive render.</summary>
    [Collection(AppBarEnvironmentCollection.Name)]
    public sealed class AppBarOverflowPopupTests : BunitTestContext
    {
        private const string ScriptPath = "./_content/Syncfusion.Blazor.Toolkit/scripts/appbar.js";
        private const string PopupModulePath = "./_content/Syncfusion.Blazor.Toolkit/scripts/popup.js";

        private readonly BunitJSModuleInterop _module;
        private readonly BunitJSModuleInterop _popupModule;

        public AppBarOverflowPopupTests()
        {
            _module = JSInterop.SetupModule(ScriptPath);
            _module.Mode = JSRuntimeMode.Loose;
            _popupModule = JSInterop.SetupModule(PopupModulePath);
            _popupModule.Mode = JSRuntimeMode.Loose;
            _popupModule.Setup<string>("position", _ => true).SetResult("{\"status\":\"ok\",\"placement\":\"BottomStart\",\"sequence\":0}");
        }

        private AppBarOverflowInterop Host()
        {
            JSRuntimeInvocation invocation = Assert.Single(_module.Invocations, i => i.Identifier == "initializeOverflow");
            return Assert.IsType<DotNetObjectReference<AppBarOverflowInterop>>(invocation.Arguments[2]).Value;
        }

        private PopupInterop PopupCallbacks()
        {
            object? reference = _popupModule.Invocations["attach"][^1].Arguments[2];
            return Assert.IsType<DotNetObjectReference<PopupInterop>>(reference).Value;
        }

        [Fact(DisplayName = "FEAT-0003 R3.1 The overflow menu is the stable child of an SfPopup anchored to the toggle")]
        public void MenuIsHostedBySfPopup()
        {
            IRenderedComponent<SfAppBar> cut = Render<SfAppBar>(p => p.Add(x => x.Id, "bar"));

            SfPopup popup = cut.FindComponent<SfPopup>().Instance;
            Assert.False(popup.Visible);
            Assert.Equal(PopupAnchorKind.Element, popup.Anchor!.Kind);
            Assert.Equal(PopupPlacement.BottomStart, popup.Placement);
            Assert.Equal(PopupCollision.None, popup.Collision);
            Assert.Equal(PopupCollisionBoundary.ClippingAncestors, popup.CollisionBoundary);
            Assert.Equal(PopupRenderMode.Inline, popup.RenderMode);
            Assert.Equal(PopupContentMode.KeepMounted, popup.ContentMode);
            Assert.True(popup.DismissOnOutsideClick);
            Assert.False(popup.CloseOnEscape);
            Assert.Null(popup.Role);

            AngleSharp.Dom.IElement menu = cut.Find("#bar-overflow-menu");
            Assert.Equal("menu", menu.GetAttribute("role"));
            Assert.False(menu.HasAttribute("hidden"));
            Assert.NotNull(menu.Closest("[data-testid=popup-root]"));
            Assert.Empty(cut.FindAll("[data-appbar-overflow-layer]"));

            // The script is started once, after the hosted menu is in the DOM, with the .NET callbacks.
            Assert.NotNull(Host());
        }

        [Fact(DisplayName = "FEAT-0003 R3.1 A bottom bar opens its overflow menu above the toggle")]
        public void BottomBarOpensAbove()
        {
            IRenderedComponent<SfAppBar> cut = Render<SfAppBar>(p => p.Add(x => x.Position, AppBarPosition.Bottom));

            Assert.Equal(PopupPlacement.TopStart, cut.FindComponent<SfPopup>().Instance.Placement);
        }

        [Fact(DisplayName = "FEAT-0003 R3.1 The script opens and closes the popup; focus moves in after Opened")]
        public async Task ScriptOpensAndClosesPopup()
        {
            IRenderedComponent<SfAppBar> cut = Render<SfAppBar>();
            AppBarOverflowInterop host = Host();

            await cut.InvokeAsync(() => host.SetOverflowOpen(true));
            cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SfPopup>().Instance.Visible));
            cut.WaitForAssertion(() => Assert.Single(_module.Invocations, i => i.Identifier == "focusOverflowMenu"));
            await cut.InvokeAsync(host.UpdateOverflowPosition);

            await cut.InvokeAsync(() => host.SetOverflowOpen(false));
            cut.WaitForAssertion(() => Assert.False(cut.FindComponent<SfPopup>().Instance.Visible));
            Assert.Empty(_module.Invocations.Where(i => i.Identifier == "closeOverflowFromHost"));
        }

        [Fact(DisplayName = "FEAT-0003 R3.4 An outside press closes the popup and tells the script to restore focus")]
        public async Task OutsidePressClosesThroughScript()
        {
            IRenderedComponent<SfAppBar> cut = Render<SfAppBar>();
            AppBarOverflowInterop host = Host();
            await cut.InvokeAsync(() => host.SetOverflowOpen(true));
            cut.WaitForAssertion(() => Assert.True(cut.FindComponent<SfPopup>().Instance.Visible));

            await cut.InvokeAsync(() => PopupCallbacks().OnDismissRequested("OutsideClick"));

            cut.WaitForAssertion(() => Assert.False(cut.FindComponent<SfPopup>().Instance.Visible));
            Assert.Single(_module.Invocations, i => i.Identifier == "closeOverflowFromHost");
        }

        [Fact(DisplayName = "FEAT-0003 R4.2 Disposal detaches the overflow script and ignores late script callbacks")]
        public async Task DisposalReleasesOverflow()
        {
            IRenderedComponent<SfAppBar> cut = Render<SfAppBar>();
            AppBarOverflowInterop host = Host();

            await cut.Instance.DisposeAsync();

            Assert.Single(_module.Invocations, i => i.Identifier == "detachOverflow");
            await host.SetOverflowOpen(true);
            await host.UpdateOverflowPosition();
        }
    }
}
