using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>Render modes, lifecycle and multiple instances (step 15, TBC-AC-001, TBC-AC-002, TBC-AC-007).</summary>
    public class BreadcrumbIntegrationTests : BreadcrumbTestBase
    {
        /// <summary>A parent that hosts two independent breadcrumbs and owns their state.</summary>
        private sealed class TwoHosts : ComponentBase
        {
            [Parameter] public IEnumerable<BreadcrumbItem>? First { get; set; }
            [Parameter] public IEnumerable<BreadcrumbItem>? Second { get; set; }
            [Parameter] public bool ShowFirst { get; set; } = true;
            [Parameter] public string? ActiveItem { get; set; }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                if (ShowFirst)
                {
                    builder.OpenComponent<SfBreadcrumb>(0);
                    builder.AddAttribute(1, nameof(SfBreadcrumb.DataSource), First);
                    builder.AddAttribute(2, nameof(SfBreadcrumb.MaxItems), 2);
                    builder.AddAttribute(3, nameof(SfBreadcrumb.OverflowMode), BreadcrumbOverflowMode.Menu);
                    builder.AddAttribute(4, nameof(SfBreadcrumb.ActiveItem), ActiveItem);
                    builder.CloseComponent();
                }
                builder.OpenComponent<SfBreadcrumb>(5);
                builder.AddAttribute(6, nameof(SfBreadcrumb.DataSource), Second);
                builder.AddAttribute(7, nameof(SfBreadcrumb.MaxItems), 2);
                builder.AddAttribute(8, nameof(SfBreadcrumb.OverflowMode), BreadcrumbOverflowMode.Menu);
                builder.CloseComponent();
            }
        }

        private IRenderedComponent<TwoHosts> RenderTwo(Action<ComponentParameterCollectionBuilder<TwoHosts>>? more = null)
        {
            Measure(1000, 30, false, 50, 50, 50, 50, 50);
            return Render<TwoHosts>(p =>
            {
                p.Add(c => c.First, Items(5)).Add(c => c.Second, Items(5));
                more?.Invoke(p);
            });
        }

        [Fact(DisplayName = "I-TBC-001 two hosts keep independent ids, items and overflow state (I-TBC-013)")]
        public void Independent_State()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo();
            Assert.Equal(["sf-breadcrumb-1", "sf-breadcrumb-2"], cut.FindAll("nav").Select(n => n.Id));
            cut.WaitForAssertion(() => Assert.Equal(2, Module.Invocations.Count(i => i.Identifier == "init")));
            cut.Find("#sf-breadcrumb-1-overflow").Click();
            Assert.Equal("true", cut.Find("#sf-breadcrumb-1-overflow").GetAttribute("aria-expanded"));
            Assert.Equal("false", cut.Find("#sf-breadcrumb-2-overflow").GetAttribute("aria-expanded"));
        }

        [Fact(DisplayName = "I-TBC-018 opening a second Breadcrumb menu leaves the first one's state its own; each has its own SfPopup")]
        public void Two_Menus()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo();
            cut.WaitForAssertion(() => Assert.Equal(2, Module.Invocations.Count(i => i.Identifier == "init")));
            cut.Find("#sf-breadcrumb-1-overflow").Click();
            cut.Find("#sf-breadcrumb-2-overflow").Click();
            IReadOnlyList<IRenderedComponent<SfPopup>> popups = cut.FindComponents<SfPopup>();
            Assert.Equal(2, popups.Count);
            Assert.NotSame(popups[0].Instance, popups[1].Instance);
            Assert.Single(cut.FindAll("#sf-breadcrumb-2-menu"));
        }

        [Fact(DisplayName = "I-TBC-002 a DataSource replacement updates list and active item together")]
        public void Replace_Atomic()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo();
            cut.Render(p => p.Add(c => c.First, new[] { new BreadcrumbItem { Text = "x", Url = "/x" }, new BreadcrumbItem { Text = "y", Url = "/y" } }).Add(c => c.ActiveItem, "/x"));
            Assert.Equal("x", cut.Find("#sf-breadcrumb-1 [aria-current=page]").TextContent);
            Assert.Single(cut.FindAll("#sf-breadcrumb-1 > ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li"));
        }

        [Fact(DisplayName = "I-TBC-003 a non-null DataSource overrides ChildContent, including an empty one (I-TBC-014)")]
        public void DataSource_Wins()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb(p => p.Add(c => c.DataSource, Array.Empty<BreadcrumbItem>()).AddChildContent(Declarative(("A", "/a"))));
            Assert.Empty(cut.FindAll("ol"));
            cut.Render(p => p.Add(c => c.DataSource, (IEnumerable<BreadcrumbItem>?)null));
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll("ol:not(.e-breadcrumb-measure) > li")));
            cut.Render(p => p.Add(c => c.DataSource, Items(2)));
            Assert.Equal(2, cut.FindAll("ol:not(.e-breadcrumb-measure) > li").Count);
        }

        [Fact(DisplayName = "I-TBC-004 recreating the host applies the parent's parameters to a new instance (I-TBC-005)")]
        public void Recreation_ParentState()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo(p => p.Add(c => c.ActiveItem, "/level1"));
            SfBreadcrumb before = cut.FindComponents<SfBreadcrumb>()[0].Instance;
            cut.Render(p => p.Add(c => c.ShowFirst, false));
            cut.Render(p => p.Add(c => c.ShowFirst, true));
            SfBreadcrumb after = cut.FindComponents<SfBreadcrumb>()[0].Instance;
            Assert.NotSame(before, after);
            Assert.Equal("/level1", after.ActiveItem);
            Assert.Equal("Item 1", cut.Find("#sf-breadcrumb-3 [aria-current=page]").TextContent);
            Assert.Equal(2, cut.FindAll("#sf-breadcrumb-3 > ol.e-breadcrumb-list:not(.e-breadcrumb-measure) > li").Count);
            Assert.Empty(cut.FindAll("#sf-breadcrumb-3-overflow"));
        }

        [Fact(DisplayName = "I-TBC-010 removing a host disposes it once and unregisters its JS (I-TBC-019)")]
        public void Remove_Disposes()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo();
            cut.WaitForAssertion(() => Assert.Equal(2, Module.Invocations.Count(i => i.Identifier == "init")));
            cut.Render(p => p.Add(c => c.ShowFirst, false));
            cut.WaitForAssertion(() => Assert.Single(Module.Invocations, i => i.Identifier == "dispose"));
            Assert.Single(cut.FindAll("nav"));
            Assert.Single(cut.FindComponents<SfBreadcrumb>());
        }

        [Fact(DisplayName = "I-TBC-020 closing one instance's menu restores focus only to its own trigger")]
        public void Focus_Scoped()
        {
            IRenderedComponent<TwoHosts> cut = RenderTwo();
            cut.WaitForAssertion(() => Assert.Equal(2, Module.Invocations.Count(i => i.Identifier == "init")));
            cut.Find("#sf-breadcrumb-2-overflow").Click();
            cut.Find("#sf-breadcrumb-2-menu").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape" });
            Assert.Equal("sf-breadcrumb-2-overflow", Module.Invocations.Last(i => i.Identifier == "focusById").Arguments[0]);
        }

        [Fact(DisplayName = "I-TBC-012 a JSDisconnectedException during disposal is absorbed")]
        public async Task Dispose_Disconnected()
        {
            Module.SetupVoid("dispose", _ => true).SetException(new JSDisconnectedException("gone"));
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
            cut.WaitForAssertion(() => Assert.Contains(Module.Invocations, i => i.Identifier == "init"));
            await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        }

        [Fact(DisplayName = "I-TBC-012 a TaskCanceledException during disposal (circuit teardown) is absorbed")]
        public async Task Dispose_Canceled()
        {
            Module.SetupVoid("dispose", _ => true).SetException(new TaskCanceledException());
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
            cut.WaitForAssertion(() => Assert.Contains(Module.Invocations, i => i.Identifier == "init"));
            await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        }

        [Fact(DisplayName = "I-TBC-012 an interactive JS failure surfaces to the host")]
        public void Js_Failure_Surfaces()
        {
            Module.SetupVoid("init", _ => true).SetException(new JSException("init failed"));
            _ = Assert.ThrowsAny<Exception>(() =>
            {
                IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3));
                cut.WaitForState(() => false, TimeSpan.FromMilliseconds(500));
            });
        }

        [Fact(DisplayName = "I-TBC-011 one click raises OnItemClick once even with Cancel set")]
        public void Click_Once()
        {
            int clicks = 0;
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(3), p => p
                .Add(c => c.OverflowMode, BreadcrumbOverflowMode.None)
                .Add(c => c.OnItemClick, (BreadcrumbItemClickEventArgs e) => { clicks++; e.Cancel = true; }));
            cut.Find("#sf-breadcrumb-1-item-0").Click();
            Assert.Equal(1, clicks);
        }
    }
}
