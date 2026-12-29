using System.ComponentModel.DataAnnotations;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Navigations.Tab
{
    public sealed class FormModel
    {
        [Required]
        public string? Name { get; set; }
    }

    /// <summary>Reports the cascading values it receives.</summary>
    public sealed class ContextProbe : ComponentBase
    {
        [CascadingParameter]
        public EditContext? Context { get; set; }

        [CascadingParameter(Name = "Theme")]
        public string? Theme { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "ctx");
            builder.AddAttribute(2, "data-edit-context", Context is not null ? "yes" : "no");
            builder.AddAttribute(3, "data-theme", Theme);
            builder.CloseElement();
        }
    }

    /// <summary>Counts its own disposals.</summary>
    public sealed class DisposeProbe : ComponentBase, IDisposable
    {
        [Parameter]
        public Action? OnMounted { get; set; }

        [Parameter]
        public Action? OnDisposed { get; set; }

        protected override void OnInitialized() => OnMounted?.Invoke();

        public void Dispose() => OnDisposed?.Invoke();
    }

    /// <summary>An IJSRuntime that records calls and fails them, as during static rendering.</summary>
    public sealed class RecordingJsRuntime : IJSRuntime
    {
        public List<string> Calls { get; } = [];

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier);
            throw new InvalidOperationException("JavaScript interop is unavailable during static rendering.");
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }

    /// <summary>Nested content, cascading values, disposal, Toolbar regression, caller reorder, navigation sync and static SSR.</summary>
    public class TabIntegrationTests : TabTestBase
    {
        private static RenderFragment Item(string id, string header, RenderFragment content) => builder =>
        {
            builder.OpenComponent<SfTabItem>(0);
            builder.SetKey(id);
            builder.AddAttribute(1, nameof(SfTabItem.Id), id);
            builder.AddAttribute(2, nameof(SfTabItem.Header), header);
            builder.AddAttribute(3, nameof(SfTabItem.ChildContent), content);
            builder.CloseComponent();
        };

        [Fact(DisplayName = "U-TBS-202 U-TBS-203 I-TBS-001 I-TBS-009 I-TBS-010 nested form, EditContext validation, SfButton, SfToolbar and cascading values work inside a panel")]
        public void NestedContent_Works()
        {
            FormModel model = new();
            int valid = 0, invalid = 0, clicks = 0;
            string? toolbarClick = null;
            RenderFragment panel = builder =>
            {
                builder.OpenComponent<EditForm>(0);
                builder.AddAttribute(1, nameof(EditForm.Model), model);
                builder.AddAttribute(2, nameof(EditForm.OnValidSubmit), EventCallback.Factory.Create<EditContext>(this, _ => valid++));
                builder.AddAttribute(3, nameof(EditForm.OnInvalidSubmit), EventCallback.Factory.Create<EditContext>(this, _ => invalid++));
                builder.AddAttribute(4, nameof(EditForm.ChildContent), (RenderFragment<EditContext>)(_ => form =>
                {
                    form.OpenComponent<DataAnnotationsValidator>(0);
                    form.CloseComponent();
                    form.OpenComponent<ContextProbe>(1);
                    form.CloseComponent();
                    form.OpenComponent<SfButton>(2);
                    form.AddAttribute(3, nameof(SfButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++));
                    form.AddAttribute(4, nameof(SfButton.ChildContent), (RenderFragment)(t => t.AddContent(0, "Inner")));
                    form.CloseComponent();
                    form.OpenComponent<SfToolbar>(5);
                    form.AddAttribute(6, nameof(SfToolbar.Items), new List<ToolbarItemModel> { new() { Id = "save", Text = "Save" } });
                    form.AddAttribute(7, nameof(SfToolbar.OnItemClick), EventCallback.Factory.Create<ToolbarItemClickEventArgs>(this, a => toolbarClick = a.ItemId));
                    form.CloseComponent();
                }));
                builder.CloseComponent();
            };
            IRenderedComponent<CascadingValue<string>> host = Render<CascadingValue<string>>(p => p
                .Add(x => x.Name, "Theme")
                .Add(x => x.Value, "ocean")
                .AddChildContent<SfTab<object>>(tab => tab
                    .Add(x => x.AriaLabel, "Forms")
                    .Add(x => x.ChildContent, Item("form", "Form", panel) + Item("other", "Other", b => b.AddContent(0, "x")))));

            var probe = host.Find("[role=tabpanel] .ctx");
            Assert.Equal("yes", probe.GetAttribute("data-edit-context"));
            Assert.Equal("ocean", probe.GetAttribute("data-theme"));
            host.Find("[role=tabpanel] form").Submit();
            Assert.Equal((0, 1), (valid, invalid));
            model.Name = "Ada";
            host.Find("[role=tabpanel] form").Submit();
            Assert.Equal((1, 1), (valid, invalid));
            host.Find("[role=tabpanel] button.e-btn").Click();
            Assert.Equal(1, clicks);
            host.Find("[role=tabpanel] [role=toolbar] [data-testid='toolbar-button']").Click();
            Assert.Equal("save", toolbarClick);
            Assert.Equal("Form", host.Find("[role=tab][aria-selected=true]").TextContent.Trim());
        }

        [Fact(DisplayName = "U-TBS-204 U-TBS-205 I-TBS-012 switching, closing or removing a panel disposes its nested components exactly once")]
        public void NestedDisposal()
        {
            Dictionary<string, int> mounted = [], disposed = [];
            RenderFragment Probe(string name) => b =>
            {
                b.OpenComponent<DisposeProbe>(0);
                b.AddAttribute(1, nameof(DisposeProbe.OnMounted), (Action)(() => mounted[name] = mounted.GetValueOrDefault(name) + 1));
                b.AddAttribute(2, nameof(DisposeProbe.OnDisposed), (Action)(() => disposed[name] = disposed.GetValueOrDefault(name) + 1));
                b.CloseComponent();
            };
            RenderFragment items = Item("a", "A", Probe("a")) + Item("b", "B", Probe("b")) + Item("c", "C", Probe("c"));
            IRenderedComponent<SfTab<object>> cut = Render<SfTab<object>>(p => p.Add(x => x.AriaLabel, "D").Add(x => x.AllowClose, true).Add(x => x.ChildContent, items));
            Assert.Equal(1, mounted["a"]);
            Assert.False(mounted.ContainsKey("b"));

            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(1, disposed["a"]);
            cut.Find(".e-tab-action-wrap[data-key=b] .e-tab-close").Click();
            Assert.Equal(1, disposed["b"]);
            Assert.Equal(1, mounted["c"]);

            cut.Render(p => p.Add(x => x.ChildContent, Item("a", "A", Probe("a"))));
            Assert.Equal(1, disposed["c"]);
            Assert.Equal(2, mounted["a"]);
            Assert.Equal(1, disposed["a"]);
            DisposeComponents();
            Assert.Equal(mounted, disposed);
        }

        [Fact(DisplayName = "I-TBS-008 disposing while a Selecting handler is pending completes without Selected, binding or errors")]
        public async Task Dispose_WhilePending()
        {
            TaskCompletionSource gate = new();
            int after = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Selecting, EventCallback.Factory.Create<TabSelectingEventArgs<object>>(this, (Func<TabSelectingEventArgs<object>, Task>)(_ => gate.Task)))
                .Add(x => x.Selected, _ => after++)
                .Add(x => x.SelectedIndexChanged, _ => after++));
            Task click = cut.FindAll("[role=tab]")[2].ClickAsync(new MouseEventArgs());
            await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
            gate.SetResult();
            await click;
            Assert.Equal(0, after);
        }

        [Fact(DisplayName = "I-TBS-013 SfToolbar keeps its public toolbar role while SfTab renders no toolbar or listbox role")]
        public void Toolbar_Unaffected()
        {
            IRenderedComponent<SfToolbar> toolbar = Render<SfToolbar>(p => p.Add(t => t.Items, new List<ToolbarItemModel> { new() { Id = "x", Text = "X" } }));
            Assert.Equal("toolbar", toolbar.Find("[data-testid='toolbar-button']").Closest("[role]")!.Closest("[role=toolbar]")!.GetAttribute("role"));
            IRenderedComponent<SfTab<object>> tab = RenderDeclared(p => p.Add(x => x.OverflowMode, TabOverflowMode.Popup).Add(x => x.AllowClose, true));
            tab.InvokeAsync(() => tab.Instance.ApplyMeasurement(260, 48, [100, 100, 100, 100], false));
            Assert.Empty(tab.FindAll("[role=toolbar], [role=listbox]"));
            Assert.Single(tab.FindAll("[role=tablist]"));
        }

        [Fact(DisplayName = "I-TBS-014 reordered stable IDs can be applied to caller-owned data and re-rendered without duplicates or selection loss")]
        public void CallerAppliesReorder()
        {
            List<TabRecord> items = Records(4);
            IRenderedComponent<SfTab<TabRecord>> cut = null!;
            cut = RenderBound(items, p => p
                .Add(x => x.AllowReorder, true)
                .Add(x => x.SelectedIndex, 1)
                .Add(x => x.Reordered, a => items = [.. a.OrderedItemIds.Select(id => items.Single(i => i.Key == id))]));
            cut.FindAll("[role=tab]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true, ShiftKey = true });
            Assert.Equal(["k0", "k2", "k1", "k3"], items.Select(i => i.Key));
            cut.Render(p => p.Add(x => x.Items, items));
            Assert.Equal(["Tab 0", "Tab 2", "Tab 1", "Tab 3"], cut.FindAll("[role=tab]").Select(t => t.TextContent.Trim()));
            Assert.Equal("Tab 1 body", VisiblePanelText(cut));
            Assert.Equal(4, cut.FindAll("[role=tabpanel]").Select(p => p.Id).Distinct().Count());
        }

        [Fact(DisplayName = "I-TBS-015 NavigationManager hash changes and back/forward synchronize selection exactly once")]
        public void Navigation_SyncOnce()
        {
            RecordingNavigationManager navigation = new();
            Services.AddSingleton<NavigationManager>(navigation);
            int selected = 0;
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.UrlBinding, TabUrlBindingMode.Hash).Add(x => x.Selected, _ => selected++));
            navigation.NavigateTo("http://localhost/page#gamma");
            cut.WaitForAssertion(() => Assert.Equal("Gamma", VisiblePanelText(cut)));
            Assert.Equal(1, selected);
            navigation.NavigateTo("http://localhost/page#gamma");
            Assert.Equal(1, selected);
            cut.FindAll("[role=tab]")[1].Click();
            Assert.Equal(2, selected);
            Assert.Equal("http://localhost/page#beta", navigation.Uri);
            navigation.NavigateTo("http://localhost/page#gamma");
            cut.WaitForAssertion(() => Assert.Equal("Gamma", VisiblePanelText(cut)));
            Assert.Equal(3, selected);
        }

        private static async Task<(IDocument Document, RecordingJsRuntime Js)> RenderStaticAsync(Dictionary<string, object?> parameters, string uri = "http://localhost/page")
        {
            ServiceCollection services = new();
            services.AddLogging();
            services.AddSyncfusionBlazorToolkit();
            RecordingJsRuntime js = new();
            services.AddSingleton<IJSRuntime>(js);
            services.AddSingleton<NavigationManager>(new RecordingNavigationManager(uri));
            await using ServiceProvider provider = services.BuildServiceProvider();
            await using HtmlRenderer renderer = new(provider, provider.GetRequiredService<ILoggerFactory>());
            string html = await renderer.Dispatcher.InvokeAsync(async () =>
                (await renderer.RenderComponentAsync<SfTab<object>>(ParameterView.FromDictionary(parameters))).ToHtmlString());
            return (new HtmlParser().ParseDocument(html), js);
        }

        [Fact(DisplayName = "U-TBS-150 U-TBS-300 U-TBS-304 static SSR renders roles, readable headers, the selected panel and resolving ID links without JS, storage or measurement")]
        public async Task StaticSsr_Markup()
        {
            (IDocument doc, RecordingJsRuntime js) = await RenderStaticAsync(new()
            {
                [nameof(SfTab<object>.AriaLabel)] = "Static",
                [nameof(SfTab<object>.Id)] = "ssr",
                [nameof(SfTab<object>.SelectedIndex)] = 1,
                [nameof(SfTab<object>.StatePersistence)] = TabStatePersistence.Local,
                [nameof(SfTab<object>.PersistenceKey)] = "ssr",
                [nameof(SfTab<object>.ChildContent)] = Declare(Four()),
            });
            IElement list = doc.QuerySelector("[role=tablist]")!;
            Assert.Equal("Static", list.GetAttribute("aria-label"));
            IHtmlCollection<IElement> tabs = doc.QuerySelectorAll("[role=tab]");
            Assert.Equal(Headers, tabs.Select(t => t.TextContent.Trim()));
            Assert.Equal(["false", "true", "false", "false"], tabs.Select(t => t.GetAttribute("aria-selected")));
            Assert.All(tabs, tab =>
            {
                IElement panel = doc.GetElementById(tab.GetAttribute("aria-controls")!)!;
                Assert.Equal("tabpanel", panel.GetAttribute("role"));
                Assert.Equal(tab.Id, panel.GetAttribute("aria-labelledby"));
                Assert.StartsWith("ssr-tab-", tab.Id, StringComparison.Ordinal);
            });
            IElement[] visible = [.. doc.QuerySelectorAll("[role=tabpanel]").Where(p => !p.HasAttribute("hidden"))];
            Assert.Single(visible);
            Assert.Equal("Beta", visible[0].TextContent.Trim());
            Assert.Equal("None", doc.QuerySelector("[data-testid=tab-root]")!.GetAttribute("data-overflow-mode"));
            Assert.Empty(js.Calls);
        }

        [Fact(DisplayName = "U-TBS-283 static SSR IDs equal the interactive IDs, so persisted state applied after hydration never replaces DOM IDs")]
        public async Task StaticSsr_IdsMatchInteractive()
        {
            (IDocument doc, _) = await RenderStaticAsync(new()
            {
                [nameof(SfTab<object>.AriaLabel)] = "Ids",
                [nameof(SfTab<object>.Id)] = "same",
                [nameof(SfTab<object>.ChildContent)] = Declare(Four()),
            });
            string[] staticIds = [.. doc.QuerySelectorAll("[role=tab], [role=tabpanel]").Select(e => e.Id!)];
            BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
            module.Mode = JSRuntimeMode.Loose;
            module.Setup<string?>("storageGet", _ => true).SetResult("delta");
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p
                .Add(x => x.Id, "same")
                .Add(x => x.StatePersistence, TabStatePersistence.Session)
                .Add(x => x.PersistenceKey, "same"));
            cut.WaitForAssertion(() => Assert.Equal("Delta", VisiblePanelText(cut)));
            Assert.Equal(staticIds, cut.FindAll("[role=tab], [role=tabpanel]").Select(e => e.Id!));
        }

        [Fact(DisplayName = "FEAT-0003 R6.1 R6.2 Orientation defaults to Top and renders today's horizontal tablist")]
        public void Orientation_DefaultIsTop()
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared();

            Assert.Equal(TabOrientation.Top, cut.Instance.Orientation);
            Assert.Equal("horizontal", cut.Find("[role=tablist]").GetAttribute("aria-orientation"));
            Assert.Contains("e-tab-top", cut.Find("[data-testid=tab-root]").ClassList);
            Assert.DoesNotContain("e-tab-vertical", cut.Find("[data-testid=tab-root]").ClassList);
        }

        [Theory(DisplayName = "FEAT-0003 R6.1 R8.1 Each orientation sets its root class and aria-orientation")]
        [InlineData(TabOrientation.Top, "e-tab-top", "horizontal")]
        [InlineData(TabOrientation.Bottom, "e-tab-bottom", "horizontal")]
        [InlineData(TabOrientation.Left, "e-tab-left", "vertical")]
        [InlineData(TabOrientation.Right, "e-tab-right", "vertical")]
        [InlineData((TabOrientation)42, "e-tab-top", "horizontal")]
        public void Orientation_ClassAndAria(TabOrientation orientation, string expectedClass, string ariaOrientation)
        {
            IRenderedComponent<SfTab<object>> cut = RenderDeclared(p => p.Add(x => x.Orientation, orientation));

            IElement root = cut.Find("[data-testid=tab-root]");
            Assert.Contains(expectedClass, root.ClassList);
            Assert.Equal(ariaOrientation == "vertical", root.ClassList.Contains("e-tab-vertical"));
            Assert.Equal(ariaOrientation, cut.Find("[role=tablist]").GetAttribute("aria-orientation"));
        }

        [Theory(DisplayName = "FEAT-0003 R5.3 Static SSR renders the orientation class and aria-orientation without JS")]
        [InlineData(TabOrientation.Top, "e-tab-top", "horizontal")]
        [InlineData(TabOrientation.Bottom, "e-tab-bottom", "horizontal")]
        [InlineData(TabOrientation.Left, "e-tab-left", "vertical")]
        [InlineData(TabOrientation.Right, "e-tab-right", "vertical")]
        public async Task StaticSsr_Orientation(TabOrientation orientation, string expectedClass, string ariaOrientation)
        {
            (IDocument doc, RecordingJsRuntime js) = await RenderStaticAsync(new()
            {
                [nameof(SfTab<object>.AriaLabel)] = "Static",
                [nameof(SfTab<object>.Orientation)] = orientation,
                [nameof(SfTab<object>.ChildContent)] = Declare(Four()),
            });

            Assert.Contains(expectedClass, doc.QuerySelector("[data-testid=tab-root]")!.ClassList);
            Assert.Equal(ariaOrientation, doc.QuerySelector("[role=tablist]")!.GetAttribute("aria-orientation"));
            Assert.Empty(js.Calls);
        }
    }
}
