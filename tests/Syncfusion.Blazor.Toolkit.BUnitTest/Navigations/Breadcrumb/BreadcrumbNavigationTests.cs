using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>Activation, cancellation, navigation and disabled behavior (step 8, TBC-AC-005).</summary>
    public class BreadcrumbNavigationTests : BreadcrumbTestBase
    {
        private BunitNavigationManager Nav => Services.GetRequiredService<BunitNavigationManager>();

        private static List<BreadcrumbItem> Trail()
        {
            return
            [
                new BreadcrumbItem { Text = "Home", Url = "/home" },
                new BreadcrumbItem { Text = "Docs", Url = "/docs" },
                new BreadcrumbItem { Text = "App", ItemKey = "app" },
                new BreadcrumbItem { Text = "Page", Url = "/page" },
            ];
        }

        private IRenderedComponent<SfBreadcrumb> RenderTrail(Action<ComponentParameterCollectionBuilder<SfBreadcrumb>>? more = null)
        {
            return RenderData(Trail(), p =>
            {
                p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None);
                more?.Invoke(p);
            });
        }

        [Fact(DisplayName = "U-TBC-041 EnableNavigation true renders anchors and navigates eligible ancestors (TBC-AC-005)")]
        public void EnableNavigation_UsesAnchors()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail();
            IElement home = cut.Find("#sf-breadcrumb-1-item-0");
            Assert.Equal("A", home.TagName);
            Assert.Equal("/home", home.GetAttribute("href"));
            home.Click();
            Assert.EndsWith("/home", Nav.Uri, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "U-TBC-042 EnableNavigation false renders buttons and never navigates")]
        public void EnableNavigationFalse_NoNavigation()
        {
            string start = Nav.Uri;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p.Add(c => c.EnableNavigation, false));
            IElement home = cut.Find("#sf-breadcrumb-1-item-0");
            Assert.Equal("BUTTON", home.TagName);
            Assert.Equal("button", home.GetAttribute("type"));
            home.Click();
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-043 OnItemClick receives the item and zero-based index; IsActiveItem only for the active item (U-TBC-044)")]
        public void OnItemClick_Args()
        {
            List<BreadcrumbItemClickEventArgs> calls = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.EnableActiveItemNavigation, true)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs e) => { calls.Add(e); e.Cancel = true; }));
            cut.Find("#sf-breadcrumb-1-item-1").Click();
            cut.Find("#sf-breadcrumb-1-item-3").Click();
            Assert.Equal(2, calls.Count);
            Assert.Equal("Docs", calls[0].Item.Text);
            Assert.Equal(1, calls[0].Index);
            Assert.False(calls[0].IsActiveItem);
            Assert.Equal(3, calls[1].Index);
            Assert.True(calls[1].IsActiveItem);
        }

        [Fact(DisplayName = "U-TBC-134 repeated unbound activation reports the newly active item")]
        public async Task RepeatedUnboundActivation_UpdatesIsActiveItem()
        {
            List<bool> activeStates = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.EnableNavigation, false)
                .Add(c => c.EnableActiveItemNavigation, true)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs e) => activeStates.Add(e.IsActiveItem)));

            IElement docs = cut.Find("#sf-breadcrumb-1-item-1");
            await docs.ClickAsync(new MouseEventArgs());
            await cut.Find("#sf-breadcrumb-1-item-1").ClickAsync(new MouseEventArgs());

            Assert.Equal([false, true], activeStates);
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));
        }

        [Fact(DisplayName = "U-TBC-045 an asynchronous OnItemClick that sets Cancel prevents ActiveItemChanged and navigation (I-TBC-011)")]
        public async Task AsyncCancel_StopsLaterSteps()
        {
            string start = Nav.Uri;
            int changed = 0;
            int clicks = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.ActiveItemChanged, (string? _) => changed++)
                .Add(c => c.OnItemClick, async (BreadcrumbItemClickEventArgs e) =>
                {
                    clicks++;
                    await Task.Yield();
                    e.Cancel = true;
                }));
            await cut.Find("#sf-breadcrumb-1-item-0").ClickAsync(new MouseEventArgs());
            Assert.Equal(1, clicks);
            Assert.Equal(0, changed);
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-046 OnItemClick runs before ActiveItemChanged, which runs before navigation")]
        public void Order_ClickChangedNavigate()
        {
            List<string> order = [];
            Nav.LocationChanged += (_, _) => order.Add("navigate");
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => order.Add("click"))
                .Add(c => c.ActiveItemChanged, (string? v) => order.Add("changed:" + v)));
            cut.Find("#sf-breadcrumb-1-item-1").Click();
            Assert.Equal(["click", "changed:/docs", "navigate"], order);
        }

        [Fact(DisplayName = "U-TBC-046 a NavigateTo exception for an invalid Url propagates unchanged")]
        public void InvalidUrl_Propagates()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(
                [new BreadcrumbItem { Text = "bad", Url = "http://[::1" }, new BreadcrumbItem { Text = "x" }],
                p => p.Add(c => c.OverflowMode, BreadcrumbOverflowMode.None));
            _ = Assert.ThrowsAny<Exception>(() => cut.Find("#sf-breadcrumb-1-item-0").Click());
        }

        [Fact(DisplayName = "U-TBC-046 an OnItemClick exception propagates and skips ActiveItemChanged and navigation")]
        public void ClickThrows_Propagates()
        {
            string start = Nav.Uri;
            int changed = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.ActiveItemChanged, (string? _) => changed++)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => throw new InvalidOperationException("boom")));
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => cut.Find("#sf-breadcrumb-1-item-0").Click());
            Assert.Equal("boom", ex.Message);
            Assert.Equal(0, changed);
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-046 modified and non-primary clicks stay native: no callback, no state change, no NavigateTo")]
        public void ModifiedClick_Native()
        {
            string start = Nav.Uri;
            int clicks = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p.Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => clicks++));
            IElement home = cut.Find("#sf-breadcrumb-1-item-0");
            home.Click(new MouseEventArgs { CtrlKey = true });
            home.Click(new MouseEventArgs { MetaKey = true });
            home.Click(new MouseEventArgs { ShiftKey = true });
            home.Click(new MouseEventArgs { Button = 1 });
            Assert.Equal(0, clicks);
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-047 EnableActiveItemNavigation false keeps the active item a non-navigable span")]
        public void ActiveItem_NotNavigable()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail();
            IElement page = cut.Find("#sf-breadcrumb-1-item-3");
            Assert.Equal("SPAN", page.TagName);
            Assert.Equal("page", page.GetAttribute("aria-current"));
            Assert.Null(page.GetAttribute("href"));
        }

        [Fact(DisplayName = "U-TBC-048 EnableActiveItemNavigation true makes the active Url a link that navigates")]
        public void ActiveItem_Navigable()
        {
            int changed = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.EnableActiveItemNavigation, true)
                .Add(c => c.ActiveItemChanged, (string? _) => changed++));
            IElement page = cut.Find("#sf-breadcrumb-1-item-3");
            Assert.Equal("A", page.TagName);
            Assert.Equal("page", page.GetAttribute("aria-current"));
            page.Click();
            Assert.EndsWith("/page", Nav.Uri, StringComparison.Ordinal);
            Assert.Equal(0, changed);
        }

        [Fact(DisplayName = "U-TBC-049 disabled items render no link or button and raise no callback")]
        public void DisabledItem_Inert()
        {
            int clicks = 0;
            List<BreadcrumbItem> items = Trail();
            items[1].Disabled = true;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(items, p => p
                .Add(c => c.OverflowMode, BreadcrumbOverflowMode.None)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => clicks++));
            IElement docs = cut.Find("#sf-breadcrumb-1-item-1");
            Assert.Equal("SPAN", docs.TagName);
            Assert.Equal("true", docs.GetAttribute("aria-disabled"));
            Assert.Null(docs.GetAttribute("href"));
            Assert.Null(docs.GetAttribute("tabindex"));
            Assert.Throws<MissingEventHandlerException>(() => docs.Click());
            Assert.Equal(0, clicks);
        }

        [Fact(DisplayName = "U-TBC-050 root Disabled blocks every callback, navigation and the overflow trigger")]
        public void RootDisabled_BlocksAll()
        {
            int clicks = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(5), p => p
                .Add(c => c.Disabled, true)
                .Add(c => c.MaxItems, 2)
                .Add(c => c.OverflowMode, BreadcrumbOverflowMode.Collapsed)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => clicks++));
            Assert.Empty(cut.FindAll("ol:not(.e-breadcrumb-measure) a"));
            Assert.All(cut.FindAll("ol:not(.e-breadcrumb-measure) .e-breadcrumb-content"), e => Assert.Equal("true", e.GetAttribute("aria-disabled")));
            IElement trigger = cut.Find("#sf-breadcrumb-1-overflow");
            Assert.Equal("true", trigger.GetAttribute("aria-disabled"));
            Assert.Equal("-1", trigger.GetAttribute("tabindex"));
            trigger.Click();
            Assert.Equal("false", cut.Find("#sf-breadcrumb-1-overflow").GetAttribute("aria-expanded"));
            Assert.Equal(0, clicks);
            Assert.Contains("e-disabled", cut.Find("nav").ClassName);
        }

        [Fact(DisplayName = "U-TBC-040 @bind-ActiveItem: selection reports the new value; initial resolution raises nothing")]
        public void BindActiveItem()
        {
            List<string?> values = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p.Add(c => c.ActiveItemChanged, (string? v) => values.Add(v)));
            Assert.Empty(values);
            cut.Find("#sf-breadcrumb-1-item-1").Click();
            Assert.Equal(["/docs"], values);
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-3").GetAttribute("aria-current"));
            cut.Render(p => p.Add(c => c.ActiveItem, "/docs"));
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3"));
        }

        [Fact(DisplayName = "U-TBC-177 navigation-disabled ActiveItem binding updates the parent and truncates the rerendered path")]
        public void BindActiveItemWithoutNavigation_UpdatesSelectionAndKeepsLocation()
        {
            string start = Nav.Uri;
            string? activeItem = "/page";
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.EnableNavigation, false)
                .Add(c => c.ActiveItem, activeItem)
                .Add(c => c.ActiveItemChanged, (string? value) => activeItem = value));

            cut.Find("#sf-breadcrumb-1-item-0").Click();
            Assert.Equal("/home", activeItem);
            Assert.Equal(start, Nav.Uri);

            cut.Render(p => p.Add(c => c.ActiveItem, activeItem));

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-0").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-1"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-2"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3"));
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-178 an unbound explicit ActiveItem becomes the selected item without navigation")]
        public async Task OneWayActiveItem_UpdatesInternallyWithoutNavigation()
        {
            string start = Nav.Uri;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.ActiveItem, "/page")
                .Add(c => c.EnableNavigation, false));

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-3").GetAttribute("aria-current"));
            await cut.Find("#sf-breadcrumb-1-item-1").ClickAsync(new MouseEventArgs());

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3"));
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-179 an unbound blank ActiveItem defaults to last, then activation updates the path")]
        public async Task OneWayBlankActiveItem_UpdatesInternallyWithoutNavigation()
        {
            string start = Nav.Uri;
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p.Add(c => c.EnableNavigation, false));

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-3").GetAttribute("aria-current"));
            await cut.Find("#sf-breadcrumb-1-item-1").ClickAsync(new MouseEventArgs());

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-2"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3"));
            Assert.Equal(start, Nav.Uri);
        }

        [Fact(DisplayName = "U-TBC-180 a changed parent ActiveItem replaces the unbound internal selection")]
        public async Task ParentActiveItemChange_ResetsInternalSelection()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.ActiveItem, "/page")
                .Add(c => c.EnableNavigation, false));

            await cut.Find("#sf-breadcrumb-1-item-1").ClickAsync(new MouseEventArgs());
            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-1").GetAttribute("aria-current"));

            cut.Render(p => p.Add(c => c.ActiveItem, "app"));

            Assert.Equal("page", cut.Find("#sf-breadcrumb-1-item-2").GetAttribute("aria-current"));
            Assert.Empty(cut.FindAll("#sf-breadcrumb-1-item-3"));
        }

        [Fact(DisplayName = "U-TBC-052 a Urlless item with OnItemClick is an app-handled button reporting its key (U-TBC-130)")]
        public void AppHandledButton()
        {
            List<string?> values = [];
            IRenderedComponent<SfBreadcrumb> cut = RenderTrail(p => p
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs _) => { })
                .Add(c => c.ActiveItemChanged, (string? v) => values.Add(v)));
            IElement app = cut.Find("#sf-breadcrumb-1-item-2");
            Assert.Equal("BUTTON", app.TagName);
            app.Click();
            Assert.Equal(["app"], values);
        }

        [Fact(DisplayName = "I-TBC-012 static SSR renders plain links and invokes no JavaScript (B-TBC-002)")]
        public async Task StaticSsr_PlainLinks()
        {
            string html = await StaticHtmlRenderer.RenderAsync<SfBreadcrumb>(new Dictionary<string, object?>
            {
                [nameof(SfBreadcrumb.DataSource)] = Trail(),
                [nameof(SfBreadcrumb.OverflowMode)] = BreadcrumbOverflowMode.None,
            });
            Assert.Contains("<nav", html, StringComparison.Ordinal);
            Assert.Contains("href=\"/home\"", html, StringComparison.Ordinal);
            Assert.Contains("href=\"/docs\"", html, StringComparison.Ordinal);
            Assert.Contains("aria-current=\"page\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("e-breadcrumb-measure", html, StringComparison.Ordinal);
        }
    }
}
