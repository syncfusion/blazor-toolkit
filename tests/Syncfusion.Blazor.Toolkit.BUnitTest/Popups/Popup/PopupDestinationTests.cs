using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// DOM destination, content lifetime and static rendering (B-POPUP-109–126, 171–172; Spec §5, §6).
    /// </summary>
    public class PopupDestinationTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private const string Probe = "[data-testid='probe']";

        private readonly PopupTestLogger _logger = new();

        private readonly PopupLifecycleProbe.LifecycleCounter _counter = new();

        public PopupDestinationTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private IRenderedComponent<PopupDestinationFixture> RenderFixture(
            PopupRenderMode mode,
            PopupContentMode lifetime,
            Action<ComponentParameterCollectionBuilder<PopupDestinationFixture>>? configure = null,
            string? hostId = "local",
            bool bodyHost = true)
        {
            return Render<PopupDestinationFixture>(p =>
            {
                p.Add(x => x.Mode, mode)
                 .Add(x => x.Lifetime, lifetime)
                 .Add(x => x.HostId, mode == PopupRenderMode.Host ? hostId : null)
                 .Add(x => x.ShowLocalHost, true)
                 .Add(x => x.ShowBodyHost, bodyHost)
                 .Add(x => x.Counter, _counter);
                configure?.Invoke(p);
            });
        }

        private static string WrapperFor(PopupRenderMode mode)
        {
            return mode switch
            {
                PopupRenderMode.Inline => "inline-parent",
                PopupRenderMode.DocumentBody => "body-wrap",
                PopupRenderMode.Host => "local-wrap",
                _ => throw new ArgumentOutOfRangeException(nameof(mode)),
            };
        }

        private static IElement SingleRootIn(IRenderedComponent<PopupDestinationFixture> cut, string wrapper)
        {
            IElement root = Assert.Single(cut.FindAll(Root));
            Assert.NotNull(root.Closest("[data-testid='" + wrapper + "']"));
            return root;
        }

        private static void AssertHiddenRetained(IElement root)
        {
            Assert.True(root.HasAttribute("hidden"));
            Assert.True(root.HasAttribute("inert"));
            Assert.Contains("e-popup-hidden", root.ClassList);
        }

        /// <summary>
        /// One row of the destination × content mode table (TEST-MATRIX "Destination and lifetime combinations"):
        /// state before the first open, while open, after close and after reopen, at the selected destination.
        /// </summary>
        private async Task AssertCombinationAsync(PopupRenderMode mode, PopupContentMode lifetime)
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(mode, lifetime);
            string wrapper = WrapperFor(mode);

            if (lifetime == PopupContentMode.KeepMounted)
            {
                AssertHiddenRetained(SingleRootIn(cut, wrapper));
                Assert.Equal(1, _counter.Initialized);
            }
            else
            {
                Assert.Empty(cut.FindAll(Root));
                Assert.Equal(0, _counter.Initialized);
            }

            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            IElement open = SingleRootIn(cut, wrapper);
            Assert.False(open.HasAttribute("hidden"));
            Assert.Single(cut.FindAll(Probe));
            Assert.Equal(1, _counter.Initialized);

            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            if (lifetime == PopupContentMode.DestroyOnClose)
            {
                Assert.Empty(cut.FindAll(Root));
                Assert.Equal(1, _counter.Disposed);
            }
            else
            {
                AssertHiddenRetained(SingleRootIn(cut, wrapper));
                Assert.Equal(0, _counter.Disposed);
            }

            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            SingleRootIn(cut, wrapper);
            Assert.Equal(lifetime == PopupContentMode.DestroyOnClose ? 2 : 1, _counter.Initialized);
            Assert.Equal(Seq("Opening", "Opened", "Closing:Programmatic", "Closed:Programmatic", "Opening", "Opened"), cut.Instance.Log);
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        private static IDocument ParseStaticHtml(string html) => new HtmlParser().ParseDocument(html);

        private static Task<string> RenderStaticAsync<TComponent>(IReadOnlyDictionary<string, object?> parameters)
            where TComponent : IComponent =>
            StaticHtmlRenderer.RenderAsync<TComponent>(parameters);

        // B-POPUP-109..117: destination × content mode.

        [Fact(DisplayName = "B-POPUP-109 Inline × DestroyOnClose: mount while open, unmount after close")]
        public Task Inline_DestroyOnClose()
        {
            return AssertCombinationAsync(PopupRenderMode.Inline, PopupContentMode.DestroyOnClose);
        }

        [Fact(DisplayName = "B-POPUP-110 Inline × KeepMounted: mounted from first render, hidden after close")]
        public Task Inline_KeepMounted()
        {
            return AssertCombinationAsync(PopupRenderMode.Inline, PopupContentMode.KeepMounted);
        }

        [Fact(DisplayName = "B-POPUP-111 Inline × Lazy: mount on first open, retained hidden thereafter")]
        public Task Inline_Lazy()
        {
            return AssertCombinationAsync(PopupRenderMode.Inline, PopupContentMode.Lazy);
        }

        [Fact(DisplayName = "B-POPUP-112 DocumentBody × DestroyOnClose: rendered by the body host, destroyed after close")]
        public Task Body_DestroyOnClose()
        {
            return AssertCombinationAsync(PopupRenderMode.DocumentBody, PopupContentMode.DestroyOnClose);
        }

        [Fact(DisplayName = "B-POPUP-113 DocumentBody × KeepMounted: mounted hidden in the body host")]
        public Task Body_KeepMounted()
        {
            return AssertCombinationAsync(PopupRenderMode.DocumentBody, PopupContentMode.KeepMounted);
        }

        [Fact(DisplayName = "B-POPUP-114 DocumentBody × Lazy: mounted in the body host on first open, retained hidden")]
        public Task Body_Lazy()
        {
            return AssertCombinationAsync(PopupRenderMode.DocumentBody, PopupContentMode.Lazy);
        }

        [Fact(DisplayName = "B-POPUP-115 Host × DestroyOnClose: rendered by the named host, destroyed after close")]
        public Task Host_DestroyOnClose()
        {
            return AssertCombinationAsync(PopupRenderMode.Host, PopupContentMode.DestroyOnClose);
        }

        [Fact(DisplayName = "B-POPUP-116 Host × KeepMounted: host content starts mounted and stays hidden")]
        public Task Host_KeepMounted()
        {
            return AssertCombinationAsync(PopupRenderMode.Host, PopupContentMode.KeepMounted);
        }

        [Fact(DisplayName = "B-POPUP-117 Host × Lazy: mounted after the first host-backed open")]
        public Task Host_Lazy()
        {
            return AssertCombinationAsync(PopupRenderMode.Host, PopupContentMode.Lazy);
        }

        // B-POPUP-118..126.

        [Fact(DisplayName = "B-POPUP-118 The body host is found before or after the popup; Static SSR without it renders inline")]
        public async Task BodyHostLookup_AndStaticFallback()
        {
            // A body host after the popup is the fixture default (B-POPUP-112); here it comes first.
            IRenderedComponent<PopupDestinationFixture> before = RenderFixture(PopupRenderMode.DocumentBody, PopupContentMode.DestroyOnClose,
                p => p.Add(x => x.Visible, true).Add(x => x.BodyHostFirst, true));
            SingleRootIn(before, "body-wrap");

            string html = await RenderStaticAsync<PopupDestinationFixture>(new Dictionary<string, object?>
            {
                [nameof(PopupDestinationFixture.Mode)] = PopupRenderMode.DocumentBody,
                [nameof(PopupDestinationFixture.Visible)] = true,
                [nameof(PopupDestinationFixture.Counter)] = _counter
            });
            IDocument document = ParseStaticHtml(html);
            IElement root = Assert.Single(document.QuerySelectorAll(Root));
            Assert.NotNull(root.Closest("[data-testid='inline-parent']"));
            Assert.Contains("e-popup-static", root.ClassList);
        }

        [Theory(DisplayName = "B-POPUP-119 A missing host keeps the popup closed with a diagnostic and no silent fallback")]
        [InlineData(PopupRenderMode.Host, "missing", 7102)]
        [InlineData(PopupRenderMode.Host, "", 7107)]
        [InlineData(PopupRenderMode.DocumentBody, null, 7102)]
        public async Task MissingHost(PopupRenderMode mode, string? hostId, int eventId)
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(mode, PopupContentMode.DestroyOnClose, null, hostId, bodyHost: false);
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());

            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(0, _counter.Initialized);
            Assert.DoesNotContain("Opened", cut.Instance.Log);
            Assert.Contains(_logger.Entries, e => e.EventId == eventId);
            Assert.Empty(PopupModule.Invocations["position"]);
        }

        [Theory(DisplayName = "B-POPUP-120 A duplicate host keeps the popup closed with diagnostic 7103 and requests VisibleChanged(false) once")]
        [InlineData(PopupRenderMode.Host)]
        [InlineData(PopupRenderMode.DocumentBody)]
        public void DuplicateHost(PopupRenderMode mode)
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(mode, PopupContentMode.DestroyOnClose, p => p
                .Add(x => x.Controlled, true)
                .Add(x => x.Visible, true)
                .Add(x => x.DuplicateLocalHost, true)
                .Add(x => x.DuplicateBodyHost, true));

            cut.WaitForAssertion(() => Assert.Contains(_logger.Entries, e => e.EventId == 7103));
            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(Seq("VisibleChanged:False"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-121 A destination change while open applies on the next open, never by moving the surface")]
        public async Task DestinationFixedForOneOpen()
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.Host, PopupContentMode.DestroyOnClose);
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            SingleRootIn(cut, "local-wrap");

            cut.Render(p => p.Add(x => x.Mode, PopupRenderMode.Inline));
            SingleRootIn(cut, "local-wrap");
            Assert.Equal(1, _counter.Initialized);

            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            SingleRootIn(cut, "inline-parent");
        }

        [Fact(DisplayName = "B-POPUP-122 DestroyOnClose leaves no closed markup; a ContentMode change applies at the next close")]
        public async Task ClosedState_DestroyOnClose()
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.Inline, PopupContentMode.KeepMounted);
            Assert.Single(cut.FindAll(Root));

            cut.Render(p => p.Add(x => x.Lifetime, PopupContentMode.DestroyOnClose));
            Assert.Single(cut.FindAll(Root));
            Assert.Equal(0, _counter.Disposed);

            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(1, _counter.Disposed);
        }

        [Fact(DisplayName = "B-POPUP-123 KeepMounted closed markup is hidden, inert and keeps child state")]
        public async Task ClosedState_KeepMounted()
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.Inline, PopupContentMode.KeepMounted);
            AssertHiddenRetained(cut.Find(Root));
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            AssertHiddenRetained(cut.Find(Root));
            Assert.Equal(1, _counter.Initialized);
            Assert.Equal(0, _counter.Disposed);
        }

        [Fact(DisplayName = "B-POPUP-124 Lazy has no markup before the first open and hidden, inert markup after it")]
        public async Task ClosedState_Lazy()
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.Inline, PopupContentMode.Lazy);
            Assert.Empty(cut.FindAll(Root));
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            AssertHiddenRetained(cut.Find(Root));
        }

        [Fact(DisplayName = "B-POPUP-125 Removing a host closes its popup with Closed(Programmatic), no Closing, VisibleChanged(false)")]
        public void RemovedHostClosesPopups()
        {
            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.Host, PopupContentMode.KeepMounted, p => p
                .Add(x => x.Controlled, true)
                .Add(x => x.Visible, true));
            cut.WaitForAssertion(() => Assert.Contains("Opened", cut.Instance.Log));
            cut.Instance.Log.Clear();

            cut.Render(p => p.Add(x => x.ShowLocalHost, false));

            cut.WaitForAssertion(() => Assert.Equal(Seq("VisibleChanged:False", "Closed:Programmatic"), cut.Instance.Log));
            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(1, _counter.Disposed);
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-126 RenderMode is a DOM destination, not a Blazor render mode")]
        public async Task DestinationIsNotBlazorRenderMode()
        {
            Assert.Equal(typeof(PopupRenderMode), typeof(SfPopup).GetProperty(nameof(SfPopup.RenderMode))!.PropertyType);

            string html = await RenderStaticAsync<PopupDestinationFixture>(new Dictionary<string, object?>
            {
                [nameof(PopupDestinationFixture.Mode)] = PopupRenderMode.Host,
                [nameof(PopupDestinationFixture.HostId)] = "local",
                [nameof(PopupDestinationFixture.ShowLocalHost)] = true,
                [nameof(PopupDestinationFixture.Visible)] = true,
                [nameof(PopupDestinationFixture.Counter)] = _counter
            });
            IDocument document = ParseStaticHtml(html);
            IElement root = Assert.Single(document.QuerySelectorAll(Root));
            Assert.NotNull(root.Closest("[data-testid='local-wrap']"));
            Assert.Contains("e-popup-static", root.ClassList);
        }

        [Fact(DisplayName = "B-POPUP-171 Static SSR renders visible markup with e-popup-static, no first-frame hiding and no interop")]
        public async Task StaticSsr_VisibleMarkup()
        {
            bool opened = false;
            string html = await RenderStaticAsync<SfPopup>(new Dictionary<string, object?>
            {
                [nameof(SfPopup.Visible)] = true,
                [nameof(SfPopup.Anchor)] = PopupAnchor.FromSelector("#target"),
                [nameof(SfPopup.ChildContent)] = (RenderFragment)(builder => builder.AddContent(0, "Body")),
                [nameof(SfPopup.Opened)] = EventCallback.Factory.Create<PopupOpenedEventArgs>(this, _ => opened = true)
            });
            IDocument document = ParseStaticHtml(html);
            IElement root = document.QuerySelector(Root)!;
            Assert.Contains("e-popup-static", root.ClassList);
            Assert.DoesNotContain("e-popup-positioning", root.ClassList);
            Assert.False(root.HasAttribute("hidden"));
            Assert.Equal("Body", document.QuerySelector("[data-testid='popup-content']")?.TextContent);
            Assert.False(opened);

            string closedHtml = await RenderStaticAsync<SfPopup>(new Dictionary<string, object?>
            {
                [nameof(SfPopup.Visible)] = false,
                [nameof(SfPopup.ContentMode)] = PopupContentMode.KeepMounted
            });
            IElement closedRoot = ParseStaticHtml(closedHtml).QuerySelector(Root)!;
            Assert.True(closedRoot.HasAttribute("hidden"));
        }

        [Fact(DisplayName = "B-POPUP-172 Static and interactive renders produce one surface with the same id at the selected host")]
        public async Task Hydration_OneSurfaceAtHost()
        {
            const string popupId = "hydration-popup";
            string staticHtml = await RenderStaticAsync<PopupDestinationFixture>(new Dictionary<string, object?>
            {
                [nameof(PopupDestinationFixture.Id)] = popupId,
                [nameof(PopupDestinationFixture.Mode)] = PopupRenderMode.DocumentBody,
                [nameof(PopupDestinationFixture.ShowBodyHost)] = true,
                [nameof(PopupDestinationFixture.Visible)] = true,
                [nameof(PopupDestinationFixture.Counter)] = new PopupLifecycleProbe.LifecycleCounter()
            });
            IDocument staticDocument = ParseStaticHtml(staticHtml);
            IElement staticRoot = Assert.Single(staticDocument.QuerySelectorAll(Root));
            Assert.NotNull(staticRoot.Closest("[data-testid='body-wrap']"));
            string staticId = staticRoot.Id!;

            IRenderedComponent<PopupDestinationFixture> cut = RenderFixture(PopupRenderMode.DocumentBody, PopupContentMode.DestroyOnClose,
                p => p.Add(x => x.Id, popupId).Add(x => x.Visible, true));
            IElement interactive = SingleRootIn(cut, "body-wrap");
            Assert.Equal(popupId, staticId);
            Assert.Equal(staticId, interactive.Id);
            Assert.DoesNotContain("e-popup-static", interactive.ClassList);
            Assert.All(PopupModule.Invocations, call => Assert.Contains(call.Identifier, Seq("attach", "beginOpen", "position", "focusInitial", "update", "detach")));
        }
    }
}
