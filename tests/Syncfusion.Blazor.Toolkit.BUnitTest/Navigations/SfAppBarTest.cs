using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Logging;
using Syncfusion.Blazor.Toolkit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations
{
    /// <summary>
    /// bUnit coverage for the AppBar layout shell.
    /// </summary>
    [Collection(Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar.AppBarEnvironmentCollection.Name)]
    public class SfAppBarTest : BunitTestContext
    {
        private const string Root = "[data-testid='appbar-root']";

        [Fact]
        public void Default_RendersHeaderWithRegularClasses()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("HEADER", root.TagName);
            Assert.Contains("e-appbar", root.ClassName);
            Assert.DoesNotContain("e-appbar-regular", root.ClassName);
            Assert.DoesNotContain("e-appbar-static", root.ClassName);
            Assert.DoesNotContain("e-appbar-default", root.ClassName);
            Assert.DoesNotContain("e-appbar-safe-area", root.ClassName);
            Assert.DoesNotContain("e-primary", root.ClassName);
            Assert.False(root.HasAttribute("data-elevation"));
            Assert.False(root.HasAttribute("role"));
            Assert.False(root.HasAttribute("tabindex"));
        }

        [Fact]
        public void Bottom_RendersFooter()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.Position, AppBarPosition.Bottom));

            Assert.Equal("FOOTER", cut.Find(Root).TagName);
        }

        [Fact]
        public void TitleAndSubtitle_RenderOutsideTheHeading()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Id, "bar")
                .Add(bar => bar.Title, "Inbox")
                .Add(bar => bar.Subtitle, "3 unread")
                .Add(bar => bar.TitleLevel, 1));

            AngleSharp.Dom.IElement title = cut.Find("#bar-title");
            Assert.Equal("H1", title.TagName);
            Assert.Equal("Inbox", title.TextContent);
            Assert.Equal("3 unread", cut.Find(".e-appbar-subtitle").TextContent);
            Assert.Equal("bar-title", cut.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact]
        public void AuthorAriaLabel_WinsOverGeneratedLabel()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Title, "Inbox")
                .AddUnmatched("aria-label", "Dashboard"));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("Dashboard", root.GetAttribute("aria-label"));
            Assert.False(root.HasAttribute("aria-labelledby"));
        }

        [Fact]
        public void IdAndTestId_AreStable()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.Id, "bar"));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("bar", root.Id);
            Assert.Equal("appbar-root", root.GetAttribute("data-testid"));
        }

        [Fact]
        public void ShowBack_RendersButtonAndRaisesOnBackWithoutNavigation()
        {
            int clicks = 0;
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.BackLabel, "Back to orders")
                .Add(bar => bar.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++)));

            AngleSharp.Dom.IElement button = cut.Find("[data-testid='appbar-back']");
            Assert.Equal("Back to orders", button.GetAttribute("aria-label"));
            Assert.Equal("button", button.GetAttribute("type"));
            button.Click();
            Assert.Equal(1, clicks);
        }

        [Fact]
        public void LeadingContent_SuppressesBackButton()
        {
            RenderFragment leading = builder => builder.AddContent(0, "Brand");
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.LeadingContent, leading));

            Assert.Empty(cut.FindAll("[data-testid='appbar-back']"));
            Assert.Equal("Brand", cut.Find(".e-appbar-leading").TextContent);
        }

        [Fact]
        public void Elevation_ClampsAndOmitsDefault()
        {
            IRenderedComponent<SfAppBar> high = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.Elevation, 9));
            IRenderedComponent<SfAppBar> low = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.Elevation, -2));

            Assert.Equal("5", high.Find(Root).GetAttribute("data-elevation"));
            Assert.Equal("0", low.Find(Root).GetAttribute("data-elevation"));
        }

        [Fact]
        public void SpacerAndSeparator_AreHiddenFromAssistiveTechnology()
        {
            RenderFragment content = builder =>
            {
                builder.OpenComponent<AppBarSpacer>(0);
                builder.CloseComponent();
                builder.OpenComponent<AppBarSeparator>(1);
                builder.CloseComponent();
            };
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.ChildContent, content));

            Assert.Equal("true", cut.Find(".e-appbar-spacer").GetAttribute("aria-hidden"));
            AngleSharp.Dom.IElement separator = cut.Find(".e-appbar-separator");
            Assert.Equal("DIV", separator.TagName);
            Assert.Equal("appbar-separator", separator.GetAttribute("data-testid"));
            Assert.False(separator.HasAttribute("role"));
            Assert.Equal("true", separator.GetAttribute("aria-hidden"));
            Assert.Equal("appbar-spacer", cut.Find(".e-appbar-spacer").GetAttribute("data-testid"));
        }

        [Fact]
        public void Contextual_ReplacesVisibleContentInTheHost()
        {
            RenderFragment companion = builder => builder.AddContent(0, "Selected");
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.Title, "Photos")
                .AddChildContent<SfAppBarContextual>(companionParameters => companionParameters
                    .Add(item => item.Visible, true)
                    .Add(item => item.ChildContent, companion)));

            Assert.Contains("e-appbar-contextual", cut.Find(Root).ClassName);
            Assert.Contains("Selected", cut.Find(".e-appbar-contextual-content").TextContent);
        }

        [Fact]
        public void Rtl_ComesFromTheToolkitService()
        {
            Services.GetRequiredService<SyncfusionBlazorToolkitService>().EnableRtl(true);
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Contains("e-rtl", root.ClassName);
            Assert.Equal("rtl", root.GetAttribute("dir"));
        }

        [Fact(DisplayName = "U-APPBAR-113 Host and own content carry the same generated CSS isolation scope")]
        public void RenderedMarkup_UsesOneGeneratedCssIsolationScope()
        {
            // The scope id is a hash of the project-relative path, so it differs between platforms; the test checks
            // that the compiler-generated scope reaches every AppBar element instead of pinning one hash value.
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters.Add(bar => bar.Title, "Inbox"));

            static string[] Scopes(AngleSharp.Dom.IElement element) =>
                element.Attributes.Select(attribute => attribute.Name)
                    .Where(name => System.Text.RegularExpressions.Regex.IsMatch(name, "^b-[a-z0-9]{10}$"))
                    .ToArray();

            string[] hostScopes = Scopes(cut.Find(Root));
            Assert.Single(hostScopes);
            Assert.Equal(hostScopes, Scopes(cut.Find("[data-testid='appbar-content']")));
            Assert.Equal(hostScopes, Scopes(cut.Find("[data-testid='appbar-title']")));
        }

        [Fact]
        public void DrawerInset_WritesComponentTokensBeforeAuthorStyle()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, "280px")
                .AddUnmatched("style", "color:red"));

            string style = cut.Find(Root).GetAttribute("style") ?? string.Empty;
            Assert.Contains("--e-appbar-inset-start", style);
            Assert.Contains("280px", style);
            Assert.True(style.IndexOf("--e-appbar-inset-start", StringComparison.Ordinal) < style.IndexOf("color:", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-APPBAR-001 Default render uses the header shell contract")]
        public void U_APPBAR_001_DefaultRender_UsesHeaderShellContract()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder => builder.AddContent(0, "One button")));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("HEADER", root.TagName);
            Assert.Contains("e-appbar", root.ClassList);
            Assert.Equal("appbar-root", root.GetAttribute("data-testid"));
            Assert.Contains("One button", cut.Find("[data-testid='appbar-content']").TextContent);
            Assert.False(root.HasAttribute("role"));
            Assert.False(root.HasAttribute("tabindex"));
            Assert.False(root.HasAttribute("aria-live"));
            Assert.False(root.HasAttribute("data-elevation"));
        }

        [Fact(DisplayName = "U-APPBAR-002 Bottom and top swap host element and class")]
        public void U_APPBAR_002_PositionSwap_SwitchesHeaderAndFooter()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Bottom));

            Assert.Equal("FOOTER", cut.Find(Root).TagName);
            Assert.Contains("e-appbar-bottom", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Position, AppBarPosition.Top));

            Assert.Equal("HEADER", cut.Find(Root).TagName);
            Assert.DoesNotContain("e-appbar-bottom", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-003 Position change recreates projected stateful child")]
        public void U_APPBAR_003_PositionChange_RecreatesChild()
        {
            AppBarStatefulChild.InitializedCount = 0;
            RenderFragment child = builder =>
            {
                builder.OpenComponent<AppBarStatefulChild>(0);
                builder.CloseComponent();
            };
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Top)
                .Add(bar => bar.ChildContent, child));

            Assert.Equal(1, AppBarStatefulChild.InitializedCount);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Bottom)
                .Add(bar => bar.ChildContent, child));
            Assert.Equal(2, AppBarStatefulChild.InitializedCount);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Position, AppBarPosition.Top)
                .Add(bar => bar.ChildContent, child));
            Assert.Equal(3, AppBarStatefulChild.InitializedCount);
        }

        [Fact(DisplayName = "U-APPBAR-004 Mode class swaps without stacking")]
        public void U_APPBAR_004_ModeClass_SwapsCleanly()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Mode, AppBarMode.Prominent));
            Assert.Contains("e-appbar-prominent", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Mode, AppBarMode.Dense));
            Assert.Contains("e-appbar-dense", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-appbar-prominent", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Mode, AppBarMode.Regular));
            Assert.DoesNotContain("e-appbar-dense", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-005 Placement class swaps without stacking")]
        public void U_APPBAR_005_PlacementClass_SwapsCleanly()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Placement, AppBarPlacement.Sticky));
            Assert.Contains("e-appbar-sticky", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Placement, AppBarPlacement.Fixed));
            Assert.Contains("e-appbar-fixed", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-appbar-sticky", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Placement, AppBarPlacement.Static));
            Assert.DoesNotContain("e-appbar-fixed", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-006 Color classes resolve and swap cleanly")]
        public void U_APPBAR_006_ColorClasses_ResolveAndSwapCleanly()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Color, AppBarColor.Primary));
            Assert.Contains("e-primary", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Color, AppBarColor.Danger));
            Assert.Contains("e-danger", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-primary", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Color, AppBarColor.Inherit));
            Assert.Contains("e-inherit", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.Color, AppBarColor.Transparent));
            Assert.Contains("e-transparent", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-inherit", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-007 Combined mode position placement and color theory")]
        public void U_APPBAR_007_CombinedState_ProducesOneHostContract()
        {
            AppBarMode[] modes = [AppBarMode.Regular, AppBarMode.Prominent, AppBarMode.Dense];
            AppBarPosition[] positions = [AppBarPosition.Top, AppBarPosition.Bottom];
            AppBarPlacement[] placements = [AppBarPlacement.Static, AppBarPlacement.Sticky, AppBarPlacement.Fixed];
            AppBarColor[] colors =
            [
                AppBarColor.Default,
                AppBarColor.Primary,
                AppBarColor.Secondary,
                AppBarColor.Success,
                AppBarColor.Info,
                AppBarColor.Warning,
                AppBarColor.Danger,
                AppBarColor.Inherit,
                AppBarColor.Transparent,
            ];

            foreach (AppBarMode mode in modes)
            foreach (AppBarPosition position in positions)
            foreach (AppBarPlacement placement in placements)
            foreach (AppBarColor color in colors)
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                    .Add(bar => bar.Mode, mode)
                    .Add(bar => bar.Position, position)
                    .Add(bar => bar.Placement, placement)
                    .Add(bar => bar.Color, color));

                AngleSharp.Dom.IElement root = cut.Find(Root);
                Assert.Equal(position == AppBarPosition.Bottom ? "FOOTER" : "HEADER", root.TagName);
                Assert.True(root.ClassList.Contains("e-appbar"));
                cut.Dispose();
            }
        }

        [Fact(DisplayName = "U-APPBAR-008 CssClass updates and clears")]
        public void U_APPBAR_008_CssClass_UpdatesAndClears()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.CssClass, "a b"));
            Assert.Contains("a", cut.Find(Root).ClassList);
            Assert.Contains("b", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.CssClass, "c"));
            Assert.Contains("c", cut.Find(Root).ClassList);
            Assert.DoesNotContain("a", cut.Find(Root).ClassList);
            Assert.DoesNotContain("b", cut.Find(Root).ClassList);

            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.CssClass, null));
            Assert.DoesNotContain("c", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-009 Unmatched attributes are applied as given")]
        public void U_APPBAR_009_UnmatchedAttributes_AreAppliedAsGiven()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.HtmlAttributes, new Dictionary<string, object>
                {
                    ["data-x"] = "1",
                    ["title"] = "Main",
                    ["style"] = "color:red",
                    ["onclick"] = "alert(1)",
                }));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("1", root.GetAttribute("data-x"));
            Assert.Equal("Main", root.GetAttribute("title"));
            Assert.Contains("color:", root.GetAttribute("style") ?? string.Empty);
            Assert.Equal("alert(1)", root.GetAttribute("onclick"));
        }

        [Fact(DisplayName = "U-APPBAR-010 HtmlAttributes class merges with CssClass and state class")]
        public void U_APPBAR_010_HtmlAttributesClass_MergesWithCssClass()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Mode, AppBarMode.Dense)
                .Add(bar => bar.CssClass, "z")
                .Add(bar => bar.HtmlAttributes, new Dictionary<string, object>
                {
                    ["class"] = "x y",
                }));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Contains("e-appbar-dense", root.ClassList);
            Assert.Contains("z", root.ClassList);
            Assert.Contains("x", root.ClassList);
            Assert.Contains("y", root.ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-011 HtmlAttributes role is preserved")]
        public void U_APPBAR_011_HtmlAttributesRole_IsPreserved()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.HtmlAttributes, new Dictionary<string, object>
                {
                    ["role"] = "region",
                }));

            Assert.Equal("region", cut.Find(Root).GetAttribute("role"));
        }

        [Fact(DisplayName = "U-APPBAR-014 Empty and projected child content")]
        public void U_APPBAR_014_EmptyAndProjectedChildContent_RenderExpectedRegions()
        {
            IRenderedComponent<SfAppBar> empty = RenderComponent<SfAppBar>();
            Assert.Equal(1, empty.FindAll("[data-testid='appbar-content']").Count);

            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenElement(0, "button");
                    builder.AddContent(1, "One");
                    builder.CloseElement();
                    builder.OpenElement(2, "button");
                    builder.AddContent(3, "Two");
                    builder.CloseElement();
                    builder.OpenElement(4, "button");
                    builder.AddContent(5, "Three");
                    builder.CloseElement();
                }));

            Assert.Equal(3, cut.FindAll("[data-testid='appbar-content'] button").Count);
        }

        [Fact(DisplayName = "U-APPBAR-015 Non-position parameter changes preserve child state")]
        public void U_APPBAR_015_NonPositionChanges_PreserveChildState()
        {
            AppBarStatefulChild.InitializedCount = 0;
            RenderFragment child = builder =>
            {
                builder.OpenComponent<AppBarStatefulChild>(0);
                builder.CloseComponent();
            };
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Mode, AppBarMode.Regular)
                .Add(bar => bar.ChildContent, child));

            Assert.Equal(1, AppBarStatefulChild.InitializedCount);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Mode, AppBarMode.Dense)
                .Add(bar => bar.Color, AppBarColor.Primary)
                .Add(bar => bar.Placement, AppBarPlacement.Fixed)
                .Add(bar => bar.CssClass, "updated")
                .Add(bar => bar.Elevation, 3)
                .Add(bar => bar.ChildContent, child));

            Assert.Equal(1, AppBarStatefulChild.InitializedCount);
            Assert.Contains("updated", cut.Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-016 Spacer helper renders its contract")]
        public void U_APPBAR_016_Spacer_RendersContract()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<AppBarSpacer>(0);
                    builder.AddAttribute(1, nameof(AppBarSpacer.CssClass), "wide");
                    builder.CloseComponent();
                }));

            AngleSharp.Dom.IElement spacer = cut.Find("[data-testid='appbar-spacer']");
            Assert.Contains("e-appbar-spacer", spacer.ClassList);
            Assert.Contains("wide", spacer.ClassList);
            Assert.Equal("true", spacer.GetAttribute("aria-hidden"));
        }

        [Fact(DisplayName = "U-APPBAR-017 Separator helper renders its contract")]
        public void U_APPBAR_017_Separator_RendersContract()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<AppBarSeparator>(0);
                    builder.AddAttribute(1, nameof(AppBarSeparator.CssClass), "thin");
                    builder.CloseComponent();
                }));

            AngleSharp.Dom.IElement separator = cut.Find("[data-testid='appbar-separator']");
            Assert.Contains("e-appbar-separator", separator.ClassList);
            Assert.Contains("thin", separator.ClassList);
            Assert.Equal("true", separator.GetAttribute("aria-hidden"));
        }

        [Fact(DisplayName = "U-APPBAR-018 Helpers render declaration order")]
        public void U_APPBAR_018_Helpers_RenderInDeclarationOrder()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenComponent<AppBarSpacer>(0);
                    builder.CloseComponent();
                    builder.OpenComponent<AppBarSeparator>(1);
                    builder.CloseComponent();
                    builder.OpenComponent<AppBarSpacer>(2);
                    builder.CloseComponent();
                    builder.OpenComponent<AppBarSeparator>(3);
                    builder.CloseComponent();
                }));

            Assert.Equal(2, cut.FindAll("[data-testid='appbar-spacer']").Count);
            Assert.Equal(2, cut.FindAll("[data-testid='appbar-separator']").Count);
        }

        [Fact(DisplayName = "U-APPBAR-022 Gutters false adds the no-gutters class")]
        public void U_APPBAR_022_GuttersFalse_AddsNoGuttersClass()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Gutters, false));

            Assert.Contains("e-appbar-no-gutters", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-appbar-no-gutters", RenderComponent<SfAppBar>().Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-023 WrapContent adds the wrap class")]
        public void U_APPBAR_023_WrapContent_AddsWrapClass()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.WrapContent, true));

            Assert.Contains("e-appbar-wrap", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-appbar-wrap", RenderComponent<SfAppBar>().Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-024 SafeArea false adds the no-safe-area class")]
        public void U_APPBAR_024_SafeAreaFalse_AddsNoSafeAreaClass()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.SafeArea, false));

            Assert.Contains("e-appbar-no-safe-area", cut.Find(Root).ClassList);
            Assert.DoesNotContain("e-appbar-no-safe-area", RenderComponent<SfAppBar>().Find(Root).ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-111 BorderRadius defaults to 4px")]
        public void U_APPBAR_111_BorderRadius_DefaultsTo4Px()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();

            Assert.Equal("4px", cut.Instance.BorderRadius);
            Assert.Null(cut.Find(Root).GetAttribute("style"));
        }

        [Fact(DisplayName = "U-APPBAR-112 BorderRadius applies caller-supplied CSS radius")]
        public void U_APPBAR_112_BorderRadius_AppliesCallerSuppliedCssRadius()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.BorderRadius, "12px"));

            Assert.Equal("12px", cut.Instance.BorderRadius);
            Assert.Contains("border-radius: 12px", cut.Find(Root).GetAttribute("style") ?? string.Empty);
        }

        [Fact(DisplayName = "U-APPBAR-025 Drawer insets add owned style declarations")]
        public void U_APPBAR_025_DrawerInsets_AddOwnedStyleDeclarations()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, "280px")
                .Add(bar => bar.DrawerInsetEnd, "4rem"));

            string style = cut.Find(Root).GetAttribute("style") ?? string.Empty;
            Assert.Contains("--e-appbar-inset-start: 280px", style);
            Assert.Contains("--e-appbar-inset-end: 4rem", style);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, null)
                .Add(bar => bar.DrawerInsetEnd, null));
            Assert.Null(cut.Find(Root).GetAttribute("style"));
        }

        [Fact(DisplayName = "U-APPBAR-026 Drawer inset style merges after owned declarations")]
        public void U_APPBAR_026_DrawerInsetStyle_MergesWithAuthorStyle()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.DrawerInsetStart, "280px")
                .AddUnmatched("style", "color: red"));

            string style = cut.Find(Root).GetAttribute("style") ?? string.Empty;
            Assert.StartsWith("--e-appbar-inset-start:", style);
            Assert.Contains("--e-appbar-inset-end:", style);
            Assert.Contains("color:", style);
        }

        [Fact(DisplayName = "U-APPBAR-027 Invalid drawer inset characters fall back to zero")]
        public void U_APPBAR_027_InvalidDrawerInset_FallsBackToZero()
        {
            string[] invalidInsets = ["1px; background:url(x)", "}", "<b>"];
            foreach (string invalid in invalidInsets)
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                    .Add(bar => bar.DrawerInsetStart, invalid));

                Assert.DoesNotContain(invalid, cut.Find(Root).GetAttribute("style") ?? string.Empty);
            }
        }

        [Fact(DisplayName = "U-APPBAR-031 Default renders no back button")]
        public void U_APPBAR_031_Default_HasNoBackButton()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();
            Assert.Empty(cut.FindAll("[data-testid='appbar-back']"));
        }

        [Fact(DisplayName = "U-APPBAR-033 Custom and whitespace BackLabel")]
        public void U_APPBAR_033_BackLabel_CustomAndWhitespace()
        {
            IRenderedComponent<SfAppBar> custom = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.BackLabel, "Return to inbox"));
            Assert.Equal("Return to inbox", custom.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));

            IRenderedComponent<SfAppBar> blank = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.BackLabel, "   "));
            Assert.Equal("Back", blank.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-APPBAR-035 Back button raises OnBack once per activation")]
        public void U_APPBAR_035_BackButton_RaisesOnBackPerActivation()
        {
            int clickCount = 0;
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => clickCount++)));

            AngleSharp.Dom.IElement button = cut.Find("[data-testid='appbar-back']");
            button.Click();
            button.Click();
            Assert.Equal(2, clickCount);
        }

        [Fact(DisplayName = "U-APPBAR-036 LeadingContent wins over ShowBack")]
        public void U_APPBAR_036_LeadingContent_WinsOverShowBack()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.LeadingContent, builder => builder.AddContent(0, "Brand")));

            Assert.Empty(cut.FindAll("[data-testid='appbar-back']"));
            Assert.Equal("Brand", cut.Find("[data-testid='appbar-leading']").TextContent);
        }

        [Fact(DisplayName = "U-APPBAR-037 ShowBack without handler still renders")]
        public void U_APPBAR_037_ShowBackWithoutHandler_RendersButton()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true));

            Assert.Single(cut.FindAll("[data-testid='appbar-back']"));
        }

        [Fact(DisplayName = "U-APPBAR-038 Back title and children have contract order")]
        public void U_APPBAR_038_BackTitleAndChildren_HaveContractOrder()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => { }))
                .Add(bar => bar.Title, "Inbox")
                .Add(bar => bar.Subtitle, "3 unread")
                .Add(bar => bar.ChildContent, builder =>
                {
                    builder.OpenElement(0, "button");
                    builder.AddContent(1, "One");
                    builder.CloseElement();
                    builder.OpenElement(2, "button");
                    builder.AddContent(3, "Two");
                    builder.CloseElement();
                }));

            var content = cut.Find("[data-testid='appbar-content']");
            var first = content.Children[0];
            Assert.Contains("e-appbar-leading", first.ClassList);
            Assert.Contains("e-appbar-title-area", content.Children[1].ClassList);
            Assert.Equal("One", content.Children[2].TextContent);
            Assert.Equal("Two", content.Children[3].TextContent);
        }

        [Fact(DisplayName = "U-APPBAR-039 Title and subtitle render with stable id")]
        public void U_APPBAR_039_TitleAndSubtitle_RenderWithStableId()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Id, "bar")
                .Add(bar => bar.Title, "Inbox")
                .Add(bar => bar.Subtitle, "3 unread"));

            Assert.Equal("Inbox", cut.Find("#bar-title").TextContent);
            Assert.Equal("3 unread", cut.Find("[data-testid='appbar-subtitle']").TextContent);
            Assert.Equal("bar-title", cut.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact(DisplayName = "U-APPBAR-040 TitleLevel 1 through 6 renders heading levels")]
        public void U_APPBAR_040_TitleLevel_RendersHeadingLevels()
        {
            for (int level = 1; level <= 6; level++)
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                    .Add(bar => bar.Id, $"bar-{level}")
                    .Add(bar => bar.Title, "Inbox")
                    .Add(bar => bar.Subtitle, "3 unread")
                    .Add(bar => bar.TitleLevel, level));

                Assert.Equal($"H{level}", cut.Find($"#bar-{level}-title").TagName);
                Assert.Null(cut.Find($"#bar-{level}-title").QuerySelector("[data-testid='appbar-subtitle']"));
                cut.Dispose();
            }
        }

        [Fact(DisplayName = "U-APPBAR-041 Invalid TitleLevel renders plain text")]
        public void U_APPBAR_041_InvalidTitleLevel_RendersPlainText()
        {
            foreach (int level in new[] { 0, 7, -1 })
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                    .Add(bar => bar.Title, "Inbox")
                    .Add(bar => bar.TitleLevel, level));

                Assert.Equal("DIV", cut.Find("[data-testid='appbar-title']").TagName);
                cut.Dispose();
            }
        }

        [Fact(DisplayName = "U-APPBAR-042 TitleContent wins over Title")]
        public void U_APPBAR_042_TitleContent_WinsOverTitle()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Id, "templated")
                .Add(bar => bar.Title, "Ignored")
                .Add(bar => bar.TitleLevel, 2)
                .Add(bar => bar.TitleContent, builder => builder.AddContent(0, "Templated")));

            AngleSharp.Dom.IElement title = cut.Find("#templated-title");
            Assert.Equal("H2", title.TagName);
            Assert.Equal("Templated", title.TextContent);
        }

        [Fact(DisplayName = "U-APPBAR-043 Title creates host aria-labelledby")]
        public void U_APPBAR_043_Title_CreatesHostLabel()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Id, "main")
                .Add(bar => bar.Title, "Inbox"));

            Assert.Equal("main-title", cut.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact(DisplayName = "U-APPBAR-044 Author aria label and labelledby win")]
        public void U_APPBAR_044_AuthorAriaLabel_WinsOverTitleLabel()
        {
            IRenderedComponent<SfAppBar> labelled = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Title, "Inbox")
                .Add(bar => bar.HtmlAttributes, new Dictionary<string, object>
                {
                    ["aria-label"] = "Main",
                }));
            Assert.Equal("Main", labelled.Find(Root).GetAttribute("aria-label"));
            Assert.Null(labelled.Find(Root).GetAttribute("aria-labelledby"));

            IRenderedComponent<SfAppBar> labelledBy = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Title, "Inbox")
                .Add(bar => bar.HtmlAttributes, new Dictionary<string, object>
                {
                    ["aria-labelledby"] = "ext",
                }));
            Assert.Equal("ext", labelledBy.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact(DisplayName = "U-APPBAR-045 Title subtitle and back label encode text")]
        public void U_APPBAR_045_TextValues_AreEncoded()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Title, "<script>x</script>")
                .Add(bar => bar.Subtitle, "<b>y</b>")
                .Add(bar => bar.ShowBack, true)
                .Add(bar => bar.BackLabel, "<i>z</i>")
                .Add(bar => bar.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => { })));

            Assert.Contains("&lt;script&gt;", cut.Markup);
            Assert.Contains("&lt;b&gt;", cut.Markup);
            Assert.Equal("<i>z</i>", cut.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
            var scripts = cut.FindAll("script");
            Assert.Single(scripts);
            Assert.Equal("module", scripts[0].GetAttribute("type"));
            Assert.EndsWith("/scripts/appbar.js", scripts[0].GetAttribute("src"), StringComparison.Ordinal);
            Assert.DoesNotContain("x", scripts[0].TextContent, StringComparison.Ordinal);
            Assert.Empty(cut.FindAll("b"));
            Assert.Empty(cut.FindAll("i"));
        }

        [Fact(DisplayName = "U-APPBAR-046 Subtitle-only renders no title or host label")]
        public void U_APPBAR_046_SubtitleOnly_RendersNoTitleOrHostLabel()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Subtitle, "3 unread"));

            Assert.Empty(cut.FindAll("[data-testid='appbar-title']"));
            Assert.Empty(cut.FindAll("[data-testid='appbar-title-area']"));
            Assert.Single(cut.FindAll("[data-testid='appbar-subtitle']"));
            Assert.Null(cut.Find(Root).GetAttribute("aria-labelledby"));
        }

        [Fact(DisplayName = "U-APPBAR-047 Null empty and whitespace title render no title")]
        public void U_APPBAR_047_EmptyTitle_RendersNoTitle()
        {
            foreach (string? title in new string?[] { null, "", "   " })
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                    .Add(bar => bar.Title, title));

                Assert.Empty(cut.FindAll("[data-testid='appbar-title']"));
                cut.Dispose();
            }
        }

        [Fact(DisplayName = "U-APPBAR-048 Invalid TitleLevel with no title stays silent")]
        public void U_APPBAR_048_InvalidTitleLevelWithoutTitle_StaysSilent()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.TitleLevel, 9));

            Assert.Empty(cut.FindAll("[data-testid='appbar-title']"));
        }

        [Fact(DisplayName = "U-APPBAR-049 Long and bidirectional title text remain intact")]
        public void U_APPBAR_049_LongAndBidirectionalTitle_RemainIntact()
        {
            const string LongTitle = "0123456789";
            const string Bidirectional = "🙂 مرحبا שלום";
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Title, LongTitle + Bidirectional));

            AngleSharp.Dom.IElement title = cut.Find("[data-testid='appbar-title']");
            Assert.Equal(LongTitle + Bidirectional, title.TextContent);
            Assert.Contains("e-appbar-title", title.ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-078 Dispose twice is idempotent")]
        public async Task U_APPBAR_078_DisposeTwice_IsIdempotent()
        {
            int createdCount = 0;
            int destroyedCount = 0;
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Created, EventCallback.Factory.Create<object>(this, _ => createdCount++))
                .Add(bar => bar.Destroyed, EventCallback.Factory.Create<object>(this, _ => destroyedCount++))
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.HideOnScroll, true)
                .Add(bar => bar.Placement, AppBarPlacement.Fixed));

            await cut.Instance.DisposeAsync();
            await cut.Instance.DisposeAsync();

            Assert.Equal(1, createdCount);
            Assert.Equal(1, destroyedCount);
        }

        [Fact(DisplayName = "U-APPBAR-079 Parameter changes after dispose do not render")]
        public async Task U_APPBAR_079_ParameterChangesAfterDispose_AreNoOps()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true));

            await cut.Instance.DisposeAsync();

            await cut.InvokeAsync(() => cut.Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(SfAppBar.Title)] = "After dispose",
                })));

            Assert.Equal("After dispose", cut.Instance.Title);
        }

        [Fact(DisplayName = "U-APPBAR-095 Created fires once across parameter changes")]
        public async Task U_APPBAR_095_Created_FiresOnceAcrossParameterChanges()
        {
            int createdCount = 0;
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Created, EventCallback.Factory.Create<object>(this, _ => createdCount++)));

            await cut.InvokeAsync(() => cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Title, "One")));
            await cut.InvokeAsync(() => cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Title, "Two")));

            Assert.Equal(1, createdCount);
        }

        [Fact(DisplayName = "U-APPBAR-096 Destroyed fires once with null payload")]
        public async Task U_APPBAR_096_Destroyed_FiresOnceWithNullPayload()
        {
            int destroyedCount = 0;
            object? payload = "not-null";
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Destroyed, EventCallback.Factory.Create<object>(this, value =>
                {
                    destroyedCount++;
                    payload = value;
                })));

            await cut.Instance.DisposeAsync();
            await cut.Instance.DisposeAsync();

            Assert.Equal(1, destroyedCount);
            Assert.Null(payload);
        }

        [Fact(DisplayName = "U-APPBAR-072 JS scroll state callback swaps lifted and hidden classes")]
        public void U_APPBAR_072_ScrollStateCallback_SwapsClasses()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Elevation, 4)
                .Add(bar => bar.Placement, AppBarPlacement.Sticky)
                .Add(bar => bar.HideOnScroll, true));

            cut.Instance.OnScrollStateChanged(true, true);
            cut.WaitForAssertion(() =>
            {
                AngleSharp.Dom.IElement root = cut.Find(Root);
                Assert.Contains("e-appbar-lifted", root.ClassList);
                Assert.Contains("e-appbar-hidden", root.ClassList);
                Assert.Equal("4", root.GetAttribute("data-elevation"));
            });

            cut.Instance.OnScrollStateChanged(false, false);
            cut.WaitForAssertion(() =>
            {
                AngleSharp.Dom.IElement root = cut.Find(Root);
                Assert.DoesNotContain("e-appbar-lifted", root.ClassList);
                Assert.DoesNotContain("e-appbar-hidden", root.ClassList);
                Assert.Equal("4", root.GetAttribute("data-elevation"));
            });
        }

        [Fact(DisplayName = "U-APPBAR-075 Turning effects off clears scroll state")]
        public void U_APPBAR_075_EffectsOff_ClearsScrollState()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Placement, AppBarPlacement.Sticky)
                .Add(bar => bar.LiftOnScroll, true)
                .Add(bar => bar.HideOnScroll, true));

            cut.Instance.OnScrollStateChanged(true, true);
            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Placement, AppBarPlacement.Sticky)
                .Add(bar => bar.LiftOnScroll, false)
                .Add(bar => bar.HideOnScroll, false));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.DoesNotContain("e-appbar-lifted", root.ClassList);
            Assert.DoesNotContain("e-appbar-hidden", root.ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-051 Contextual host with invisible companion shows own content")]
        public void U_APPBAR_051_ContextualInvisible_ShowsOwnContent()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.ChildContent, builder => builder.AddContent(0, "Own")));

            Assert.DoesNotContain("e-appbar-contextual", cut.Find(Root).ClassList);
            Assert.Empty(cut.FindAll("[data-testid='appbar-contextual-content']"));
            Assert.Contains("Own", cut.Find("[data-testid='appbar-content']").TextContent);
        }

        [Fact(DisplayName = "U-APPBAR-054 Visible companions restore in reverse visibility order")]
        public void U_APPBAR_054_Companions_RestoreInReverseVisibilityOrder()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.ChildContent, builder => builder.AddContent(0, "Own"))
                .AddChildContent<SfAppBarContextual>(a => a
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "A")))
                .AddChildContent<SfAppBarContextual>(b => b
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "B"))));

            cut.WaitForAssertion(() =>
            {
                Assert.Contains("B", cut.Find("[data-testid='appbar-contextual-content']").TextContent);
            });
        }

        [Fact(DisplayName = "U-APPBAR-060 Contextual true false true restores and reapplies companion")]
        public void U_APPBAR_060_ContextualToggle_RestoresAndReappliesCompanion()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.ChildContent, builder => builder.AddContent(0, "Own"))
                .AddChildContent<SfAppBarContextual>(child => child
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "Selected"))));

            cut.WaitForAssertion(() =>
                Assert.Contains("Selected", cut.Find("[data-testid='appbar-contextual-content']").TextContent));

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Contextual, false));
            Assert.Empty(cut.FindAll("[data-testid='appbar-contextual-content']"));
            Assert.Contains("Own", cut.Find("[data-testid='appbar-content']").TextContent);

            cut.SetParametersAndRender(parameters => parameters
                .Add(bar => bar.Contextual, true));
            cut.WaitForAssertion(() =>
                Assert.Contains("Selected", cut.Find("[data-testid='appbar-contextual-content']").TextContent));
        }

        [Fact(DisplayName = "U-APPBAR-066 Contextual states add no live region")]
        public void U_APPBAR_066_ContextualStates_AddNoLiveRegion()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.ChildContent, builder => builder.AddContent(0, "Own"))
                .AddChildContent<SfAppBarContextual>(child => child
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "Selected"))));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.False(root.HasAttribute("aria-live"));
            Assert.False(root.HasAttribute("role"));
            Assert.Empty(cut.FindAll("[role='status'], [role='alert'], [aria-live]"));
        }

        [Fact(DisplayName = "U-APPBAR-067 Contextual swap keeps title labelling and hidden own content")]
        public void U_APPBAR_067_ContextualSwap_KeepsTitleLabelAndHiddenOwnContent()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Contextual, true)
                .Add(bar => bar.Id, "photos")
                .Add(bar => bar.Title, "Photos")
                .Add(bar => bar.ShowBack, true)
                .AddChildContent<SfAppBarContextual>(child => child
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "Delete"))));

            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Find("[data-testid='appbar-content']").HasAttribute("hidden"));
                Assert.True(cut.Find("[data-testid='appbar-content']").HasAttribute("inert"));
                Assert.Equal("photos-title", cut.Find(Root).GetAttribute("aria-labelledby"));
                Assert.NotEmpty(cut.FindAll("[data-testid='appbar-back']"));
                Assert.Contains("Photos", cut.Find("[data-testid='appbar-title']").TextContent);
            });
        }

        [Fact(DisplayName = "U-APPBAR-065 No contextual focusable element warns exactly")]
        public void U_APPBAR_065_NoFocusableContextualElement_WarnsExactly()
        {
            Phase5ContextualLogger logger = new();
            Services.AddScoped<ILogger<SfAppBarContextual>>(_ => logger);
            Func<IServiceProvider,bool>? previousOverride = SfAppBar.DevelopmentEnvironmentOverride;
            SfAppBar.DevelopmentEnvironmentOverride = _ => true;

            try
            {
                IRenderedComponent<SfAppBarContextual> cut = RenderComponent<SfAppBarContextual>(parameters => parameters
                    .Add(p => p.Visible, false));
                cut.Instance.WarnNoFocusableElement("selection");

                Assert.Single(logger.Messages);
                Assert.Equal(
                    "SfAppBarContextual: The contextual content has no focusable element; focus could not be moved into app bar 'selection'.",
                    logger.Messages[0]);
            }
            finally
            {
                SfAppBar.DevelopmentEnvironmentOverride = previousOverride;
            }
        }

        private sealed class Phase5ContextualLogger : ILogger<SfAppBarContextual>
        {
            public List<string> Messages { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                Messages.Add(formatter(state, exception));
            }
        }

        [Fact(DisplayName = "U-APPBAR-028 Startup RTL setting updates host")]
        public void U_APPBAR_028_RtlSetting_UpdatesHost()
        {
            Services.GetRequiredService<SyncfusionBlazorToolkitService>().EnableRtl(true);
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Contains("e-rtl", root.ClassList);
            Assert.Equal("rtl", root.GetAttribute("dir"));
        }

        [Fact(DisplayName = "U-APPBAR-029 Runtime RTL setting gains and loses state")]
        public void U_APPBAR_029_RuntimeRtlSetting_GainsAndLosesState()
        {
            SyncfusionBlazorToolkitService service = Services.GetRequiredService<SyncfusionBlazorToolkitService>();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();

            service.EnableRtl(true);
            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.CssClass, "rtl-change"));
            Assert.Contains("e-rtl", cut.Find(Root).ClassList);
            Assert.Equal("rtl", cut.Find(Root).GetAttribute("dir"));

            service.EnableRtl(false);
            cut.SetParametersAndRender(parameters => parameters.Add(bar => bar.CssClass, "rtl-change"));
            Assert.DoesNotContain("e-rtl", cut.Find(Root).ClassList);
            Assert.Null(cut.Find(Root).GetAttribute("dir"));
        }

        [Fact(DisplayName = "U-APPBAR-030 Undefined enum values fall back to defaults")]
        public void U_APPBAR_030_UndefinedEnumValues_FallBackToDefaults()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(bar => bar.Mode, (AppBarMode)9)
                .Add(bar => bar.Position, (AppBarPosition)5)
                .Add(bar => bar.Placement, (AppBarPlacement)7)
                .Add(bar => bar.Color, (AppBarColor)99));

            AngleSharp.Dom.IElement root = cut.Find(Root);
            Assert.Equal("HEADER", root.TagName);
            Assert.Contains("e-appbar", root.ClassList);
            Assert.DoesNotContain("e-appbar-prominent", root.ClassList);
            Assert.DoesNotContain("e-appbar-dense", root.ClassList);
            Assert.DoesNotContain("e-appbar-sticky", root.ClassList);
            Assert.DoesNotContain("e-appbar-fixed", root.ClassList);
            Assert.DoesNotContain("e-appbar-bottom", root.ClassList);
        }

        private sealed class AppBarStatefulChild : ComponentBase
        {
            public static int InitializedCount { get; set; }

            protected override void OnInitialized()
            {
                InitializedCount++;
            }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.AddContent(0, "Stateful");
            }
        }
    }
}
