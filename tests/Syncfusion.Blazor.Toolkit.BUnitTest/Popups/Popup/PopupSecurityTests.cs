using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Input safety, interop hardening, culture, lifetime and naming rules (B-POPUP-181–199, Spec §16–§17).
    /// </summary>
    public partial class PopupSecurityTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        [GeneratedRegex("71(0|1)[0-9]")]
        private static partial Regex DiagnosticIdPattern();

        [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
        private static partial Regex CssCommentPattern();

        [GeneratedRegex(@"\.([a-zA-Z][\w-]*)")]
        private static partial Regex CssClassPattern();

        [GeneratedRegex(@"setProperty\('(--[\w-]+)'")]
        private static partial Regex CustomPropertyPattern();

        [GeneratedRegex(@"'(data-e-[\w-]+)'")]
        private static partial Regex DataAttributePattern();

        private readonly PopupTestLogger _logger = new();

        public PopupSecurityTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private IRenderedComponent<SfPopup> Open(Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, true)
                 .Add(x => x.ChildContent, b => b.AddContent(0, "Body"));
                configure?.Invoke(p);
            });
        }

        private JsonElement LastRequest()
        {
            object? json = PopupModule.Invocations["position"][^1].Arguments[2];
            return JsonDocument.Parse(Assert.IsType<string>(json)).RootElement;
        }

        private PopupInterop Callbacks()
        {
            object? reference = PopupModule.Invocations["attach"][^1].Arguments[2];
            return Assert.IsType<DotNetObjectReference<PopupInterop>>(reference).Value;
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null &&
                   !File.Exists(Path.Combine(directory.FullName, "src", "Syncfusion.Blazor.Toolkit.csproj")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new DirectoryNotFoundException("Could not locate the repository root.");
        }

        // B-POPUP-181..182: a selector is data for querySelectorAll, never markup or script.

        [Fact(DisplayName = "B-POPUP-181 A selector with markup is sent as text only and never rendered")]
        public void Selector_Markup_NotRendered()
        {
            const string selector = "<img src=x onerror=alert(1)>";
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.Anchor, PopupAnchor.FromSelector(selector)));
            Assert.Equal(selector, LastRequest().GetProperty("selector").GetString());
            Assert.Empty(cut.FindAll("img"));
            Assert.DoesNotContain("onerror", cut.Markup, StringComparison.OrdinalIgnoreCase);
        }

        [Fact(DisplayName = "B-POPUP-182 A script-like selector is not evaluated and does not reach logs or markup")]
        public void Selector_Script_NotEvaluated()
        {
            const string selector = "');alert(document.cookie);('";
            Respond(PositionFailed("invalidSelector"));
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.Anchor, PopupAnchor.FromSelector(selector)));
            Assert.Equal(selector, LastRequest().GetProperty("selector").GetString());
            Assert.Empty(cut.FindAll(Root));
            Assert.Contains(_logger.Entries, e => e.EventId == 7109);
            Assert.All(_logger.Entries, e => Assert.DoesNotContain("alert", e.Message, StringComparison.Ordinal));
            Assert.Empty(PopupModule.Invocations.Where(i => i.Identifier is "eval" or "Function"));
        }

        // B-POPUP-183..184: HtmlAttributes cannot overwrite internal or typed attributes.

        [Fact(DisplayName = "B-POPUP-183 HtmlAttributes cannot replace the id, role or typed ARIA attributes")]
        public void HtmlAttributes_TypedWin()
        {
            Dictionary<string, object> attributes = new()
            {
                ["ID"] = "evil",
                ["role"] = "dialog",
                ["aria-label"] = "Injected",
                ["aria-describedby"] = "injected-desc",
            };
            IElement root = Open(p => p
                .Add(x => x.Id, "safe")
                .Add(x => x.Role, "group")
                .Add(x => x.AriaLabel, "Typed")
                .Add(x => x.AriaDescribedBy, "typed-desc")
                .Add(x => x.HtmlAttributes, attributes)).Find(Root);
            Assert.Equal("safe", root.Id);
            Assert.Equal("group", root.GetAttribute("role"));
            Assert.Equal("Typed", root.GetAttribute("aria-label"));
            Assert.Equal("typed-desc", root.GetAttribute("aria-describedby"));
        }

        [Fact(DisplayName = "B-POPUP-184 HtmlAttributes cannot set the internal hidden, inert or data-testid attributes")]
        public void HtmlAttributes_InternalReserved()
        {
            Dictionary<string, object> attributes = new()
            {
                ["hidden"] = "hidden",
                ["INERT"] = "inert",
                ["data-testid"] = "consumer",
                ["data-kind"] = "menu",
            };
            IElement root = Open(p => p.Add(x => x.HtmlAttributes, attributes)).Find(Root);
            Assert.False(root.HasAttribute("hidden"));
            Assert.False(root.HasAttribute("inert"));
            Assert.Equal("popup-root", root.GetAttribute("data-testid"));
            Assert.Equal("menu", root.GetAttribute("data-kind"));
        }

        // B-POPUP-185..187: a size value is written as one CSS declaration value or not at all.

        [Theory(DisplayName = "B-POPUP-185 A size value with a semicolon is rejected with 7110")]
        [InlineData("10px; position: fixed")]
        [InlineData("10px;")]
        public void Size_Semicolon_Rejected(string value)
        {
            AssertRejected(value);
        }

        [Theory(DisplayName = "B-POPUP-186 A size value with a brace is rejected with 7110")]
        [InlineData("10px} .x{color:red")]
        [InlineData("{10px")]
        public void Size_Brace_Rejected(string value)
        {
            AssertRejected(value);
        }

        [Theory(DisplayName = "B-POPUP-187 A size value with url( is rejected with 7110")]
        [InlineData("url(https://example.test/x)")]
        [InlineData("calc(1px + URL(x))")]
        public void Size_Url_Rejected(string value)
        {
            AssertRejected(value);
        }

        private void AssertRejected(string value)
        {
            IElement root = Open(p => p.Add(x => x.Width, value)).Find(Root);
            string style = root.GetAttribute("style") ?? string.Empty;
            Assert.DoesNotContain("width:", style, StringComparison.Ordinal);
            Assert.False(LastRequest().GetProperty("hasWidth").GetBoolean());
            Assert.Single(_logger.Entries, e => e.EventId == 7110);
            Assert.All(_logger.Entries, e => Assert.DoesNotContain(value, e.Message, StringComparison.Ordinal));
        }

        [Fact(DisplayName = "B-POPUP-188 Encoded text in ChildContent renders no element")]
        public void EncodedText_NoElement()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.ChildContent, b => b.AddContent(0, "<script>alert(1)</script><b>bold</b>")));
            IElement content = cut.Find("[data-testid='popup-content']");
            Assert.Empty(content.Children);
            Assert.Equal("<script>alert(1)</script><b>bold</b>", content.TextContent);
        }

        // B-POPUP-189..190: interop callbacks after disposal are ignored.

        [Fact(DisplayName = "B-POPUP-189 Position and anchor callbacks after disposal raise nothing and log nothing")]
        public async Task Callbacks_AfterDispose_Position()
        {
            List<PopupPositionChangedEventArgs> changes = [];
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.PositionChanged, e => changes.Add(e)));
            PopupInterop callbacks = Callbacks();
            int logged = _logger.Entries.Count;
            await DisposeComponentsAsync();

            await callbacks.OnPlacementChanged("Top", 99);
            await callbacks.OnAnchorLost();
            await callbacks.OnPositionFailed();
            Assert.Single(changes);
            Assert.Equal(logged, _logger.Entries.Count);
        }

        [Fact(DisplayName = "B-POPUP-190 A dismissal callback after disposal raises no close event")]
        public async Task Callbacks_AfterDispose_Dismiss()
        {
            List<string> log = [];
            Open(p => p
                .Add(x => x.CloseOnEscape, true)
                .Add(x => x.Closing, e => log.Add("Closing"))
                .Add(x => x.Closed, e => log.Add("Closed")));
            PopupInterop callbacks = Callbacks();
            await DisposeComponentsAsync();

            await callbacks.OnDismissRequested("Escape");
            Assert.Empty(log);
        }

        [Fact(DisplayName = "B-POPUP-191 The base renders no end-user text")]
        public void NoEndUserText()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.ShowBackdrop, true));
            Assert.Equal(string.Empty, cut.Find(Root).TextContent.Trim());
            Assert.Equal(string.Empty, cut.Find("[data-testid='popup-backdrop']").TextContent.Trim());
            Assert.Null(cut.Find(Root).GetAttribute("aria-label"));
            Assert.Null(cut.Find(Root).GetAttribute("title"));
        }

        [Fact(DisplayName = "B-POPUP-192 Diagnostics never appear in markup")]
        public void Diagnostics_NotInMarkup()
        {
            Respond(PositionFailed("anchorAmbiguous"));
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.Anchor, PopupAnchor.FromSelector(".row"))
                .Add(x => x.Placement, (PopupPlacement)99)
                .Add(x => x.Width, "1px;"));
            Assert.Contains(_logger.Entries, e => e.EventId == 7101);
            Assert.Contains(_logger.Entries, e => e.EventId == 7106);
            Assert.Contains(_logger.Entries, e => e.EventId == 7110);
            foreach ((int _, string message) in _logger.Entries)
            {
                Assert.DoesNotContain(message, cut.Markup, StringComparison.Ordinal);
            }

            Assert.DoesNotMatch(DiagnosticIdPattern(), cut.Markup);
        }

        [Fact(DisplayName = "B-POPUP-194 Geometry values are culture-invariant under de-DE")]
        public void Geometry_CultureInvariant()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo previousUi = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                CultureInfo.CurrentUICulture = new CultureInfo("de-DE");
                Open(p => p
                    .Add(x => x.Anchor, PopupAnchor.FromClientPoint(12.5, 7.25))
                    .Add(x => x.OffsetX, 1.5)
                    .Add(x => x.OffsetY, -2.75));
                object? json = PopupModule.Invocations["position"][^1].Arguments[2];
                string request = Assert.IsType<string>(json);
                Assert.Contains("\"offsetX\":1.5", request, StringComparison.Ordinal);
                Assert.Contains("\"offsetY\":-2.75", request, StringComparison.Ordinal);
                Assert.Contains("\"x\":12.5", request, StringComparison.Ordinal);
                Assert.Contains("\"y\":7.25", request, StringComparison.Ordinal);
                Assert.DoesNotContain("1,5", request, StringComparison.Ordinal);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
            }
        }

        [Fact(DisplayName = "B-POPUP-196 A ContentMode change while open applies at the next close and open boundary")]
        public void ContentMode_AppliesAtBoundary()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ContentMode, PopupContentMode.KeepMounted));
            cut.Render(p => p.Add(x => x.ContentMode, PopupContentMode.DestroyOnClose));
            Assert.Single(cut.FindAll(Root));

            cut.Render(p => p.Add(x => x.Visible, false));
            Assert.Empty(cut.FindAll(Root));

            cut.Render(p => p.Add(x => x.ContentMode, PopupContentMode.KeepMounted));
            Assert.Empty(cut.FindAll(Root));
            cut.Render(p => p.Add(x => x.Visible, true));
            cut.Render(p => p.Add(x => x.Visible, false));
            Assert.Single(cut.FindAll(Root));
            Assert.True(cut.Find(Root).HasAttribute("hidden"));
        }

        [Fact(DisplayName = "B-POPUP-197 A parameter rerender while open does not replay the show transition")]
        public void Rerender_NoReplay()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ShowAnimation, new PopupAnimationSettings { Effect = PopupAnimationEffect.Fade, Duration = 150 }));
            int shows = PopupModule.Invocations.Count(i => i.Identifier == "animate" && (string?)i.Arguments[1] == "show");
            Assert.Equal(1, shows);

            cut.Render(p => p.Add(x => x.CssClass, "changed"));
            cut.Render(p => p.Add(x => x.OffsetX, 4));
            Assert.Equal(1, PopupModule.Invocations.Count(i => i.Identifier == "animate" && (string?)i.Arguments[1] == "show"));
        }

        [Fact(DisplayName = "B-POPUP-199 Every component-owned class and custom property uses the e-popup prefix")]
        public void Naming_EPopupPrefix()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.ShowBackdrop, true)
                .Add(x => x.HeaderTemplate, b => b.AddContent(0, "H"))
                .Add(x => x.ChildContent, b => b.AddContent(0, "B"))
                .Add(x => x.FooterTemplate, b => b.AddContent(0, "F")));
            IEnumerable<string> rendered = cut.FindAll("[class]").SelectMany(e => e.ClassList);
            Assert.All(rendered, c => Assert.StartsWith("e-popup", c, StringComparison.Ordinal));

            string root = FindRepositoryRoot();
            string css = CssCommentPattern().Replace(File.ReadAllText(Path.Combine(root, "src", "Components", "Popups", "Popup", "SfPopup.razor.css")), string.Empty);
            // e-rtl is the Toolkit-wide direction class, shared with Card and Button; it is not Popup-owned.
            string[] classes = css.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(line => line.StartsWith(".", StringComparison.Ordinal) && !line.Contains("::deep", StringComparison.Ordinal))
                .SelectMany(line => CssClassPattern().Matches(line).Select(match => match.Groups[1].Value))
                .Distinct()
                .Where(c => c != "e-rtl")
                .Where(c => c != "e-datepicker-sfpopup" && c != "e-timepicker-sfpopup")
                .ToArray();
            Assert.NotEmpty(classes);
            Assert.All(classes, c => Assert.StartsWith("e-popup", c, StringComparison.Ordinal));

            string script = File.ReadAllText(Path.Combine(root, "src", "wwwroot", "scripts", "popup.js"));
            string[] properties = CustomPropertyPattern().Matches(script).Select(m => m.Groups[1].Value).Distinct().ToArray();
            Assert.NotEmpty(properties);
            Assert.All(properties, p => Assert.StartsWith("--e-popup-", p, StringComparison.Ordinal));
            string[] dataAttributes = DataAttributePattern().Matches(script).Select(m => m.Groups[1].Value).Distinct().ToArray();
            Assert.All(dataAttributes, a => Assert.StartsWith("data-e-popup-", a, StringComparison.Ordinal));
        }

        private void Respond(string json)
        {
            PopupModule.Setup<string>("position", _ => true).SetResult(json);
        }
    }
}
