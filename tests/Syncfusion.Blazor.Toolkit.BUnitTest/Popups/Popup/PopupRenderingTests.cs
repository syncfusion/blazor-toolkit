using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    public class PopupRenderingTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private static readonly RenderFragment Empty = _ => { };

        private readonly PopupTestLogger _logger = new();

        public PopupRenderingTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private IRenderedComponent<SfPopup> Open(Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, true);
                configure?.Invoke(p);
            });
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        private static RenderFragment Text(string text)
        {
            return builder => builder.AddContent(0, text);
        }

        // B-POPUP-095..100: header and footer null, empty and present.

        [Fact(DisplayName = "B-POPUP-095 Null HeaderTemplate renders no header wrapper")]
        public void Header_Null()
        {
            Assert.Empty(Open().FindAll(".e-popup-header"));
        }

        [Fact(DisplayName = "B-POPUP-096 Empty HeaderTemplate still renders one header wrapper")]
        public void Header_Empty()
        {
            IReadOnlyList<IElement> headers = Open(p => p.Add(x => x.HeaderTemplate, Empty)).FindAll(".e-popup-header");
            IElement header = Assert.Single(headers);
            Assert.Equal(string.Empty, header.TextContent);
        }

        [Fact(DisplayName = "B-POPUP-097 Present HeaderTemplate renders its content once")]
        public void Header_Present()
        {
            IElement header = Assert.Single(Open(p => p.Add(x => x.HeaderTemplate, Text("Title"))).FindAll(".e-popup-header"));
            Assert.Equal("Title", header.TextContent);
        }

        [Fact(DisplayName = "B-POPUP-098 Null FooterTemplate renders no footer wrapper")]
        public void Footer_Null()
        {
            Assert.Empty(Open().FindAll(".e-popup-footer"));
        }

        [Fact(DisplayName = "B-POPUP-099 Empty FooterTemplate still renders one footer wrapper")]
        public void Footer_Empty()
        {
            IElement footer = Assert.Single(Open(p => p.Add(x => x.FooterTemplate, Empty)).FindAll(".e-popup-footer"));
            Assert.Equal(string.Empty, footer.TextContent);
        }

        [Fact(DisplayName = "B-POPUP-100 Present FooterTemplate renders its content once, after the body")]
        public void Footer_Present()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.FooterTemplate, Text("Actions"))
                .Add(x => x.ChildContent, Text("Body")));
            IElement footer = Assert.Single(cut.FindAll(".e-popup-footer"));
            Assert.Equal("Actions", footer.TextContent);
            IElement root = cut.Find(Root);
            Assert.Equal(Seq("e-popup-content", "e-popup-footer"), root.Children.Select(c => c.ClassName));
        }

        // B-POPUP-101..105: body slot precedence.

        [Fact(DisplayName = "B-POPUP-101 No body slot renders no body wrapper")]
        public void Body_Absent()
        {
            Assert.Empty(Open().FindAll(".e-popup-content"));
        }

        [Fact(DisplayName = "B-POPUP-102 ChildContent only renders in the body wrapper")]
        public void Body_ChildContentOnly()
        {
            IElement body = Assert.Single(Open(p => p.Add(x => x.ChildContent, Text("Child"))).FindAll(".e-popup-content"));
            Assert.Equal("Child", body.TextContent);
        }

        [Fact(DisplayName = "B-POPUP-103 ContentTemplate only renders in the body wrapper")]
        public void Body_ContentTemplateOnly()
        {
            IElement body = Assert.Single(Open(p => p.Add(x => x.ContentTemplate, Text("Template"))).FindAll(".e-popup-content"));
            Assert.Equal("Template", body.TextContent);
        }

        [Fact(DisplayName = "B-POPUP-104 ContentTemplate wins over ChildContent")]
        public void Body_Both()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.ContentTemplate, Text("Template"))
                .Add(x => x.ChildContent, Text("Child")));
            IElement body = Assert.Single(cut.FindAll(".e-popup-content"));
            Assert.Equal("Template", body.TextContent);
            Assert.DoesNotContain("Child", cut.Markup, StringComparison.Ordinal);
        }

        [Fact(DisplayName = "B-POPUP-105 An empty ContentTemplate still wins over ChildContent")]
        public void Body_EmptyTemplateWins()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.ContentTemplate, Empty)
                .Add(x => x.ChildContent, Text("Child")));
            IElement body = Assert.Single(cut.FindAll(".e-popup-content"));
            Assert.Equal(string.Empty, body.TextContent);
            Assert.DoesNotContain("Child", cut.Markup, StringComparison.Ordinal);
        }

        // B-POPUP-106..107: nested lifecycle and no generated semantic chrome.

        [Fact(DisplayName = "B-POPUP-106 Nested components initialize on open, dispose on close, and retain root semantics")]
        public void Nested_LifecycleAndNoChrome()
        {
            PopupLifecycleProbe.LifecycleCounter counter = new();
            RenderFragment probe = builder =>
            {
                builder.OpenComponent<PopupLifecycleProbe>(0);
                builder.AddAttribute(1, nameof(PopupLifecycleProbe.Counter), counter);
                builder.CloseComponent();
            };

            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ChildContent, probe));
            Assert.Equal(1, counter.Initialized);

            Assert.Equal("dialog", cut.Find(Root).GetAttribute("role"));
            foreach (IElement element in cut.FindAll(".e-popup-content"))
            {
                Assert.Null(element.GetAttribute("role"));
                Assert.Null(element.GetAttribute("aria-modal"));
                Assert.Null(element.GetAttribute("tabindex"));
            }

            cut.Render(p => p.Add(x => x.Visible, false));
            Assert.Equal(1, counter.Disposed);
            Assert.Empty(cut.FindAll("[data-testid='probe']"));
        }

        [Fact(DisplayName = "B-POPUP-107 A consumer supplies its own role, ARIA and trigger; SfPopup adds none of its own")]
        public void Nested_ConsumerOwnsSemantics()
        {
            IRenderedComponent<PopupTestConsumer> cut = Render<PopupTestConsumer>(p => p
                .Add(x => x.Expanded, true)
                .Add(x => x.Role, "listbox")
                .Add(x => x.ChildContent, Text("Options")));

            IElement root = cut.Find(Root);
            Assert.Equal("consumer-popup", root.Id);
            Assert.Equal("listbox", root.GetAttribute("role"));
            Assert.Equal("consumer-trigger", root.GetAttribute("aria-labelledby"));
            Assert.Null(root.GetAttribute("aria-modal"));
            Assert.Null(root.GetAttribute("aria-label"));
            Assert.Equal("true", cut.Find("[data-testid='consumer-trigger']").GetAttribute("aria-expanded"));
        }

        [Fact(DisplayName = "B-POPUP-108 A raw HTML string in a slot is encoded, not interpreted")]
        public void RawHtml_IsEncoded()
        {
            const string html = "<img src=x onerror=alert(1)><script>alert(2)</script>";
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.HeaderTemplate, Text(html))
                .Add(x => x.ChildContent, Text(html)));

            Assert.Empty(cut.FindAll("img"));
            Assert.Empty(cut.FindAll("script"));
            Assert.Equal(html, cut.Find(".e-popup-content").TextContent);
            Assert.Equal(html, cut.Find(".e-popup-header").TextContent);
        }

        [Fact(DisplayName = "B-POPUP-167 Direction is inherited: the root sets no dir and no RTL class")]
        public void Direction_IsInherited()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ChildContent, Text("Body")));
            IElement root = cut.Find(Root);
            Assert.Null(root.GetAttribute("dir"));
            Assert.DoesNotContain("e-rtl", root.ClassList);
        }

        [Fact(DisplayName = "B-POPUP-168 The root defaults to dialog and typed ARIA wins over HtmlAttributes")]
        public void Aria_DefaultsAndPrecedence()
        {
            IElement neutral = Open().Find(Root);
            Assert.Equal("dialog", neutral.GetAttribute("role"));
            Assert.Null(neutral.GetAttribute("aria-label"));
            Assert.Null(neutral.GetAttribute("aria-labelledby"));
            Assert.Null(neutral.GetAttribute("aria-describedby"));
            Assert.Null(neutral.GetAttribute("aria-modal"));

            Dictionary<string, object> attributes = new()
            {
                ["id"] = "from-attributes",
                ["role"] = "presentation",
                ["aria-label"] = "from attributes",
                ["aria-labelledby"] = "attr-label",
                ["aria-describedby"] = "attr-desc",
                ["data-owner"] = "grid",
            };
            IElement root = Open(p => p
                .Add(x => x.HtmlAttributes, attributes)
                .Add(x => x.Id, "typed-id")
                .Add(x => x.Role, "dialog")
                .Add(x => x.AriaLabel, "Typed label")
                .Add(x => x.AriaLabelledBy, "typed-label")
                .Add(x => x.AriaDescribedBy, "typed-desc")).Find(Root);

            Assert.Equal("typed-id", root.Id);
            Assert.Equal("dialog", root.GetAttribute("role"));
            Assert.Equal("Typed label", root.GetAttribute("aria-label"));
            Assert.Equal("typed-label", root.GetAttribute("aria-labelledby"));
            Assert.Equal("typed-desc", root.GetAttribute("aria-describedby"));
            Assert.Equal("grid", root.GetAttribute("data-owner"));
            Assert.Null(root.GetAttribute("aria-modal"));
        }

        [Fact(DisplayName = "B-POPUP-200 InitialFocusTarget is passed to the focus interop after the first position")]
        public void InitialFocusTarget_IsPassedToFocusInterop()
        {
            ElementReference target = new("initial-focus");
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.InitialFocusTarget, target)
                .Add(x => x.ChildContent, Text("Body")));

            JSRuntimeInvocation invocation = PopupModule.Invocations["focusInitial"][^1];
            Assert.Equal("initial-focus", Assert.IsType<ElementReference>(invocation.Arguments[1]).Id);
            Assert.True(Assert.IsType<bool>(invocation.Arguments[2]));
            Assert.False(Assert.IsType<bool>(invocation.Arguments[3]));
        }

        [Fact(DisplayName = "B-POPUP-203 None suppresses automatic focus while preserving the explicit target parameter")]
        public void InitialFocusBehavior_None_IsPassedToFocusInterop()
        {
            ElementReference target = new("initial-focus");
            Open(p => p
                .Add(x => x.InitialFocusBehavior, InitialFocusBehavior.None)
                .Add(x => x.InitialFocusTarget, target));

            JSRuntimeInvocation invocation = PopupModule.Invocations["focusInitial"][^1];
            Assert.Equal("initial-focus", Assert.IsType<ElementReference>(invocation.Arguments[1]).Id);
            Assert.False(Assert.IsType<bool>(invocation.Arguments[2]));
            Assert.False(Assert.IsType<bool>(invocation.Arguments[3]));
        }

        [Fact(DisplayName = "B-POPUP-204 Automatic modal focus enables the existing fallback")]
        public void InitialFocusBehavior_AutomaticModal_PassesModalFallbackToFocusInterop()
        {
            Open(p => p.Add(x => x.ShowBackdrop, true));

            JSRuntimeInvocation invocation = PopupModule.Invocations["focusInitial"][^1];
            Assert.True(Assert.IsType<bool>(invocation.Arguments[2]));
            Assert.True(Assert.IsType<bool>(invocation.Arguments[3]));
        }

        [Fact(DisplayName = "B-POPUP-169 Class, style and data attributes merge; unsafe size values are rejected with 7110")]
        public void ClassStyleAndSizeMerge()
        {
            Dictionary<string, object> attributes = new()
            {
                ["class"] = "from-attributes",
                ["style"] = "color: red",
                ["data-testid"] = "consumer-override",
                ["data-kind"] = "menu",
            };
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.CssClass, "custom-a custom-b")
                .Add(x => x.Style, "margin: 2px; padding: 4px")
                .Add(x => x.HtmlAttributes, attributes)
                .Add(x => x.Width, "240px")
                .Add(x => x.MaxHeight, "calc(100vh - 32px)")
                .Add(x => x.Height, "10px; background: url(x)")
                .Add(x => x.MinWidth, "expression(alert(1))"));

            IElement root = cut.Find(Root);
            Assert.Equal(Seq("e-popup", "custom-a", "custom-b", "from-attributes"), root.ClassList.ToArray());
            Assert.Equal("menu", root.GetAttribute("data-kind"));

            string style = root.GetAttribute("style") ?? string.Empty;
            Assert.Contains("margin: 2px", style, StringComparison.Ordinal);
            Assert.Contains("padding: 4px", style, StringComparison.Ordinal);
            Assert.Contains("color: red", style, StringComparison.Ordinal);
            Assert.Contains("width: 240px", style, StringComparison.Ordinal);
            Assert.Contains("max-height: calc(100vh - 32px)", style, StringComparison.Ordinal);
            Assert.DoesNotContain("url(", style, StringComparison.Ordinal);
            Assert.DoesNotContain("expression(", style, StringComparison.Ordinal);
            Assert.DoesNotContain("height: 10px", style, StringComparison.Ordinal);

            Assert.Equal(2, _logger.Entries.Count(e => e.EventId == 7110));
            Assert.All(_logger.Entries, e => Assert.DoesNotContain("url(", e.Message, StringComparison.Ordinal));
        }

        [Fact(DisplayName = "B-POPUP-170 Generated ids are deterministic per scope and an explicit Id wins")]
        public void DeterministicId()
        {
            IRenderedComponent<PopupGroup> cut = Render<PopupGroup>();
            string[] ids = cut.FindAll(Root).Select(e => e.Id ?? string.Empty).ToArray();
            Assert.Equal(Seq("sf-popup-1", "sf-popup-2", "sf-popup-3"), ids);

            cut.Render(p => p.Add(x => x.Revision, 1));
            Assert.Equal(ids, cut.FindAll(Root).Select(e => e.Id ?? string.Empty).ToArray());

            using BunitContext second = new();
            second.JSInterop.Mode = JSRuntimeMode.Loose;
            second.Services.AddSyncfusionBlazorToolkit();
            second.ComponentFactories.AddStub<SfThemeRoot>();
#if NET9_0_OR_GREATER
            second.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
#endif
            BunitJSModuleInterop secondModule = second.JSInterop.SetupModule(ModulePath);
            secondModule.Mode = JSRuntimeMode.Loose;
            secondModule.Setup<string>("position", _ => true).SetResult(PositionOk("Center"));
            IRenderedComponent<SfPopup> other = second.Render<SfPopup>(p => p.Add(x => x.Visible, true));
            Assert.Equal("sf-popup-1", other.Find(Root).Id);

            Assert.Equal("explicit", Open(p => p.Add(x => x.Id, "explicit")).Find(Root).Id);
        }
    }
}
