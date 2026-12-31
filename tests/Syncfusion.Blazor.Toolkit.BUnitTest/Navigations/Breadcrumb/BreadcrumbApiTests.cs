using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Breadcrumb
{
    /// <summary>Public API inventory, defaults, enum normalization, resources and ids (step 4).</summary>
    public class BreadcrumbApiTests : BreadcrumbTestBase
    {
        private static string[] Parameters(Type type)
        {
            return [.. type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null)
                .Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal)];
        }

        [Fact(DisplayName = "U-TBC-141 SfBreadcrumb exposes exactly the API.md parameters")]
        public void SfBreadcrumb_ParameterInventory()
        {
            string[] expected =
            [
                "ActiveItem", "ActiveItemChanged", "Appearance", "AriaLabel", "ChildContent", "CssClass", "DataSource", "Disabled",
                "DisplayMode", "EmptyTemplate", "EnableActiveItemNavigation", "EnableNavigation", "EnableRtl", "HtmlAttributes", "Id",
                "ItemTemplate", "LinkDecoration", "MaxItems", "OnItemClick", "OverflowClosed", "OverflowClosing", "OverflowMode",
                "OverflowOpen", "OverflowOpenChanged", "OverflowOpened", "OverflowOpening", "SeparatorTemplate",
                "Size", "ThemeColor",
            ];
            Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal), Parameters(typeof(SfBreadcrumb)));
            Assert.True(typeof(SfBaseComponent).IsAssignableFrom(typeof(SfBreadcrumb)));
            Assert.Equal("Syncfusion.Blazor.Toolkit", typeof(SfBreadcrumb).Namespace);
        }

        [Fact(DisplayName = "U-TBC-141 SfBreadcrumbItem exposes exactly the API.md parameters")]
        public void SfBreadcrumbItem_ParameterInventory()
        {
            string[] expected = ["ChildContent", "CssClass", "Disabled", "HtmlAttributes", "IconCss", "Id", "ItemKey", "Text", "Url"];
            Assert.Equal(expected, Parameters(typeof(SfBreadcrumbItem)));
        }

        [Fact(DisplayName = "U-TBC-161 SfBreadcrumb parameter defaults match API.md")]
        public void Defaults()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderBreadcrumb();
            SfBreadcrumb b = cut.Instance;
            Assert.True(b.EnableNavigation);
            Assert.False(b.EnableActiveItemNavigation);
            Assert.False(b.Disabled);
            Assert.Equal(BreadcrumbAppearance.Ghost, b.Appearance);
            Assert.Equal(BreadcrumbLinkDecoration.None, b.LinkDecoration);
            Assert.Equal(BreadcrumbThemeColor.Default, b.ThemeColor);
            Assert.Contains("e-breadcrumb-theme-default", cut.Find("nav").ClassName);
            Assert.Equal(BreadcrumbSize.Medium, b.Size);
            Assert.Equal(BreadcrumbDisplayMode.IconAndText, b.DisplayMode);
            Assert.Equal(0, b.MaxItems);
            Assert.Equal(BreadcrumbOverflowMode.None, b.OverflowMode);
            Assert.False(b.OverflowOpen);
            Assert.Null(b.EnableRtl);
        }

        [Fact(DisplayName = "U-TBC-141 public overflow-mode values are fixed")]
        public void OverflowModeValues()
        {
            Assert.Equal(0, (int)BreadcrumbOverflowMode.None);
            Assert.Equal(1, (int)BreadcrumbOverflowMode.Hidden);
            Assert.Equal(2, (int)BreadcrumbOverflowMode.Collapsed);
            Assert.Equal(3, (int)BreadcrumbOverflowMode.Menu);
            Assert.Equal(4, (int)BreadcrumbOverflowMode.Wrap);
            Assert.Equal(5, (int)BreadcrumbOverflowMode.Scroll);
        }

        [Fact(DisplayName = "U-TBC-162 undefined appearance enum values use the documented defaults")]
        public void UndefinedEnums_Normalize()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(2), p => p
                .Add(c => c.Appearance, (BreadcrumbAppearance)99)
                .Add(c => c.ThemeColor, (BreadcrumbThemeColor)99)
                .Add(c => c.Size, (BreadcrumbSize)99)
                .Add(c => c.DisplayMode, (BreadcrumbDisplayMode)99)
                .Add(c => c.OverflowMode, (BreadcrumbOverflowMode)99));
            string cls = cut.Find("nav").GetAttribute("class")!;
            Assert.Contains("e-breadcrumb-appearance-ghost", cls);
            Assert.Contains("e-breadcrumb-theme-primary", cls);
            Assert.Contains("e-breadcrumb-size-medium", cls);
            Assert.Contains("e-breadcrumb-display-icon-and-text", cls);
            Assert.Contains("e-breadcrumb-mode-none", cls);
        }

        [Fact(DisplayName = "U-TBC-175 public surface omits obsolete placement APIs and Underlined appearance")]
        public void RemovedPlacementAndAppearanceApi()
        {
            Assert.Null(typeof(SfBreadcrumb).GetProperty("OverflowMenuPlacement"));
            Assert.Null(typeof(SfBreadcrumb).GetProperty("OverflowPositionChanged"));
            Assert.Null(typeof(SfBreadcrumb).Assembly.GetType("Syncfusion.Blazor.Toolkit.BreadcrumbMenuPlacement"));
            Assert.Null(typeof(SfBreadcrumb).Assembly.GetType("Syncfusion.Blazor.Toolkit.BreadcrumbOverflowPositionChangedEventArgs"));
            Assert.DoesNotContain("Underlined", Enum.GetNames<BreadcrumbAppearance>());
        }

        [Fact(DisplayName = "U-TBC-156 no rendering-destination API is exposed (TBC-OVF-026)")]
        public void NoDestinationApi()
        {
            string[] names = Parameters(typeof(SfBreadcrumb));
            Assert.DoesNotContain(names, n => n.Contains("RenderMode", StringComparison.Ordinal) || n.Contains("Destination", StringComparison.Ordinal) || n.Contains("Target", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-TBC-142 generated ids follow the per-scope counter")]
        public void GeneratedIds_AreSequential()
        {
            IRenderedComponent<SfBreadcrumb> first = RenderBreadcrumb();
            IRenderedComponent<SfBreadcrumb> second = RenderBreadcrumb();
            Assert.Equal("sf-breadcrumb-1", first.Find("nav").Id);
            Assert.Equal("sf-breadcrumb-2", second.Find("nav").Id);
        }

        [Fact(DisplayName = "U-TBC-142 a new scope restarts the id sequence, as prerender and hydration do")]
        public void IdService_IsScoped()
        {
            BreadcrumbIdService a = new();
            BreadcrumbIdService b = new();
            Assert.Equal(a.NextId(), b.NextId());
            Assert.NotNull(Services.GetService<BreadcrumbIdService>());
        }

        [Fact(DisplayName = "U-TBC-142 a supplied Id is used unchanged")]
        public void SuppliedId_IsUsed()
        {
            Assert.Equal("crumbs", RenderBreadcrumb(p => p.Add(c => c.Id, "crumbs")).Find("nav").Id);
        }

        [Fact(DisplayName = "U-TBC-001 resources supply the localized labels with invariant fallback")]
        public void Resources_Fallback()
        {
            Assert.Equal("Breadcrumb", BreadcrumbResources.Get(null, BreadcrumbResources.LabelKey, BreadcrumbResources.LabelFallback));
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(4), p => p.Add(c => c.MaxItems, 2).Add(c => c.OverflowMode, BreadcrumbOverflowMode.Collapsed));
            Assert.Equal("Breadcrumb", cut.Find("nav").GetAttribute("aria-label"));
            Assert.Equal("Show more breadcrumb items", cut.Find("button.e-breadcrumb-collapsed").GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-TBC-145 overflow methods throw ObjectDisposedException after disposal")]
        public async Task Methods_ThrowAfterDispose()
        {
            IRenderedComponent<SfBreadcrumb> cut = RenderData(Items(4), p => p.Add(c => c.MaxItems, 2));
            SfBreadcrumb b = cut.Instance;
            await cut.InvokeAsync(async () => await b.DisposeAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.ShowOverflowAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.HideOverflowAsync());
            _ = await Assert.ThrowsAsync<ObjectDisposedException>(async () => await b.ToggleOverflowAsync());
        }
    }
}
