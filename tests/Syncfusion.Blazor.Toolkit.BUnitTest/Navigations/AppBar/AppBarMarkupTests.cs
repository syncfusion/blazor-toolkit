using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Syncfusion.Blazor.Toolkit.Tests;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    /// <summary>
    /// Slice 1 public API and markup facts from Spec.md §4.1 and API.md.
    /// </summary>
    [Collection(Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar.AppBarEnvironmentCollection.Name)]
    public class AppBarMarkupTests : BunitTestContext
    {
        public AppBarMarkupTests()
        {
            Services.AddSingleton(new AppBarTestHostEnvironment("Development"));
            SfAppBar.DevelopmentEnvironmentOverride = services =>
            {
                AppBarTestHostEnvironment? host = services.GetService<AppBarTestHostEnvironment>();
                AppBarTestWebAssemblyHostEnvironment? webAssembly =
                    services.GetService<AppBarTestWebAssemblyHostEnvironment>();
                return host?.EnvironmentName.Equals("Development", StringComparison.OrdinalIgnoreCase) == true
                    || webAssembly?.Environment.Equals("Development", StringComparison.OrdinalIgnoreCase) == true;
            };
        }

        [Fact(DisplayName = "U-APPBAR-080 Static scroll effect logs a customer-safe warning once")]
        public void U_APPBAR_080_StaticScrollEffect_WarnsThroughLoggerOnce()
        {
            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);

            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "static-bar")
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.HideOnScroll, true));

            cut.SetParametersAndRender(parameters => parameters
                .Add(p => p.Id, "static-bar")
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.HideOnScroll, true));

            Assert.Contains(
                "SfAppBar: HideOnScroll has no effect on app bar 'static-bar' because Placement is Static.",
                logger.Messages);
            Assert.Equal(1, logger.Messages.Count(message =>
                message.Contains("HideOnScroll", StringComparison.Ordinal)));
        }

        [Fact(DisplayName = "U-APPBAR-103 Both static scroll effects warn separately and once")]
        public void U_APPBAR_103_BothStaticScrollEffects_WarnSeparatelyAndOnce()
        {
            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);

            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "static-bar")
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.LiftOnScroll, true)
                .Add(p => p.HideOnScroll, true));

            cut.SetParametersAndRender(parameters => parameters
                .Add(p => p.Id, "static-bar")
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.LiftOnScroll, true)
                .Add(p => p.HideOnScroll, true));

            Assert.Contains("SfAppBar: LiftOnScroll has no effect on app bar 'static-bar' because Placement is Static.", logger.Messages);
            Assert.Contains("SfAppBar: HideOnScroll has no effect on app bar 'static-bar' because Placement is Static.", logger.Messages);
            Assert.Single(logger.Messages, message => message.Contains("LiftOnScroll", StringComparison.Ordinal));
            Assert.Single(logger.Messages, message => message.Contains("HideOnScroll", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-APPBAR-104 Production host does not log AppBar warnings")]
        public void U_APPBAR_104_ProductionHost_DoesNotLogWarnings()
        {
            Services.RemoveAll<AppBarTestHostEnvironment>();
            Services.AddSingleton(new AppBarTestHostEnvironment("Production"));

            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);
            AppBarContextualTestLogger contextualLogger = new();
            Services.AddScoped<ILogger<SfAppBarContextual>>(_ => contextualLogger);

            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "production-bar")
                .Add(p => p.Elevation, -1)
                .Add(p => p.Title, "Inbox")
                .Add(p => p.TitleLevel, 9)
                .Add(p => p.DrawerInsetStart, "280px;bad")
                .Add(p => p.Mode, (AppBarMode)999)
                .Add(p => p.Position, (AppBarPosition)999)
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.Color, (AppBarColor)999)
                .Add(p => p.LiftOnScroll, true)
                .Add(p => p.HideOnScroll, true));

            cut.Instance.OnScrollTargetMissing();
            cut.Instance.WarnMultipleContextualHosts();
            RenderComponent<SfAppBarContextual>(parameters => parameters
                .Add(p => p.Visible, true));

            Assert.Empty(logger.Messages);
            Assert.Empty(contextualLogger.Messages);
        }

        [Fact(DisplayName = "U-APPBAR-105 Development host logs exact lifecycle warnings once")]
        public void U_APPBAR_105_DevelopmentHost_LogsExactLifecycleWarningsOnce()
        {
            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);

            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "development-bar"));

            cut.Instance.OnScrollTargetMissing();
            cut.Instance.OnScrollTargetMissing();
            cut.Instance.WarnMultipleContextualHosts();
            cut.Instance.WarnMultipleContextualHosts();

            Assert.Contains(
                "SfAppBar: ScrollTarget does not refer to a rendered element on app bar 'development-bar'; the nearest scrollable ancestor is used.",
                logger.Messages);
            Assert.Contains(
                "SfAppBar: Another app bar already hosts contextual content; app bar 'development-bar' does not show it.",
                logger.Messages);
            Assert.Single(logger.Messages, message => message.Contains("ScrollTarget", StringComparison.Ordinal));
            Assert.Single(logger.Messages, message => message.Contains("Another app bar", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-APPBAR-109 Visible contextual companion without a host warns once")]
        public void U_APPBAR_109_VisibleContextualWithoutHost_LogsWarningOnce()
        {
            AppBarContextualTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBarContextual>>(_ => logger);

            var cut = RenderComponent<SfAppBarContextual>(parameters => parameters
                .Add(p => p.Visible, true));

            cut.SetParametersAndRender(parameters => parameters
                .Add(p => p.Visible, true));

            Assert.Equal(
                ["SfAppBarContextual: No app bar with Contextual set is rendered; the contextual content is not shown."],
                logger.Messages);
        }

        [Fact(DisplayName = "U-APPBAR-108 WebAssembly Development host logs configuration warnings")]
        public void U_APPBAR_108_WebAssemblyDevelopmentHost_LogsConfigurationWarnings()
        {
            Services.RemoveAll<AppBarTestHostEnvironment>();
            Services.RemoveAll<AppBarTestWebAssemblyHostEnvironment>();
            Services.AddSingleton(new AppBarTestWebAssemblyHostEnvironment("Development"));

            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);

            RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "wasm-bar")
                .Add(p => p.Placement, AppBarPlacement.Static)
                .Add(p => p.HideOnScroll, true));

            Assert.Equal(
                ["SfAppBar: HideOnScroll has no effect on app bar 'wasm-bar' because Placement is Static."],
                logger.Messages);
        }

        [Fact(DisplayName = "U-APPBAR-106 Undocumented Inset parameters are absent")]
        public void U_APPBAR_106_UndocumentedInsetParameters_AreAbsent()
        {
            Type appBarType = typeof(SfAppBar);

            Assert.Null(appBarType.GetProperty("InsetStart"));
            Assert.Null(appBarType.GetProperty("InsetEnd"));
            Assert.Null(appBarType.GetProperty("InsetTop"));
            Assert.Null(appBarType.GetProperty("InsetBottom"));
            Assert.NotNull(appBarType.GetProperty("DrawerInsetStart"));
            Assert.NotNull(appBarType.GetProperty("DrawerInsetEnd"));
        }

        [Fact(DisplayName = "U-APPBAR-110 Public enum values match the API contract")]
        public void U_APPBAR_110_PublicEnumValues_MatchApiContract()
        {
            Assert.Equal(1, (int)AppBarPlacement.Sticky);
            Assert.Equal(2, (int)AppBarPlacement.Fixed);
            Assert.Equal(4, (int)AppBarColor.Info);
            Assert.Equal(5, (int)AppBarColor.Warning);
            Assert.Equal(6, (int)AppBarColor.Danger);
        }

        [Fact(DisplayName = "U-APPBAR-107 Exact silent and warning cases")]
        public void U_APPBAR_107_InvalidCases_WarnExactlyOrStaySilent()
        {
            AppBarTestLogger logger = new();
            Services.AddScoped<ILogger<SfAppBar>>(_ => logger);

            RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "warning-bar")
                .Add(p => p.Elevation, -1)
                .Add(p => p.Title, "SECRET-T")
                .Add(p => p.Subtitle, "SECRET-S")
                .Add(p => p.BackLabel, "SECRET-B")
                .Add(p => p.TitleLevel, 9)
                .Add(p => p.DrawerInsetStart, "SECRET;")
                .Add(p => p.ShowBack, true)
                .Add(p => p.DrawerInsetEnd, "12px")
                .Add(p => p.Mode, (AppBarMode)999)
                .Add(p => p.Position, (AppBarPosition)999)
                .Add(p => p.Placement, (AppBarPlacement)999)
                .Add(p => p.Color, (AppBarColor)999));

            Assert.Contains("SfAppBar: Elevation is negative on app bar 'warning-bar'; 0 is used.", logger.Messages);
            Assert.Contains("SfAppBar: TitleLevel must be between 1 and 6 on app bar 'warning-bar'; the title renders as plain text.", logger.Messages);
            Assert.Contains("SfAppBar: DrawerInsetStart on app bar 'warning-bar' contains characters that are not allowed in a CSS length; 0 is used.", logger.Messages);
            Assert.Contains("SfAppBar: Mode has an invalid value on app bar 'warning-bar'; the default is used.", logger.Messages);
            Assert.Contains("SfAppBar: Position has an invalid value on app bar 'warning-bar'; the default is used.", logger.Messages);
            Assert.Contains("SfAppBar: Placement has an invalid value on app bar 'warning-bar'; the default is used.", logger.Messages);
            Assert.Contains("SfAppBar: Color has an invalid value on app bar 'warning-bar'; the default is used.", logger.Messages);
            Assert.DoesNotContain(logger.Messages, message => message.Contains("SECRET", StringComparison.Ordinal));

            RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "silent-bar")
                .Add(p => p.Elevation, 9)
                .Add(p => p.TitleLevel, 9)
                .Add(p => p.ScrollTarget, null)
                .Add(p => p.BackLabel, "   "));

            Assert.DoesNotContain(logger.Messages, message => message.Contains("silent-bar", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "U-APPBAR-095 Created and Destroyed use EventCallback<object>")]
        public void U_APPBAR_095_LifecycleEvents_UseObjectCallbacks()
        {
            Type eventType = typeof(SfAppBar);

            Assert.Equal(typeof(EventCallback<object>), eventType.GetProperty(nameof(SfAppBar.Created))?.PropertyType);
            Assert.Equal(typeof(EventCallback<object>), eventType.GetProperty(nameof(SfAppBar.Destroyed))?.PropertyType);
        }

        [Fact(DisplayName = "U-APPBAR-096 Lifecycle payloads are null")]
        public void U_APPBAR_096_LifecyclePayloads_AreNull()
        {
            object? createdPayload = null;
            object? destroyedPayload = null;
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Created, EventCallback.Factory.Create<object>(this, payload => createdPayload = payload))
                .Add(p => p.Destroyed, EventCallback.Factory.Create<object>(this, payload => destroyedPayload = payload))
                .Add(p => p.ChildContent, builder => builder.AddContent(0, "Own")));

            Assert.Null(createdPayload);

            cut.Dispose();
            Assert.Null(destroyedPayload);
        }

        [Fact(DisplayName = "U-APPBAR-050 Contextual swap preserves own content hidden and inert")]
        public void U_APPBAR_050_ContextualSwap_PreservesOwnContentHiddenAndInert()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Contextual, true)
                .Add(p => p.Title, "Inbox")
                .Add(p => p.ChildContent, builder =>
                {
                    builder.OpenElement(0, "button");
                    builder.AddContent(1, "Own action");
                    builder.CloseElement();
                })
                .AddChildContent<SfAppBarContextual>(child => child
                    .Add(p => p.Visible, true)
                    .Add(p => p.ChildContent, builder => builder.AddContent(0, "Selected"))));

            cut.WaitForAssertion(() =>
            {
                var ownContent = cut.Find("[data-testid=appbar-content]");
                Assert.True(ownContent.HasAttribute("hidden"));
                Assert.True(ownContent.HasAttribute("inert"));
                Assert.Contains("Own action", ownContent.TextContent);
                Assert.Contains("Selected", cut.Find("[data-testid=appbar-contextual-content]").TextContent);
            });
        }

        [Fact(DisplayName = "U-APPBAR-110 Contextual visibility updates the host in both directions")]
        public async Task U_APPBAR_110_ContextualVisibility_UpdatesHostInBothDirections()
        {
            var cut = RenderComponent<ContextualVisibilityHarness>();
            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Find("[data-testid=appbar-content]").HasAttribute("hidden"));
                Assert.Contains("e-appbar-contextual", cut.Find("[data-testid=appbar-root]").ClassName);
                Assert.Contains("Selected", cut.Find("[data-testid=appbar-contextual-content]").TextContent);
            });

            await cut.InvokeAsync(() => cut.Instance.SetVisible(false));

            cut.WaitForAssertion(() =>
            {
                Assert.False(
                    cut.Find("[data-testid=appbar-content]").HasAttribute("hidden"),
                    $"Visible={cut.FindComponent<SfAppBarContextual>().Instance.Visible}");
                Assert.DoesNotContain("e-appbar-contextual", cut.Find("[data-testid=appbar-root]").ClassName);
                Assert.Empty(cut.FindAll("[data-testid=appbar-contextual-content]"));
            });

            await cut.InvokeAsync(() => cut.Instance.SetVisible(true));

            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Find("[data-testid=appbar-content]").HasAttribute("hidden"));
                Assert.Contains("e-appbar-contextual", cut.Find("[data-testid=appbar-root]").ClassName);
                Assert.Contains("Selected", cut.Find("[data-testid=appbar-contextual-content]").TextContent);
            });
        }

        [Fact(DisplayName = "U-APPBAR-012 Generated id is appbar-n and stays stable across parameter changes")]
        public void U_APPBAR_012_GeneratedId_IsStableAppBarPrefix()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Title, "Inbox"));

            var root = cut.Find("[data-testid=appbar-root]");
            var id = root.GetAttribute("id");
            Assert.NotNull(id);
            Assert.Matches("^appbar-[0-9]+$", id!);
            Assert.DoesNotContain("-", id!.Substring(7));

            cut.SetParametersAndRender(parameters => parameters
                .Add(p => p.Title, "Inbox")
                .Add(p => p.CssClass, "again"));

            Assert.Equal(id, cut.Find("[data-testid=appbar-root]").GetAttribute("id"));
            Assert.Equal(id + "-title", cut.Find("[data-testid=appbar-title]").GetAttribute("id"));
        }

        [Fact(DisplayName = "U-APPBAR-013 Id wins over HtmlAttributes id")]
        public void U_APPBAR_013_Id_WinsOverHtmlAttribute()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "host-id")
                .Add(p => p.HtmlAttributes, new Dictionary<string, object>
                {
                    ["id"] = "attribute-id",
                    ["data-region"] = "top",
                }));

            var root = cut.Find("[data-testid=appbar-root]");
            Assert.Equal("host-id", root.GetAttribute("id"));
            Assert.Equal("appbar-root", root.GetAttribute("data-testid"));
            Assert.Equal("top", root.GetAttribute("data-region"));
        }

        [Fact(DisplayName = "U-APPBAR-098 HtmlAttributes id is used when Id is empty")]
        public void U_APPBAR_098_HtmlAttributesId_UsedWhenIdEmpty()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Id, "   ")
                .Add(p => p.HtmlAttributes, new Dictionary<string, object>
                {
                    ["id"] = "from-attributes",
                }));

            Assert.Equal("from-attributes", cut.Find("[data-testid=appbar-root]").GetAttribute("id"));
        }

        [Fact(DisplayName = "U-APPBAR-019 Default elevation omits data-elevation")]
        public void U_APPBAR_019_DefaultElevation_OmitsAttribute()
        {
            var cut = RenderComponent<SfAppBar>();

            Assert.Null(cut.Find("[data-testid=appbar-root]").GetAttribute("data-elevation"));
        }

        [Fact(DisplayName = "U-APPBAR-020 Elevation clamps below zero and above five")]
        public void U_APPBAR_020_Elevation_Clamps()
        {
            var low = RenderComponent<SfAppBar>(parameters => parameters.Add(p => p.Elevation, -1));
            var high = RenderComponent<SfAppBar>(parameters => parameters.Add(p => p.Elevation, 9));

            Assert.Equal("0", low.Find("[data-testid=appbar-root]").GetAttribute("data-elevation"));
            Assert.Equal("5", high.Find("[data-testid=appbar-root]").GetAttribute("data-elevation"));
        }

        [Fact(DisplayName = "U-APPBAR-021 Inherit and Transparent null elevation resolve to zero")]
        public void U_APPBAR_021_InheritAndTransparent_ResolveElevationZero()
        {
            var inherit = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Color, AppBarColor.Inherit));
            var transparent = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Color, AppBarColor.Transparent));

            Assert.Equal("0", inherit.Find("[data-testid=appbar-root]").GetAttribute("data-elevation"));
            Assert.Equal("0", transparent.Find("[data-testid=appbar-root]").GetAttribute("data-elevation"));
        }

        [Fact(DisplayName = "U-APPBAR-092 Lifted class does not change the elevation attribute")]
        public void U_APPBAR_092_Lifted_KeepsElevationAttribute()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Elevation, 1)
                .Add(p => p.CssClass, "e-appbar-lifted"));

            var root = cut.Find("[data-testid=appbar-root]");
            Assert.Equal("1", root.GetAttribute("data-elevation"));
            Assert.Contains("e-appbar-lifted", root.ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-032 Back icon uses e-icons e-appbar-back-icon")]
        public void U_APPBAR_032_BackIcon_UsesIconClasses()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.ShowBack, true)
                .Add(p => p.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => { })));

            var icon = cut.Find("[data-testid=appbar-back] .e-appbar-back-icon");
            Assert.Contains("e-icons", icon.ClassList);
            Assert.Contains("e-appbar-back-icon", icon.ClassList);
        }

        [Fact(DisplayName = "U-APPBAR-061 Companion CssClass and unmatched attributes land on the contextual wrapper")]
        public void U_APPBAR_061_CompanionAttributes_LandOnWrapper()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.Contextual, true)
                .Add(p => p.Title, "Inbox")
                .AddChildContent<SfAppBarContextual>(child => child
                    .Add(p => p.Visible, true)
                    .Add(p => p.CssClass, "selection-bar")
                    .Add(p => p.HtmlAttributes, new Dictionary<string, object>
                    {
                        ["class"] = "from-attributes",
                        ["data-role"] = "selection",
                        ["id"] = "must-not-win",
                        ["data-testid"] = "must-not-win",
                    })
                    .AddChildContent("Selected")));

            cut.WaitForAssertion(() =>
            {
                var wrapper = cut.Find("[data-testid=appbar-contextual-content]");
                Assert.Contains("e-appbar-contextual-content", wrapper.ClassList);
                Assert.Contains("selection-bar", wrapper.ClassList);
                Assert.Contains("from-attributes", wrapper.ClassList);
                Assert.Equal("selection", wrapper.GetAttribute("data-role"));
                Assert.Equal("appbar-contextual-content", wrapper.GetAttribute("data-testid"));
                Assert.DoesNotContain("must-not-win", wrapper.GetAttribute("id") ?? string.Empty);
            });
            Assert.Empty(cut.FindAll(".e-appbar-contextual-source"));
        }


        [Fact(DisplayName = "U-APPBAR-099 Author color in unmatched style is preserved")]
        public void U_APPBAR_099_AuthorStyle_IsPreserved()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.HtmlAttributes, new Dictionary<string, object>
                {
                    ["style"] = "color: red",
                }));

            var style = cut.Find("[data-testid=appbar-root]").GetAttribute("style") ?? string.Empty;
            Assert.Contains("color: red", style);
        }

        [Fact(DisplayName = "U-APPBAR-032b Leading region exposes appbar-leading")]
        public void U_APPBAR_032b_LeadingRegion_ExposesTestId()
        {
            var cut = RenderComponent<SfAppBar>(parameters => parameters
                .Add(p => p.ShowBack, true)
                .Add(p => p.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => { })));

            Assert.NotNull(cut.Find("[data-testid=appbar-leading]"));
        }

        private sealed class AppBarTestLogger : ILogger<SfAppBar>
        {
            public List<string> Messages { get; } = [];

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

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

        private sealed class AppBarContextualTestLogger : ILogger<SfAppBarContextual>
        {
            public List<string> Messages { get; } = [];

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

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

        private sealed class ContextualVisibilityHarness : ComponentBase
        {
            private bool _visible = true;

            public void SetVisible(bool visible)
            {
                _visible = visible;
                StateHasChanged();
            }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<SfAppBar>(0);
                builder.AddAttribute(1, nameof(SfAppBar.Contextual), true);
                builder.AddAttribute(2, nameof(SfAppBar.Title), "Inbox");
                builder.AddAttribute(3, nameof(SfAppBar.ChildContent), (RenderFragment)(childBuilder =>
                {
                    childBuilder.OpenComponent<SfAppBarContextual>(0);
                    childBuilder.AddAttribute(1, nameof(SfAppBarContextual.Visible), _visible);
                    childBuilder.AddAttribute(2, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(contextualBuilder =>
                        contextualBuilder.AddContent(0, "Selected")));
                    childBuilder.CloseComponent();
                }));
                builder.CloseComponent();
            }
        }

        private sealed class AppBarTestHostEnvironment
        {
            public AppBarTestHostEnvironment(string environmentName)
            {
                EnvironmentName = environmentName;
            }

            public string EnvironmentName { get; set; }
        }

        private sealed class AppBarTestWebAssemblyHostEnvironment
        {
            public AppBarTestWebAssemblyHostEnvironment(string environment)
            {
                Environment = environment;
            }

            public string Environment { get; }

            public string BaseAddress { get; } = "https://localhost/";
        }
    }
}
