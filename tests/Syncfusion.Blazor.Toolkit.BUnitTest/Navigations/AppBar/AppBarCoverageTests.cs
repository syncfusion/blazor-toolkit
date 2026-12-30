using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Syncfusion.Blazor.Toolkit.Tests;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.BUnitTest.Navigations.AppBar
{
    /// <summary>
    /// TEST-MATRIX rows for contextual stacking, script interop, static rendering, localization, overflow markup and
    /// cross-cutting accessibility invariants that the older AppBar test files did not cover.
    /// </summary>
    [Collection(AppBarEnvironmentCollection.Name)]
    public sealed class AppBarCoverageTests : BunitTestContext, IDisposable
    {
        private const string ScriptPath = "./_content/Syncfusion.Blazor.Toolkit/scripts/appbar.js";
        private const string Root = "[data-testid='appbar-root']";
        private const string Own = "[data-testid='appbar-content']";
        private const string ContextualContent = "[data-testid='appbar-contextual-content']";

        private readonly Func<IServiceProvider, bool>? _previousOverride;

        public AppBarCoverageTests()
        {
            _previousOverride = SfAppBar.DevelopmentEnvironmentOverride;
            SfAppBar.DevelopmentEnvironmentOverride = services => services.GetService<DevelopmentFlag>() is not null;
        }

        void IDisposable.Dispose()
        {
            SfAppBar.DevelopmentEnvironmentOverride = _previousOverride;
            Dispose();
        }

        private BunitJSModuleInterop SetupModule()
        {
            BunitJSModuleInterop module = JSInterop.SetupModule(ScriptPath);
            module.Mode = JSRuntimeMode.Loose;
            return module;
        }

        private static int Count(BunitJSModuleInterop module, string identifier) =>
            module.Invocations.Count(invocation => invocation.Identifier == identifier);

        // ---------- Localization ----------

        [Fact(DisplayName = "U-APPBAR-034 Localized AppBar_Back names the back button")]
        public void U_APPBAR_034_LocalizedBackLabel()
        {
            Services.AddSingleton<IStringLocalizer>(new CultureLocalizer());
            using CultureScope _ = new("fr-FR");

            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.ShowBack, true));

            Assert.Equal("Retour", cut.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
        }

        [Fact(DisplayName = "U-APPBAR-083 Resource keys exist and AppBar markup has no hard-coded user-facing literal")]
        public void U_APPBAR_083_ResourceKeysAndNoLiterals()
        {
            string resx = File.ReadAllText(RepoFile("src", "Base", "SfToolkitResources.resx"));
            foreach (string key in new[] { "AppBar_Back", "AppBar_More", "AppBar_Actions", "AppBar_Action" })
            {
                Assert.Equal(1, CountOccurrences(resx, "<data name=\"" + key + "\""));
            }

            string razor = File.ReadAllText(RepoFile("src", "Components", "Navigations", "AppBar", "SfAppBar.razor"));
            Assert.DoesNotMatch("aria-label=\"[^@\"]", razor);
            Assert.DoesNotMatch("title=\"[^@\"]", razor);
        }

        [Fact(DisplayName = "U-APPBAR-084 Culture change at run time renames the back button on the next render")]
        public void U_APPBAR_084_CultureChangeRenamesBackButton()
        {
            Services.AddSingleton<IStringLocalizer>(new CultureLocalizer());
            IRenderedComponent<SfAppBar> cut;
            using (new CultureScope("en-US"))
            {
                cut = RenderComponent<SfAppBar>(p => p.Add(x => x.ShowBack, true));
                Assert.Equal("Back", cut.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
            }

            using (new CultureScope("fr-FR"))
            {
                cut.SetParametersAndRender(p => p.Add(x => x.ShowBack, true));
                Assert.Equal("Retour", cut.Find("[data-testid='appbar-back']").GetAttribute("aria-label"));
            }
        }

        [Fact(DisplayName = "U-APPBAR-114 Overflow toggle and menu render hidden, wired and localized")]
        public void U_APPBAR_114_OverflowMarkupIsLocalized()
        {
            Services.AddSingleton<IStringLocalizer>(new CultureLocalizer());
            using CultureScope _ = new("fr-FR");

            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.Id, "bar"));

            AngleSharp.Dom.IElement toggle = cut.Find("[data-appbar-overflow-toggle]");
            Assert.Equal("BUTTON", toggle.TagName);
            Assert.Equal("button", toggle.GetAttribute("type"));
            Assert.True(toggle.HasAttribute("hidden"));
            Assert.Equal("Plus d'actions", toggle.GetAttribute("aria-label"));
            Assert.Equal("menu", toggle.GetAttribute("aria-haspopup"));
            Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
            Assert.Equal("bar-overflow-menu", toggle.GetAttribute("aria-controls"));
            Assert.Equal("true", toggle.QuerySelector(".e-appbar-overflow-icon")?.GetAttribute("aria-hidden"));

            AngleSharp.Dom.IElement menu = cut.Find("#bar-overflow-menu");
            Assert.Equal("menu", menu.GetAttribute("role"));
            Assert.Equal("Actions de la barre", menu.GetAttribute("aria-label"));
            Assert.True(menu.HasAttribute("hidden"));
            Assert.Empty(menu.Children);
        }

        // ---------- Script interop ----------

        [Fact(DisplayName = "U-APPBAR-068 Without effects the module attaches pointer and overflow behavior once and no scroll listener")]
        public void U_APPBAR_068_DefaultsAttachOnlyInteractionAndOverflow()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.Placement, AppBarPlacement.Sticky));
            cut.SetParametersAndRender(p => p.Add(x => x.Title, "Again"));
            cut.SetParametersAndRender(p => p.Add(x => x.Title, "And again"));

            Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "import"
                && invocation.Arguments.Count > 0 && Equals(invocation.Arguments[0], ScriptPath));
            Assert.Equal(1, Count(module, "attachInteractions"));
            Assert.Equal(1, Count(module, "initializeOverflow"));
            Assert.Equal(0, Count(module, "attach"));
            Assert.Equal(0, Count(module, "update"));
        }

        [Fact(DisplayName = "U-APPBAR-115 initializeOverflow receives the localized fallback item label")]
        public void U_APPBAR_115_InitializeOverflowReceivesFallbackLabel()
        {
            Services.AddSingleton<IStringLocalizer>(new CultureLocalizer());
            using CultureScope _ = new("fr-FR");
            BunitJSModuleInterop module = SetupModule();

            RenderComponent<SfAppBar>();

            JSRuntimeInvocation invocation = Assert.Single(module.Invocations, i => i.Identifier == "initializeOverflow");
            Dictionary<string, string> options = Assert.IsType<Dictionary<string, string>>(invocation.Arguments[1]);
            Assert.Equal("Action de la barre", options["fallbackLabel"]);
        }

        [Fact(DisplayName = "U-APPBAR-069 Scroll effects attach once, then update with the new options")]
        public void U_APPBAR_069_ScrollEffectsAttachThenUpdate()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.LiftOnScroll, true)
                .Add(x => x.Placement, AppBarPlacement.Sticky));

            JSRuntimeInvocation attach = Assert.Single(module.Invocations, i => i.Identifier == "attach");
            Assert.Equal(true, attach.Arguments[2]);
            Assert.Equal(false, attach.Arguments[3]);

            cut.SetParametersAndRender(p => p
                .Add(x => x.LiftOnScroll, true)
                .Add(x => x.HideOnScroll, true)
                .Add(x => x.Placement, AppBarPlacement.Fixed));

            JSRuntimeInvocation update = module.Invocations.Last(i => i.Identifier == "update");
            Assert.Equal(true, update.Arguments[2]);
            Assert.Equal(true, update.Arguments[3]);
            Assert.Single(module.Invocations, i => i.Identifier == "attach");
        }

        [Fact(DisplayName = "U-APPBAR-070 Static placement attaches no scroll listener and warns once per effect")]
        public void U_APPBAR_070_StaticPlacementNoListener()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);
            BunitJSModuleInterop module = SetupModule();

            RenderComponent<SfAppBar>(p => p
                .Add(x => x.Id, "static")
                .Add(x => x.LiftOnScroll, true)
                .Add(x => x.HideOnScroll, true));

            Assert.Equal(0, Count(module, "attach"));
            Assert.Equal(0, Count(module, "update"));
            Assert.Equal(2, logger.Messages.Count(m => m.Contains("because Placement is Static", StringComparison.Ordinal)));
        }

        [Fact(DisplayName = "U-APPBAR-071 Static to Sticky to Static attaches then detaches and clears scroll classes")]
        public void U_APPBAR_071_PlacementTransitionsAttachAndDetach()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.HideOnScroll, true));
            Assert.Equal(0, Count(module, "attach"));

            cut.SetParametersAndRender(p => p.Add(x => x.Placement, AppBarPlacement.Sticky));
            Assert.Equal(1, Count(module, "attach"));
            cut.Instance.OnScrollStateChanged(true, true);

            cut.SetParametersAndRender(p => p.Add(x => x.Placement, AppBarPlacement.Static));
            Assert.Equal(1, Count(module, "detach"));
            cut.WaitForAssertion(() =>
            {
                Assert.DoesNotContain("e-appbar-hidden", cut.Find(Root).ClassList);
                Assert.DoesNotContain("e-appbar-lifted", cut.Find(Root).ClassList);
            });
        }

        [Fact(DisplayName = "U-APPBAR-073 ScrollTarget changes are passed to the script; effects off detaches without warning")]
        public void U_APPBAR_073_ScrollTargetChanges()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);
            BunitJSModuleInterop module = SetupModule();
            ElementReference first = new("first");
            ElementReference second = new("second");

            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Placement, AppBarPlacement.Sticky)
                .Add(x => x.HideOnScroll, true)
                .Add(x => x.ScrollTarget, first));
            Assert.Equal("first", ((ElementReference)module.Invocations.Single(i => i.Identifier == "attach").Arguments[1]!).Id);

            cut.SetParametersAndRender(p => p.Add(x => x.ScrollTarget, second));
            Assert.Equal("second", ((ElementReference)module.Invocations.Last(i => i.Identifier == "update").Arguments[1]!).Id);

            cut.SetParametersAndRender(p => p.Add(x => x.HideOnScroll, false));
            Assert.Equal(1, Count(module, "detach"));
            Assert.Empty(logger.Messages);
        }

        [Fact(DisplayName = "U-APPBAR-074 A disconnected ScrollTarget reported by the script warns once")]
        public void U_APPBAR_074_MissingScrollTargetWarnsOnce()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.Id, "bar"));

            cut.Instance.OnScrollTargetMissing();
            cut.Instance.OnScrollTargetMissing();

            Assert.Single(logger.Messages);
            Assert.Equal("SfAppBar: ScrollTarget does not refer to a rendered element on app bar 'bar'; the nearest scrollable ancestor is used.", logger.Messages[0]);
        }

        [Fact(DisplayName = "U-APPBAR-076 A contextual swap shows a hidden bar and calls show")]
        public void U_APPBAR_076_ContextualSwapShowsHiddenBar()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Contextual, true)
                .Add(x => x.Placement, AppBarPlacement.Sticky)
                .Add(x => x.HideOnScroll, true)
                .AddChildContent<SfAppBarContextual>(c => c.Add(x => x.Visible, false)));
            cut.Instance.OnScrollStateChanged(false, true);
            cut.WaitForAssertion(() => Assert.Contains("e-appbar-hidden", cut.Find(Root).ClassList));

            cut.FindComponent<SfAppBarContextual>().SetParametersAndRender(c => c.Add(x => x.Visible, true));

            cut.WaitForAssertion(() =>
            {
                Assert.DoesNotContain("e-appbar-hidden", cut.Find(Root).ClassList);
                Assert.NotEmpty(cut.FindAll(ContextualContent));
                Assert.True(Count(module, "show") >= 1);
            });
        }

        [Fact(DisplayName = "U-APPBAR-077 Dispose survives a disconnected detach and releases the module")]
        public async Task U_APPBAR_077_DisposeSurvivesDisconnectedDetach()
        {
            BunitJSModuleInterop module = SetupModule();
            module.SetupVoid("detach", _ => true).SetException(new JSDisconnectedException("gone"));
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Placement, AppBarPlacement.Fixed)
                .Add(x => x.HideOnScroll, true));

            Exception? error = await Record.ExceptionAsync(async () => await cut.Instance.DisposeAsync());

            Assert.Null(error);
            Assert.Equal(1, Count(module, "detach"));
            Assert.Equal(1, Count(module, "detachOverflow"));
            Assert.Equal(1, Count(module, "detachInteractions"));
        }

        [Fact(DisplayName = "U-APPBAR-079 Parameter sets after dispose make no script call and do not render")]
        public async Task U_APPBAR_079_AfterDisposeNoScriptCallOrRender()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.Title, "Before"));
            await cut.Instance.DisposeAsync();
            int calls = module.Invocations.Count;
            int renders = cut.RenderCount;

            Exception? error = await Record.ExceptionAsync(() => cut.InvokeAsync(() => cut.Instance.SetParametersAsync(
                ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(SfAppBar.Title)] = "After" }))));

            Assert.Null(error);
            Assert.Equal(calls, module.Invocations.Count);
            Assert.Equal(renders, cut.RenderCount);
            Assert.Contains("Before", cut.Find("[data-testid='appbar-title']").TextContent);
        }

        [Fact(DisplayName = "U-APPBAR-116 A Position change releases the old host element and attaches the new one")]
        public void U_APPBAR_116_PositionChangeReattaches()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>();
            string firstHost = ((ElementReference)module.Invocations.Single(i => i.Identifier == "initializeOverflow").Arguments[0]!).Id;

            cut.SetParametersAndRender(p => p.Add(x => x.Position, AppBarPosition.Bottom));

            Assert.Equal("FOOTER", cut.Find(Root).TagName);
            Assert.Equal(firstHost, ((ElementReference)module.Invocations.Single(i => i.Identifier == "detachOverflow").Arguments[0]!).Id);
            Assert.Equal(firstHost, ((ElementReference)module.Invocations.Single(i => i.Identifier == "detachInteractions").Arguments[0]!).Id);
            Assert.Equal(2, Count(module, "initializeOverflow"));
            Assert.NotEqual(firstHost, ((ElementReference)module.Invocations.Last(i => i.Identifier == "initializeOverflow").Arguments[0]!).Id);
        }

        [Fact(DisplayName = "U-APPBAR-117 Overflow initialization sends a serializable fallback-label dictionary")]
        public void U_APPBAR_117_OverflowInitializationUsesSerializablePayload()
        {
            BunitJSModuleInterop module = SetupModule();

            RenderComponent<SfAppBar>();

            JSRuntimeInvocation invocation = Assert.Single(
                module.Invocations,
                i => i.Identifier == "initializeOverflow");
            Dictionary<string, string> payload =
                Assert.IsType<Dictionary<string, string>>(invocation.Arguments[1]);
            Assert.Equal("AppBar action", payload["fallbackLabel"]);
        }

        [Fact(DisplayName = "I-APPBAR-012 Two sticky bars attach their own listeners; disposing one detaches only its own")]
        public void I_APPBAR_012_TwoStickyBarsHaveIndependentListeners()
        {
            BunitJSModuleInterop module = SetupModule();
            IRenderedFragment cut = Render(builder =>
            {
                builder.OpenComponent<HostToggle>(0);
                builder.AddAttribute(1, nameof(HostToggle.ShowFirst), true);
                builder.AddAttribute(2, nameof(HostToggle.Contextual), false);
                builder.AddAttribute(3, nameof(HostToggle.ScrollEffects), true);
                builder.CloseComponent();
            });
            List<string> attached = module.Invocations.Where(i => i.Identifier == "attach")
                .Select(i => ((ElementReference)i.Arguments[0]!).Id).ToList();
            Assert.Equal(2, attached.Distinct().Count());

            cut.FindComponent<HostToggle>().SetParametersAndRender(p => p.Add(x => x.ShowFirst, false));

            JSRuntimeInvocation detach = Assert.Single(module.Invocations, i => i.Identifier == "detach");
            Assert.Equal(attached[0], ((ElementReference)detach.Arguments[0]!).Id);
        }

        // ---------- Contextual stack ----------

        [Fact(DisplayName = "U-APPBAR-053 A companion in a sibling subtree renders no markup at its own position")]
        public void U_APPBAR_053_CompanionRendersNothingAtItsPosition()
        {
            IRenderedFragment cut = Render(builder =>
            {
                builder.OpenComponent<SfAppBar>(0);
                builder.AddAttribute(1, nameof(SfAppBar.Contextual), true);
                builder.CloseComponent();
                builder.OpenElement(2, "div");
                builder.AddAttribute(3, "id", "sibling");
                builder.OpenComponent<SfAppBarContextual>(4);
                builder.AddAttribute(5, nameof(SfAppBarContextual.Visible), true);
                builder.AddAttribute(6, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(b => b.AddContent(0, "Delete")));
                builder.CloseComponent();
                builder.CloseElement();
            });

            cut.WaitForAssertion(() => Assert.Contains("Delete", cut.Find(ContextualContent).TextContent));
            Assert.Empty(cut.Find("#sibling").ChildNodes);
        }

        [Fact(DisplayName = "U-APPBAR-055 With A then B shown, hiding A keeps B; hiding B restores own content")]
        public void U_APPBAR_055_HidingInStackOrder()
        {
            IRenderedComponent<SfAppBar> cut = RenderHostWithCompanions(2);
            IReadOnlyList<IRenderedComponent<SfAppBarContextual>> companions = cut.FindComponents<SfAppBarContextual>();
            Show(companions[0], true);
            Show(companions[1], true);
            cut.WaitForAssertion(() => Assert.Equal("C1", cut.Find(ContextualContent).TextContent));

            Show(companions[0], false);
            cut.WaitForAssertion(() => Assert.Equal("C1", cut.Find(ContextualContent).TextContent));

            Show(companions[1], false);
            cut.WaitForAssertion(() =>
            {
                Assert.Empty(cut.FindAll(ContextualContent));
                Assert.False(cut.Find(Own).HasAttribute("hidden"));
                Assert.DoesNotContain("e-appbar-contextual", cut.Find(Root).ClassList);
            });
        }

        [Fact(DisplayName = "U-APPBAR-056 The companion that most recently became visible wins")]
        public void U_APPBAR_056_MostRecentlyShownWins()
        {
            IRenderedComponent<SfAppBar> cut = RenderHostWithCompanions(2);
            IReadOnlyList<IRenderedComponent<SfAppBarContextual>> companions = cut.FindComponents<SfAppBarContextual>();
            Show(companions[0], true);
            Show(companions[1], true);
            Show(companions[0], false);
            Show(companions[0], true);

            cut.WaitForAssertion(() => Assert.Equal("C0", cut.Find(ContextualContent).TextContent));
        }

        [Fact(DisplayName = "U-APPBAR-057 Own content child components keep their instance and state across a swap")]
        public void U_APPBAR_057_OwnContentStateSurvivesSwap()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Contextual, true)
                .AddChildContent<Counter>()
                .AddChildContent<SfAppBarContextual>(c => c.Add(x => x.ChildContent, b => b.AddContent(0, "Delete"))));
            IRenderedComponent<Counter> counter = cut.FindComponent<Counter>();
            counter.InvokeAsync(() => counter.Instance.Increment(3));
            Counter before = counter.Instance;

            Show(cut.FindComponent<SfAppBarContextual>(), true);
            cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(ContextualContent)));
            Show(cut.FindComponent<SfAppBarContextual>(), false);
            cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(ContextualContent)));

            Assert.Same(before, cut.FindComponent<Counter>().Instance);
            Assert.Equal(3, cut.FindComponent<Counter>().Instance.Value);
            Assert.Equal(1, cut.FindComponent<Counter>().Instance.Initializations);
        }

        [Fact(DisplayName = "U-APPBAR-058 Only the first registered host shows contextual content; the second warns once")]
        public void U_APPBAR_058_OnlyFirstHostShowsContent()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.Contextual, true)
                .Add(x => x.CompanionVisible, true));

            cut.WaitForAssertion(() =>
            {
                Assert.Single(cut.FindAll(ContextualContent));
                Assert.NotNull(cut.Find("#first [data-testid='appbar-contextual-content']"));
                Assert.Empty(cut.FindAll("#second [data-testid='appbar-contextual-content']"));
            });
            cut.Render();
            cut.Render();

            Assert.Single(logger.Messages, m => m == "SfAppBar: Another app bar already hosts contextual content; app bar 'second' does not show it.");
        }

        [Fact(DisplayName = "U-APPBAR-059 When the showing host is disposed the next registered host takes over")]
        public void U_APPBAR_059_NextHostTakesOver()
        {
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.Contextual, true)
                .Add(x => x.CompanionVisible, true));
            cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#first [data-testid='appbar-contextual-content']")));

            cut.SetParametersAndRender(p => p.Add(x => x.ShowFirst, false));

            cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#second [data-testid='appbar-contextual-content']")));
        }

        [Fact(DisplayName = "I-APPBAR-007 Removing the first host moves the contextual content to the second host")]
        public void I_APPBAR_007_RemovingFirstHostMovesContent()
        {
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.Contextual, true)
                .Add(x => x.CompanionVisible, true));
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll(ContextualContent)));

            cut.SetParametersAndRender(p => p.Add(x => x.ShowFirst, false));

            cut.WaitForAssertion(() =>
            {
                Assert.Empty(cut.FindAll("#first"));
                Assert.Single(cut.FindAll(ContextualContent));
                Assert.True(cut.Find("#second [data-testid='appbar-content']").HasAttribute("hidden"));
            });
        }

        [Fact(DisplayName = "U-APPBAR-062 Disposing a visible companion restores the host's own content")]
        public void U_APPBAR_062_DisposedCompanionRestoresOwnContent()
        {
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.Contextual, true)
                .Add(x => x.CompanionVisible, true));
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll(ContextualContent)));

            cut.SetParametersAndRender(p => p.Add(x => x.ShowCompanion, false));

            cut.WaitForAssertion(() =>
            {
                Assert.Empty(cut.FindAll(ContextualContent));
                Assert.False(cut.Find("#first [data-testid='appbar-content']").HasAttribute("hidden"));
            });
        }

        [Fact(DisplayName = "U-APPBAR-063 A swap renders exactly one visible content region")]
        public void U_APPBAR_063_OneVisibleRegion()
        {
            IRenderedComponent<SfAppBar> cut = RenderHostWithCompanions(1);
            Show(cut.FindComponent<SfAppBarContextual>(), true);

            cut.WaitForAssertion(() =>
            {
                Assert.True(cut.Find(Own).HasAttribute("hidden"));
                Assert.True(cut.Find(Own).HasAttribute("inert"));
                Assert.Single(cut.FindAll(ContextualContent));
                Assert.Contains("e-appbar-contextual", cut.Find(Root).ClassList);
            });
        }

        [Fact(DisplayName = "U-APPBAR-064 A swap hands focus off once and the return swap restores focus once")]
        public void U_APPBAR_064_FocusHandOffAndRestore()
        {
            BunitJSModuleInterop module = SetupModule();
            module.Setup<string>("handOff", _ => true).SetResult("moved");
            IRenderedComponent<SfAppBar> cut = RenderHostWithCompanions(1);

            Show(cut.FindComponent<SfAppBarContextual>(), true);
            cut.WaitForAssertion(() => Assert.Equal(1, Count(module, "handOff")));
            JSRuntimeInvocation handOff = module.Invocations.Single(i => i.Identifier == "handOff");
            Assert.Equal(2, handOff.Arguments.Count);

            Show(cut.FindComponent<SfAppBarContextual>(), false);
            cut.WaitForAssertion(() => Assert.Equal(1, Count(module, "restoreFocus")));
            Assert.Equal(((ElementReference)handOff.Arguments[0]!).Id,
                ((ElementReference)module.Invocations.Single(i => i.Identifier == "restoreFocus").Arguments[0]!).Id);
            Assert.Equal(1, Count(module, "handOff"));
        }

        [Fact(DisplayName = "U-APPBAR-093 Spacer and separator render inside contextual content as in own content")]
        public void U_APPBAR_093_HelpersInsideContextualContent()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Contextual, true)
                .AddChildContent<SfAppBarContextual>(c => c
                    .Add(x => x.ChildContent, b =>
                    {
                        b.OpenComponent<AppBarSpacer>(0);
                        b.CloseComponent();
                        b.OpenComponent<AppBarSeparator>(1);
                        b.CloseComponent();
                    })));
            Show(cut.FindComponent<SfAppBarContextual>(), true);

            cut.WaitForAssertion(() =>
            {
                AngleSharp.Dom.IElement content = cut.Find(ContextualContent);
                Assert.Equal("true", content.QuerySelector("[data-testid='appbar-spacer']")?.GetAttribute("aria-hidden"));
                Assert.Equal("true", content.QuerySelector("[data-testid='appbar-separator']")?.GetAttribute("aria-hidden"));
            });
        }

        [Fact(DisplayName = "U-APPBAR-094 A companion rendered before its host is shown once the host renders")]
        public void U_APPBAR_094_CompanionBeforeHost()
        {
            IRenderedFragment cut = Render(builder =>
            {
                builder.OpenComponent<SfAppBarContextual>(0);
                builder.AddAttribute(1, nameof(SfAppBarContextual.Visible), true);
                builder.AddAttribute(2, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(b => b.AddContent(0, "Early")));
                builder.CloseComponent();
                builder.OpenComponent<SfAppBar>(3);
                builder.AddAttribute(4, nameof(SfAppBar.Contextual), true);
                builder.CloseComponent();
            });

            cut.WaitForAssertion(() => Assert.Equal("Early", cut.Find(ContextualContent).TextContent));
        }

        [Fact(DisplayName = "U-APPBAR-101 Companion content inherits the host's cascade")]
        public void U_APPBAR_101_CompanionContentUsesHostCascade()
        {
            IRenderedFragment cut = Render(builder =>
            {
                builder.OpenComponent<CascadingValue<string>>(0);
                builder.AddAttribute(1, "Value", "host-scope");
                builder.AddAttribute(2, "ChildContent", (RenderFragment)(b =>
                {
                    b.OpenComponent<SfAppBar>(0);
                    b.AddAttribute(1, nameof(SfAppBar.Contextual), true);
                    b.CloseComponent();
                }));
                builder.CloseComponent();
                builder.OpenComponent<CascadingValue<string>>(3);
                builder.AddAttribute(4, "Value", "companion-scope");
                builder.AddAttribute(5, "ChildContent", (RenderFragment)(b =>
                {
                    b.OpenComponent<SfAppBarContextual>(0);
                    b.AddAttribute(1, nameof(SfAppBarContextual.Visible), true);
                    b.AddAttribute(2, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(c =>
                    {
                        c.OpenComponent<CascadeReader>(0);
                        c.CloseComponent();
                    }));
                    b.CloseComponent();
                }));
                builder.CloseComponent();
            });

            cut.WaitForAssertion(() => Assert.Equal("host-scope", cut.Find(ContextualContent).TextContent));
        }

        [Fact(DisplayName = "U-APPBAR-118 Companion unmatched attributes go to the contextual wrapper; id and data-testid stay reserved")]
        public void U_APPBAR_118_CompanionUnmatchedAttributes()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Contextual, true)
                .AddChildContent<SfAppBarContextual>(c => c
                    .Add(x => x.CssClass, "selection")
                    .AddUnmatched("aria-describedby", "count")
                    .AddUnmatched("class", "extra")
                    .AddUnmatched("id", "custom")
                    .AddUnmatched("data-testid", "custom")));
            Show(cut.FindComponent<SfAppBarContextual>(), true);

            cut.WaitForAssertion(() =>
            {
                AngleSharp.Dom.IElement wrapper = cut.Find(ContextualContent);
                Assert.Equal("count", wrapper.GetAttribute("aria-describedby"));
                Assert.Contains("e-appbar-contextual-content", wrapper.ClassList);
                Assert.Contains("selection", wrapper.ClassList);
                Assert.Contains("extra", wrapper.ClassList);
                Assert.False(wrapper.HasAttribute("id"));
            });
        }

        [Fact(DisplayName = "I-APPBAR-008 A companion shown from another component shows a hidden bar in the same render")]
        public void I_APPBAR_008_CompanionFromAnotherComponentShowsHiddenBar()
        {
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.Contextual, true)
                .Add(x => x.ScrollEffects, true)
                .Add(x => x.CompanionVisible, false));
            IRenderedComponent<SfAppBar> first = cut.FindComponents<SfAppBar>()[0];
            first.Instance.OnScrollStateChanged(false, true);
            cut.WaitForAssertion(() => Assert.Contains("e-appbar-hidden", cut.Find("#first").ClassList));

            cut.SetParametersAndRender(p => p.Add(x => x.CompanionVisible, true));

            cut.WaitForAssertion(() =>
            {
                AngleSharp.Dom.IElement host = cut.Find("#first");
                Assert.DoesNotContain("e-appbar-hidden", host.ClassList);
                Assert.NotNull(host.QuerySelector("[data-testid='appbar-contextual-content']"));
            });
        }

        [Fact(DisplayName = "I-APPBAR-011 Three companions toggled in 200 seeded steps always show the most recent visible one")]
        public void I_APPBAR_011_RandomToggleSequence()
        {
            IRenderedComponent<SfAppBar> cut = RenderHostWithCompanions(3);
            IReadOnlyList<IRenderedComponent<SfAppBarContextual>> companions = cut.FindComponents<SfAppBarContextual>();
            Random random = new(1070159);
            bool[] visible = new bool[3];
            List<int> stack = [];

            for (int step = 0; step < 200; step++)
            {
                int index = random.Next(3);
                visible[index] = !visible[index];
                _ = stack.Remove(index);
                if (visible[index])
                {
                    stack.Add(index);
                }

                Show(companions[index], visible[index]);
                int? expected = stack.Count == 0 ? null : stack[^1];
                cut.WaitForAssertion(() =>
                {
                    if (expected is int top)
                    {
                        Assert.Equal("C" + top.ToString(CultureInfo.InvariantCulture), cut.Find(ContextualContent).TextContent);
                    }
                    else
                    {
                        Assert.Empty(cut.FindAll(ContextualContent));
                    }
                });
            }
        }

        // ---------- Warnings and lifecycle ----------

        [Fact(DisplayName = "U-APPBAR-081 A warning is logged once per instance across renders")]
        public void U_APPBAR_081_WarningOncePerInstance()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);

            for (int instance = 0; instance < 2; instance++)
            {
                IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.ShowBack, true));
                for (int render = 0; render < 4; render++)
                {
                    cut.SetParametersAndRender(p => p.Add(x => x.ShowBack, true));
                }
            }

            Assert.Equal(2, logger.Messages.Count(m => m.Contains("OnBack has no handler", StringComparison.Ordinal)));
            Assert.All(logger.Levels, level => Assert.Equal(LogLevel.Warning, level));
        }

        [Fact(DisplayName = "I-APPBAR-006 Parent re-renders keep the bar instance and log each warning once")]
        public void I_APPBAR_006_ParentRerendersKeepStateAndWarnOnce()
        {
            Services.AddSingleton(new DevelopmentFlag());
            ListLogger<SfAppBar> logger = new();
            Services.AddSingleton<ILogger<SfAppBar>>(logger);
            IRenderedComponent<HostToggle> cut = RenderComponent<HostToggle>(p => p
                .Add(x => x.ShowFirst, true)
                .Add(x => x.ShowBackWithoutHandler, true));
            SfAppBar first = cut.FindComponents<SfAppBar>()[0].Instance;

            for (int i = 0; i < 10; i++)
            {
                cut.Render();
            }

            Assert.Same(first, cut.FindComponents<SfAppBar>()[0].Instance);
            Assert.Equal(2, logger.Messages.Count(m => m.Contains("OnBack has no handler", StringComparison.Ordinal)));
        }

        [Fact(DisplayName = "U-APPBAR-100 Created and Destroyed receive null, not a payload object")]
        public async Task U_APPBAR_100_LifecyclePayloadsAreNull()
        {
            List<object?> payloads = [];
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Created, EventCallback.Factory.Create<object>(this, value => payloads.Add(value)))
                .Add(x => x.Destroyed, EventCallback.Factory.Create<object>(this, value => payloads.Add(value))));

            await cut.Instance.DisposeAsync();

            Assert.Equal(2, payloads.Count);
            Assert.All(payloads, Assert.Null);
        }

        [Fact(DisplayName = "U-APPBAR-117 BorderRadius values that could close the declaration are not written")]
        public void U_APPBAR_117_BorderRadiusRejectsUnsafeValues()
        {
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p.Add(x => x.BorderRadius, "8px; color:red"));
            Assert.DoesNotContain("border-radius", cut.Find(Root).GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);

            cut.SetParametersAndRender(p => p.Add(x => x.BorderRadius, "4px"));
            Assert.Null(cut.Find(Root).GetAttribute("style"));

            cut.SetParametersAndRender(p => p.Add(x => x.BorderRadius, "12px"));
            Assert.Equal("border-radius: 12px", cut.Find(Root).GetAttribute("style"));

            Dictionary<string, object> htmlAttributes = new()
            {
                ["style"] = "border-radius: 99px; color:red"
            };
            cut.SetParametersAndRender(p => p
                .Add(x => x.BorderRadius, "12px")
                .Add(x => x.HtmlAttributes, htmlAttributes));

            string style = cut.Find(Root).GetAttribute("style") ?? string.Empty;
            Assert.Contains("border-radius: 12px", style, StringComparison.Ordinal);
            Assert.DoesNotContain("99px", style, StringComparison.Ordinal);
            Assert.Contains("color: red", style, StringComparison.Ordinal);
        }

        // ---------- Cross-cutting accessibility and security invariants ----------

        public static TheoryData<int> Combinations()
        {
            TheoryData<int> data = [];
            for (int i = 0; i < 30; i++)
            {
                data.Add(i);
            }

            return data;
        }

        [Theory(DisplayName = "U-APPBAR-086 U-APPBAR-087 U-APPBAR-088 U-APPBAR-091 Markup invariants hold across 30 parameter combinations")]
        [MemberData(nameof(Combinations))]
        public void U_APPBAR_086_087_088_091_MarkupInvariants(int combination)
        {
            AppBarMode mode = (AppBarMode)(combination % 3);
            AppBarPosition position = (AppBarPosition)(combination / 3 % 2);
            AppBarPlacement placement = (AppBarPlacement)(combination / 6 % 3);
            bool contextual = combination >= 18 && combination % 2 == 0;
            bool showBack = combination % 4 != 0;
            IRenderedComponent<SfAppBar> cut = RenderComponent<SfAppBar>(p => p
                .Add(x => x.Mode, mode)
                .Add(x => x.Position, position)
                .Add(x => x.Placement, placement)
                .Add(x => x.Title, "Inbox")
                .Add(x => x.Subtitle, combination % 5 == 0 ? "Sub" : null)
                .Add(x => x.ShowBack, showBack)
                .Add(x => x.OnBack, EventCallback.Factory.Create<MouseEventArgs>(this, () => { }))
                .Add(x => x.HideOnScroll, combination % 3 == 1)
                .Add(x => x.LiftOnScroll, combination % 3 == 2)
                .Add(x => x.WrapContent, combination % 2 == 1)
                .Add(x => x.Contextual, contextual)
                .AddChildContent<AppBarSpacer>()
                .AddChildContent<SfAppBarContextual>(c => c.Add(x => x.ChildContent, b => b.AddContent(0, "Selected"))));
            if (contextual)
            {
                Show(cut.FindComponent<SfAppBarContextual>(), true);
                cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(ContextualContent)));
            }

            if (combination % 7 == 3)
            {
                cut.Instance.OnScrollStateChanged(true, true);
            }

            AngleSharp.Dom.IElement root = cut.Find(Root);

            // U-APPBAR-086: no tabindex from the component.
            Assert.False(root.HasAttribute("tabindex"));
            Assert.Empty(root.QuerySelectorAll("[tabindex]"));

            // U-APPBAR-087: no live region.
            Assert.Empty(cut.FindAll("[aria-live], [role='status'], [role='alert']"));
            Assert.False(root.HasAttribute("aria-live"));

            // U-APPBAR-088: only the back button has a Blazor event handler; the host has none.
            Assert.DoesNotContain(root.Attributes, attribute => attribute.Name.StartsWith("blazor:on", StringComparison.Ordinal)
                || attribute.Name.StartsWith("on", StringComparison.Ordinal));
            List<AngleSharp.Dom.IElement> handlers = [.. root.QuerySelectorAll("*")
                .Where(element => element.Attributes.Any(attribute => attribute.Name.StartsWith("blazor:on", StringComparison.Ordinal)))];
            Assert.Equal(showBack ? 1 : 0, handlers.Count);
            if (showBack)
            {
                Assert.Equal("appbar-back", handlers[0].GetAttribute("data-testid"));
            }

            // U-APPBAR-091: no style element; exactly one external module script with no inline code.
            Assert.Empty(cut.FindAll("style"));
            AngleSharp.Dom.IElement script = Assert.Single(cut.FindAll("script"));
            Assert.Equal("module", script.GetAttribute("type"));
            Assert.EndsWith("scripts/appbar.js", script.GetAttribute("src"), StringComparison.Ordinal);
            Assert.Equal(string.Empty, script.TextContent);
        }

        // ---------- Static rendering ----------

        [Fact(DisplayName = "U-APPBAR-085 U-APPBAR-097 Static rendering shows own content, no contextual content, no script call and no lifecycle event")]
        public async Task U_APPBAR_085_097_StaticRendering()
        {
            int lifecycleEvents = 0;
            ServiceCollection services = new();
            _ = services.AddLogging();
            _ = services.AddSingleton<IJSRuntime>(new NoJsRuntime());
            _ = services.AddSyncfusionBlazorToolkit();
            await using ServiceProvider provider = services.BuildServiceProvider();
            await using HtmlRenderer renderer = new(provider, NullLoggerFactory.Instance);

            string html = await renderer.Dispatcher.InvokeAsync(async () =>
            {
                HtmlRootComponent root = await renderer.RenderComponentAsync<SfAppBar>(ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(SfAppBar.Id)] = "ssr",
                    [nameof(SfAppBar.Title)] = "Inbox",
                    [nameof(SfAppBar.ShowBack)] = true,
                    [nameof(SfAppBar.Contextual)] = true,
                    [nameof(SfAppBar.HideOnScroll)] = true,
                    [nameof(SfAppBar.Placement)] = AppBarPlacement.Fixed,
                    [nameof(SfAppBar.Created)] = EventCallback.Factory.Create<object>(this, _ => lifecycleEvents++),
                    [nameof(SfAppBar.Destroyed)] = EventCallback.Factory.Create<object>(this, _ => lifecycleEvents++),
                    [nameof(SfAppBar.ChildContent)] = (RenderFragment)(builder =>
                    {
                        builder.AddContent(0, "Own");
                        builder.OpenComponent<SfAppBarContextual>(1);
                        builder.AddAttribute(2, nameof(SfAppBarContextual.Visible), true);
                        builder.AddAttribute(3, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(b => b.AddContent(0, "Selected")));
                        builder.CloseComponent();
                    }),
                }));
                return root.ToHtmlString();
            });

            Assert.Contains("<header class=\"e-appbar e-appbar-fixed", html, StringComparison.Ordinal);
            Assert.Contains("id=\"ssr-title\"", html, StringComparison.Ordinal);
            Assert.Contains("data-testid=\"appbar-back\"", html, StringComparison.Ordinal);
            Assert.Contains("Own", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Selected", html, StringComparison.Ordinal);
            Assert.DoesNotContain("appbar-contextual-content", html, StringComparison.Ordinal);
            Assert.DoesNotContain("e-appbar-contextual", html, StringComparison.Ordinal);
            Assert.DoesNotContain(" hidden", html.Split("data-testid=\"appbar-content\"")[1].Split('>')[0], StringComparison.Ordinal);
            Assert.Equal(0, lifecycleEvents);
        }

        // ---------- Helpers ----------

        private IRenderedComponent<SfAppBar> RenderHostWithCompanions(int count)
        {
            return RenderComponent<SfAppBar>(p =>
            {
                p.Add(x => x.Contextual, true).Add(x => x.ChildContent, b => b.AddContent(0, "Own"));
                for (int i = 0; i < count; i++)
                {
                    string text = "C" + i.ToString(CultureInfo.InvariantCulture);
                    p.AddChildContent<SfAppBarContextual>(c => c.Add(x => x.ChildContent, b => b.AddContent(0, text)));
                }
            });
        }

        private static void Show(IRenderedComponent<SfAppBarContextual> companion, bool visible)
        {
            companion.SetParametersAndRender(c => c.Add(x => x.Visible, visible));
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            for (int index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
            {
                count++;
            }

            return count;
        }

        private static string RepoFile(params string[] parts)
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return Path.Combine([directory!.FullName, .. parts]);
        }

        private sealed class DevelopmentFlag
        {
        }

        private sealed class CultureScope : IDisposable
        {
            private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
            private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;

            public CultureScope(string name)
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            }

            public void Dispose()
            {
                CultureInfo.CurrentCulture = _culture;
                CultureInfo.CurrentUICulture = _uiCulture;
            }
        }

        /// <summary>Stands in for a French satellite resource of <c>SfToolkitResources</c>.</summary>
        private sealed class CultureLocalizer : IStringLocalizer
        {
            private static readonly Dictionary<string, string> French = new()
            {
                ["AppBar_Back"] = "Retour",
                ["AppBar_More"] = "Plus d'actions",
                ["AppBar_Actions"] = "Actions de la barre",
                ["AppBar_Action"] = "Action de la barre",
            };

            public LocalizedString this[string name] =>
                CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" && French.TryGetValue(name, out string? value)
                    ? new LocalizedString(name, value)
                    : new LocalizedString(name, name, resourceNotFound: true);

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }

        private sealed class ListLogger<T> : ILogger<T>
        {
            public List<string> Messages { get; } = [];

            public List<LogLevel> Levels { get; } = [];

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                Levels.Add(logLevel);
                Messages.Add(formatter(state, exception));
            }
        }

        private sealed class NoJsRuntime : IJSRuntime
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                throw new InvalidOperationException("Static rendering has no JavaScript runtime: " + identifier);

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                throw new InvalidOperationException("Static rendering has no JavaScript runtime: " + identifier);
        }

        public sealed class Counter : ComponentBase
        {
            public int Value { get; private set; }

            public int Initializations { get; private set; }

            public void Increment(int by)
            {
                Value += by;
                StateHasChanged();
            }

            protected override void OnInitialized() => Initializations++;

            protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Value);
        }

        public sealed class CascadeReader : ComponentBase
        {
            [CascadingParameter]
            public string? Value { get; set; }

            protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Value);
        }

        /// <summary>Two hosts and one companion whose presence the test controls.</summary>
        public sealed class HostToggle : ComponentBase
        {
            [Parameter]
            public bool ShowFirst { get; set; } = true;

            [Parameter]
            public bool Contextual { get; set; }

            [Parameter]
            public bool ScrollEffects { get; set; }

            [Parameter]
            public bool ShowCompanion { get; set; } = true;

            [Parameter]
            public bool CompanionVisible { get; set; }

            [Parameter]
            public bool ShowBackWithoutHandler { get; set; }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                if (ShowFirst)
                {
                    AddHost(builder, 0, "first");
                }

                AddHost(builder, 20, "second");
                if (ShowCompanion)
                {
                    builder.OpenComponent<SfAppBarContextual>(40);
                    builder.AddAttribute(41, nameof(SfAppBarContextual.Visible), CompanionVisible);
                    builder.AddAttribute(42, nameof(SfAppBarContextual.ChildContent), (RenderFragment)(b => b.AddContent(0, "Selected")));
                    builder.CloseComponent();
                }
            }

            private void AddHost(RenderTreeBuilder builder, int sequence, string id)
            {
                builder.OpenComponent<SfAppBar>(sequence);
                builder.SetKey(id);
                builder.AddAttribute(sequence + 1, nameof(SfAppBar.Id), id);
                builder.AddAttribute(sequence + 2, nameof(SfAppBar.Contextual), Contextual);
                builder.AddAttribute(sequence + 3, nameof(SfAppBar.ShowBack), ShowBackWithoutHandler);
                if (ScrollEffects)
                {
                    builder.AddAttribute(sequence + 4, nameof(SfAppBar.Placement), AppBarPlacement.Sticky);
                    builder.AddAttribute(sequence + 5, nameof(SfAppBar.HideOnScroll), true);
                }

                builder.AddAttribute(sequence + 6, nameof(SfAppBar.ChildContent), (RenderFragment)(b => b.AddContent(0, "Own " + id)));
                builder.CloseComponent();
            }
        }
    }

    /// <summary>
    /// Serializes AppBar test classes that set the static <see cref="SfAppBar.DevelopmentEnvironmentOverride"/>.
    /// </summary>
    [CollectionDefinition(Name)]
    public sealed class AppBarEnvironmentCollection
    {
        public const string Name = "AppBar environment";
    }
}
