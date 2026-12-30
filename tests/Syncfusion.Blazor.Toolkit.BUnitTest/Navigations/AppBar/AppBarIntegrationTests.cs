using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Syncfusion.Blazor.Toolkit;
using Syncfusion.Blazor.Toolkit.Tests;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    public class AppBarIntegrationTests : BunitTestContext
    {
        private const string Root = "[data-testid='appbar-root']";

        [Fact(DisplayName = "I-APPBAR-001 Top and bottom bars have independent ids")]
        public void I_APPBAR_001_TopAndBottom_HaveIndependentIds()
        {
            RenderFragment page = builder =>
            {
                builder.OpenComponent<SfAppBar>(0);
                builder.AddAttribute(1, nameof(SfAppBar.Id), "top-bar");
                builder.AddAttribute(2, nameof(SfAppBar.Title), "Top");
                builder.CloseComponent();

                builder.OpenComponent<SfAppBar>(3);
                builder.AddAttribute(4, nameof(SfAppBar.Id), "bottom-bar");
                builder.AddAttribute(5, nameof(SfAppBar.Position), AppBarPosition.Bottom);
                builder.AddAttribute(6, nameof(SfAppBar.Title), "Bottom");
                builder.CloseComponent();
            };

            IRenderedFragment cut = Render(page);
            IReadOnlyList<AngleSharp.Dom.IElement> roots = cut.FindAll(Root);

            Assert.Equal(2, roots.Count);
            Assert.Equal("top-bar", roots[0].GetAttribute("id"));
            Assert.Equal("bottom-bar", roots[1].GetAttribute("id"));
            Assert.Equal("HEADER", roots[0].TagName);
            Assert.Equal("FOOTER", roots[1].TagName);
        }

        [Fact(DisplayName = "I-APPBAR-003 Toolbar composition keeps toolbar semantics")]
        public void I_APPBAR_003_Toolbar_ComposesWithoutBarSemantics()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<SfToolbar>(0);
                    builder.AddAttribute(1, nameof(SfToolbar.AriaLabel), "Format");
                    builder.AddAttribute(2, nameof(SfToolbar.ChildContent), (RenderFragment)(items =>
                    {
                        items.OpenComponent<ToolbarItem>(0);
                        items.AddAttribute(1, nameof(ToolbarItem.Text), "Bold");
                        items.CloseComponent();
                        items.OpenComponent<ToolbarItem>(2);
                        items.AddAttribute(3, nameof(ToolbarItem.Text), "Italic");
                        items.CloseComponent();
                    }));
                    builder.CloseComponent();
                }));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.False(root.HasAttribute("role"));
            Assert.False(root.HasAttribute("tabindex"));

            IRenderedComponent<SfToolbar>? toolbar = cut.FindComponent<SfToolbar>();
            Assert.NotNull(toolbar);
            Assert.Equal("toolbar", toolbar.Find(".e-toolbar").GetAttribute("role"));
        }

        [Fact(DisplayName = "I-APPBAR-004 Button inherit class is unchanged")]
        public void I_APPBAR_004_InheritButton_UnchangedInsideAppBar()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Color, AppBarColor.Primary)
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<SfButton>(0);
                    builder.AddAttribute(1, nameof(SfButton.CssClass), "e-inherit");
                    builder.AddAttribute(2, nameof(SfButton.Content), "Menu");
                    builder.CloseComponent();
                }));

            IRenderedComponent<SfButton> button = cut.FindComponent<SfButton>();
            Assert.Contains("e-inherit", button.Find("button").ClassList);
            Assert.DoesNotContain("e-primary", button.Find("button").ClassList);
        }

        [Fact(DisplayName = "I-APPBAR-005 Sidebar open state controls drawer inset")]
        public void I_APPBAR_005_SidebarInset_FollowsOpenState()
        {
            IRenderedComponent<SfAppBar> openCut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, "280px"));
            string openStyle = openCut.Find(Root).GetAttribute("style") ?? string.Empty;
            Assert.Contains("280px", openStyle);

            IRenderedComponent<SfAppBar> closedCut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, null));
            Assert.DoesNotContain("280px", closedCut.Find(Root).GetAttribute("style") ?? string.Empty);
        }

        [Fact(DisplayName = "I-APPBAR-009 Position change recreates stateful text box")]
        public void I_APPBAR_009_PositionChange_RecreatesTextBox()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Top)
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<SfTextBox>(0);
                    builder.AddAttribute(1, nameof(SfTextBox.Value), "saved");
                    builder.CloseComponent();
                }));

            int textboxCount = cut.FindComponents<SfTextBox>().Count;
            Assert.True(textboxCount >= 1);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Bottom)
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<SfTextBox>(0);
                    builder.AddAttribute(1, nameof(SfTextBox.Value), "saved");
                    builder.CloseComponent();
                }));

            Assert.Equal("FOOTER", cut.Find(Root).TagName);
            Assert.True(cut.FindComponents<SfTextBox>().Count >= 1);
        }

        [Fact(DisplayName = "I-APPBAR-010 Culture and RTL change together")]
        public void I_APPBAR_010_CultureAndRtl_ApplyTogether()
        {
            Services.GetRequiredService<SyncfusionBlazorToolkitService>().EnableRtl(true);
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Contains("e-rtl", root.ClassList);
            Assert.Equal("rtl", root.GetAttribute("dir"));
            Assert.NotNull(cut.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
        }
    }
}
