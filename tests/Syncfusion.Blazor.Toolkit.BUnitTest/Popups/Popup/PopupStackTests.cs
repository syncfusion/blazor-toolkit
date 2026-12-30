using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Backdrop, dismissal policy, nesting and stack cleanup (B-POPUP-127–152; Spec §9). The browser decides which
    /// entry is topmost and what is outside; these tests cover the contract between the component and popup.js:
    /// the flags each pass sends, the dismissal callback and the close cascade. Layer levels are asserted in
    /// layering.spec.ts (option B, Evidence §2f).
    /// </summary>
    public class PopupStackTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private const string Backdrop = "[data-testid='popup-backdrop']";

        private readonly List<string> _log = [];

        private bool _cancelClosing;

        private Task _closingGate = Task.CompletedTask;

        private IRenderedComponent<SfPopup> Open(Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, true)
                 .Add(x => x.Closing, async e =>
                 {
                     _log.Add("Closing:" + e.Reason);
                     e.Cancel = _cancelClosing;
                     await _closingGate;
                 })
                 .Add(x => x.Closed, e => _log.Add("Closed:" + e.Reason))
                 .Add(x => x.ChildContent, b => b.AddContent(0, "Body"));
                configure?.Invoke(p);
            });
        }

        private PopupInterop Callbacks(string? id = null)
        {
            JSRuntimeInvocation attach = id is null
                ? PopupModule.Invocations["attach"][^1]
                : PopupModule.Invocations["attach"].Last(i => (string?)i.Arguments[0] == id);
            return Assert.IsType<DotNetObjectReference<PopupInterop>>(attach.Arguments[2]).Value;
        }

        private JsonElement LastRequest()
        {
            return JsonDocument.Parse((string)PopupModule.Invocations["position"][^1].Arguments[2]!).RootElement;
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        // B-POPUP-127: backdrop.

        [Fact(DisplayName = "B-POPUP-127 The backdrop is modal when enabled and only while open")]
        public async Task Backdrop_IsModal()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ShowBackdrop, true).Add(x => x.ContentMode, PopupContentMode.KeepMounted));
            IElement backdrop = cut.Find(Backdrop);
            Assert.Contains("e-popup-backdrop", backdrop.ClassList);
            Assert.Equal("true", backdrop.GetAttribute("aria-hidden"));
            Assert.Null(backdrop.GetAttribute("role"));
            Assert.Equal("true", cut.Find(Root).GetAttribute("aria-modal"));
            Assert.Equal("dialog", cut.Find(Root).GetAttribute("role"));
            Assert.True(LastRequest().GetProperty("showBackdrop").GetBoolean());
        }

        [Fact(DisplayName = "B-POPUP-202 Modal root exposes aria-modal and the request reports modal state")]
        public void Modal_RootAndRequest()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ShowBackdrop, true));
            Assert.Equal("true", cut.Find(Root).GetAttribute("aria-modal"));
            Assert.True(LastRequest().GetProperty("showBackdrop").GetBoolean());
        }

        [Fact(DisplayName = "Backdrop and surface remain mounted together during hide motion")]
        public async Task Backdrop_HideEffectWaitsForSurface()
        {
            JSRuntimeInvocationHandler hide = PopupModule.SetupVoid("animate", i => (string?)i.Arguments[1] == "hide");
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.ShowBackdrop, true)
                .Add(x => x.HideAnimation, new PopupAnimationSettings
                {
                    Effect = PopupAnimationEffect.Fade,
                    Duration = 1
                }));

            Assert.Single(cut.FindAll(Backdrop));
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());

            Assert.Single(cut.FindAll(Root));
            Assert.Single(cut.FindAll(Backdrop));

            hide.SetVoidResult();
            cut.WaitForAssertion(() =>
            {
                Assert.Empty(cut.FindAll(Root));
                Assert.Empty(cut.FindAll(Backdrop));
            });
        }

        // B-POPUP-128..131: Escape and outside dismissal are independent.

        [Theory(DisplayName = "B-POPUP-128 Escape and outside dismissal flags are sent independently")]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void DismissFlags_Sent(bool escape, bool outside)
        {
            Open(p => p.Add(x => x.CloseOnEscape, escape).Add(x => x.DismissOnOutsideClick, outside));
            JsonElement request = LastRequest();
            Assert.Equal(escape, request.GetProperty("closeOnEscape").GetBoolean());
            Assert.Equal(outside, request.GetProperty("dismissOnOutsideClick").GetBoolean());
        }

        [Fact(DisplayName = "B-POPUP-129 An Escape request closes through Closing(Escape) only when CloseOnEscape is on")]
        public async Task Escape_Closes()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.CloseOnEscape, true));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("Escape"));
            Assert.Equal(Seq("Closing:Escape", "Closed:Escape"), _log);
            Assert.Empty(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-130 Escape and outside requests are ignored when their flag is off")]
        public async Task DisabledFlags_Ignored()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.CloseOnEscape, false));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("Escape"));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("OutsideClick"));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("BackdropClick"));
            Assert.Empty(_log);
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-131 An outside request closes through Closing(OutsideClick); Escape stays off")]
        public async Task Outside_Closes_EscapeStaysOff()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.DismissOnOutsideClick, true)
                .Add(x => x.CloseOnEscape, false));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("Escape"));
            Assert.Empty(_log);
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("OutsideClick"));
            Assert.Equal(Seq("Closing:OutsideClick", "Closed:OutsideClick"), _log);
        }

        // B-POPUP-132..133: backdrop press.

        [Fact(DisplayName = "B-POPUP-132 A backdrop press closes with BackdropClick when outside dismissal is on")]
        public async Task BackdropPress_WithDismissal()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ShowBackdrop, true).Add(x => x.DismissOnOutsideClick, true));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("BackdropClick"));
            Assert.Equal(Seq("Closing:BackdropClick", "Closed:BackdropClick"), _log);
        }

        [Fact(DisplayName = "B-POPUP-133 A backdrop press does nothing when outside dismissal is off")]
        public async Task BackdropPress_WithoutDismissal()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ShowBackdrop, true));
            Assert.False(LastRequest().GetProperty("dismissOnOutsideClick").GetBoolean());
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("BackdropClick"));
            Assert.Empty(_log);
            Assert.Single(cut.FindAll(Backdrop));
        }

        // B-POPUP-134..135: inside presses never reach .NET; an unknown reason is ignored.

        [Fact(DisplayName = "B-POPUP-134 The engine receives the anchor element, so presses on it count as inside")]
        public void AnchorSentToEngine()
        {
            ElementReference anchor = new("anchor-1");
            Open(p => p.Add(x => x.Anchor, PopupAnchor.FromElement(anchor)).Add(x => x.DismissOnOutsideClick, true));
            Assert.Equal("anchor-1", Assert.IsType<ElementReference>(PopupModule.Invocations["position"][^1].Arguments[1]).Id);
        }

        [Fact(DisplayName = "B-POPUP-135 A dismissal request with an unknown reason, or while closed, does nothing")]
        public async Task UnknownReason_Ignored()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.DismissOnOutsideClick, true).Add(x => x.CloseOnEscape, true));
            PopupInterop callbacks = Callbacks();
            await cut.InvokeAsync(() => callbacks.OnDismissRequested("Inside"));
            await cut.InvokeAsync(() => callbacks.OnDismissRequested("Navigation"));
            Assert.Empty(_log);
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            _log.Clear();
            await cut.InvokeAsync(() => callbacks.OnDismissRequested("Escape"));
            Assert.Empty(_log);
        }

        // B-POPUP-136..137: a child's interaction leaves the parent open.

        [Fact(DisplayName = "B-POPUP-136 A child sends its parent's id, so the engine treats it as inside the parent")]
        public async Task ChildCarriesParentId()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            JsonElement child = JsonDocument.Parse((string)PopupModule.Invocations["position"].Last(i => (string?)i.Arguments[0] == "first").Arguments[2]!).RootElement;
            Assert.Equal("parent", child.GetProperty("parentId").GetString());
            JsonElement parent = JsonDocument.Parse((string)PopupModule.Invocations["position"].Last(i => (string?)i.Arguments[0] == "parent").Arguments[2]!).RootElement;
            Assert.False(parent.TryGetProperty("parentId", out _));
        }

        [Fact(DisplayName = "B-POPUP-137 Closing a child leaves the parent open")]
        public async Task ChildClose_LeavesParent()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.HideAsync(PopupCloseReason.Escape).AsTask());
            Assert.Equal(Seq("first:Closing:Escape", "first:Closed:Escape"), cut.Instance.Log);
            Assert.True(cut.Instance.ParentVisible);
            Assert.Single(cut.FindAll("#parent"));
        }

        // B-POPUP-138..139: Escape routing is the engine's; the component accepts it once.

        [Fact(DisplayName = "B-POPUP-138 Escape on the top entry closes only that entry")]
        public async Task Escape_TopOnly()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Second.ShowAsync().AsTask());
            cut.Render(p => p.Add(x => x.ParentContent, PopupContentMode.DestroyOnClose));
            await cut.InvokeAsync(() => cut.Instance.Second.HideAsync(PopupCloseReason.Escape).AsTask());
            Assert.Equal(Seq("second:Closing:Escape", "second:Closed:Escape"), cut.Instance.Log);
            Assert.True(cut.Instance.ParentVisible);
        }

        [Fact(DisplayName = "B-POPUP-139 A top entry with Escape off ignores Escape and nothing else closes")]
        public async Task Escape_DisabledTopBlocks()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.CloseOnEscape, false));
            Assert.False(LastRequest().GetProperty("closeOnEscape").GetBoolean());
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("Escape"));
            Assert.Empty(_log);
        }

        // B-POPUP-140..141: cancelled close.

        [Fact(DisplayName = "B-POPUP-140 A cancelled Escape close keeps the popup open and attached")]
        public async Task CancelledEscape()
        {
            _cancelClosing = true;
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.CloseOnEscape, true));
            await cut.InvokeAsync(() => Callbacks().OnDismissRequested("Escape"));
            Assert.Equal(Seq("Closing:Escape"), _log);
            Assert.Single(cut.FindAll(Root));
            Assert.Empty(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-141 A cancelled parent close keeps its open children")]
        public async Task CancelledParentClose_KeepsChildren()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            cut.Instance.Log.Clear();
            cut.Render(p => p.Add(x => x.CancelParentClosing, true));
            await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());
            Assert.Equal(Seq("parent:Closing:Programmatic"), cut.Instance.Log);
            Assert.True(cut.Instance.FirstVisible);
            Assert.Single(cut.FindAll("#first"));
        }

        // B-POPUP-142..144: the parent closes its descendants newest first, before itself.

        [Fact(DisplayName = "B-POPUP-142 An accepted parent close closes open children newest first with ParentClosed, before the parent")]
        public async Task ParentClose_ReverseOrder()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Second.ShowAsync().AsTask());
            cut.Instance.Log.Clear();

            await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());

            Assert.Equal(Seq("parent:Closing:Programmatic", "second:Closed:ParentClosed", "first:Closed:ParentClosed", "parent:Closed:Programmatic"), cut.Instance.Log);
            Assert.False(cut.Instance.FirstVisible);
            Assert.False(cut.Instance.SecondVisible);
            Assert.Empty(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-143 The cascade is recursive: a grandchild closes before its parent")]
        public async Task ParentClose_Recursive()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Grandchild.ShowAsync().AsTask());
            cut.Instance.Log.Clear();

            await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());

            Assert.Equal(Seq("parent:Closing:Programmatic", "grandchild:Closed:ParentClosed", "first:Closed:ParentClosed", "parent:Closed:Programmatic"), cut.Instance.Log);
            Assert.False(cut.Instance.GrandchildVisible);
        }

        [Fact(DisplayName = "B-POPUP-144 A parent-driven close also cascades; closed children raise nothing")]
        public async Task ParentDrivenClose_Cascades()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>(p => p.Add(x => x.ParentContent, PopupContentMode.KeepMounted));
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            cut.Instance.Log.Clear();
            cut.Instance.ParentVisible = false;

            cut.Render(p => p.Add(x => x.ParentContent, PopupContentMode.KeepMounted));

            Assert.Equal(Seq("first:Closed:ParentClosed", "parent:Closed:Programmatic"), cut.Instance.Log);
            Assert.Empty(cut.FindAll("#first"));
        }

        // B-POPUP-145..146: siblings are independent.

        [Fact(DisplayName = "B-POPUP-145 Closing one popup leaves an unrelated sibling open")]
        public async Task Sibling_Isolated()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Sibling.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());
            Assert.True(cut.Instance.SiblingVisible);
            Assert.Single(cut.FindAll("#sibling"));
            Assert.DoesNotContain("sibling:Closed:ParentClosed", cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-146 Each open popup attaches its own engine entry and detaches only its own")]
        public async Task Sibling_OwnEntries()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Sibling.ShowAsync().AsTask());
            Assert.Equal(Seq("parent", "sibling"), PopupModule.Invocations["attach"].Select(i => (string)i.Arguments[0]!).ToArray());
            await cut.InvokeAsync(() => cut.Instance.Sibling.HideAsync().AsTask());
            Assert.Equal(Seq("sibling"), PopupModule.Invocations["detach"].Select(i => (string)i.Arguments[0]!).ToArray());
        }

        // B-POPUP-147..150: forced cleanup.

        [Fact(DisplayName = "B-POPUP-147 Navigation closes every open popup with Navigation and detaches each once")]
        public async Task Navigation_ClosesAll()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Sibling.ShowAsync().AsTask());
            cut.Instance.Log.Clear();

            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");

            cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(Root)));
            Assert.Contains("parent:Closed:Navigation", cut.Instance.Log);
            Assert.Contains("sibling:Closed:Navigation", cut.Instance.Log);
            Assert.Single(cut.Instance.Log, e => e.StartsWith("first:Closed:", StringComparison.Ordinal));
            Assert.Equal(3, PopupModule.Invocations["detach"].Count);
        }

        [Fact(DisplayName = "B-POPUP-148 Navigation raises no Closing")]
        public async Task Navigation_NoClosing()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            cut.Instance.Log.Clear();
            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");
            cut.WaitForAssertion(() => Assert.Contains("parent:Closed:Navigation", cut.Instance.Log));
            Assert.DoesNotContain(cut.Instance.Log, e => e.Contains("Closing", StringComparison.Ordinal));
        }

        [Fact(DisplayName = "B-POPUP-149 Disposing an open parent detaches it and its open child, raising nothing")]
        public async Task Dispose_ParentAndChild()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            List<string> log = cut.Instance.Log;
            log.Clear();
            await DisposeComponentsAsync();
            Assert.Empty(log);
            Assert.Equal(2, PopupModule.Invocations["detach"].Count);
        }

        [Fact(DisplayName = "B-POPUP-150 A disposed child leaves its parent's open-child list")]
        public async Task DisposedChild_Unregistered()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>(p => p.Add(x => x.ParentContent, PopupContentMode.KeepMounted));
            await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.First.DisposeAsync().AsTask());
            cut.Instance.Log.Clear();
            await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());
            Assert.Equal(Seq("parent:Closing:Programmatic", "parent:Closed:Programmatic"), cut.Instance.Log);
        }

        // B-POPUP-151..152: no duplicated callbacks.

        [Fact(DisplayName = "B-POPUP-151 Two dismissal requests in a row raise one Closing and one Closed")]
        public async Task DuplicateDismiss_Once()
        {
            TaskCompletionSource gate = new();
            _closingGate = gate.Task;
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.CloseOnEscape, true)
                .Add(x => x.DismissOnOutsideClick, true));
            PopupInterop callbacks = Callbacks();
            Task first = cut.InvokeAsync(() => callbacks.OnDismissRequested("Escape"));
            Task second = cut.InvokeAsync(() => callbacks.OnDismissRequested("OutsideClick"));
            gate.SetResult();
            await Task.WhenAll(first, second);
            Assert.Equal(Seq("Closing:Escape", "Closed:Escape"), _log);
        }

        [Fact(DisplayName = "B-POPUP-152 A repeated open attaches once; a consumer composes the stack without layer code")]
        public async Task RepeatedOpen_AttachesOnce()
        {
            IRenderedComponent<SfPopup> cut = Open();
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            cut.Render(p => p.Add(x => x.CssClass, "again"));
            Assert.Single(PopupModule.Invocations["attach"]);
            Assert.Contains("\"zIndex\":1000", (string)PopupModule.Invocations["position"][^1].Arguments[2]!, StringComparison.Ordinal);

            IRenderedComponent<PopupTestConsumer> consumer = Render<PopupTestConsumer>(p => p.Add(x => x.Expanded, true));
            Assert.Equal(2, PopupModule.Invocations["attach"].Count);
            Assert.DoesNotContain("z-index", consumer.Markup, StringComparison.OrdinalIgnoreCase);
        }

        [Fact(DisplayName = "B-POPUP-152 A consumer gets host routing, shared collision, topmost dismissal and cleanup from SfPopup alone")]
        public async Task Consumer_ReusesInfrastructure()
        {
            bool? requested = null;
            IRenderedComponent<SfPopupHost> host = Render<SfPopupHost>(p => p.Add(x => x.Id, "consumer-host"));
            IRenderedComponent<PopupTestConsumer> consumer = Render<PopupTestConsumer>(p => p
                .Add(x => x.Expanded, true)
                .Add(x => x.ExpandedChanged, v => requested = v)
                .Add(x => x.RenderMode, PopupRenderMode.Host)
                .Add(x => x.HostId, "consumer-host"));

            Assert.Single(host.FindAll("#consumer-popup"));
            Assert.Empty(consumer.FindAll("#consumer-popup"));
            string request = (string)PopupModule.Invocations["position"][^1].Arguments[2]!;
            Assert.Contains("\"collision\":\"FlipFit\"", request, StringComparison.Ordinal);
            Assert.Contains("\"closeOnEscape\":true", request, StringComparison.Ordinal);

            await consumer.InvokeAsync(() => ((DotNetObjectReference<PopupInterop>)PopupModule.Invocations["attach"][^1].Arguments[2]!).Value.OnDismissRequested("Escape"));
            Assert.False(requested);

            consumer.Render(p => p.Add(x => x.Expanded, false));
            Assert.Single(PopupModule.Invocations["detach"]);
            Assert.Empty(host.FindAll("#consumer-popup"));
        }

        [Fact(DisplayName = "B-POPUP-129 A consumer keyboard trigger opens through the request pipeline and base focus handling runs")]
        public async Task ConsumerKeyboardTrigger_UsesPipeline()
        {
            List<bool> requested = [];
            IRenderedComponent<PopupTestConsumer> consumer = Render<PopupTestConsumer>(p => p
                .Add(x => x.ExpandedChanged, v => requested.Add(v)));

            // A native button turns Enter and Space into click.
            await consumer.Find("#consumer-trigger").ClickAsync(new());
            Assert.Equal(Seq("True"), requested.ConvertAll(v => v.ToString()));
            consumer.Render(p => p.Add(x => x.Expanded, true));

            await consumer.InvokeAsync(() => ((DotNetObjectReference<PopupInterop>)PopupModule.Invocations["attach"][^1].Arguments[2]!).Value.OnDismissRequested("Escape"));
            Assert.Equal(Seq("True", "False"), requested.ConvertAll(v => v.ToString()));
            Assert.Contains(PopupModule.Invocations, i => i.Identifier == "beginOpen");
            Assert.Contains(PopupModule.Invocations, i => i.Identifier == "focusInitial");
        }

        [Fact(DisplayName = "B-POPUP-152 One hundred open and close cycles of a nested pair leave no engine entry or child behind")]
        public async Task HundredCycles_LeaveNothing()
        {
            IRenderedComponent<PopupNestedFixture> cut = Render<PopupNestedFixture>();
            for (int i = 0; i < 100; i++)
            {
                await cut.InvokeAsync(() => cut.Instance.Parent.ShowAsync().AsTask());
                await cut.InvokeAsync(() => cut.Instance.First.ShowAsync().AsTask());
                await cut.InvokeAsync(() => cut.Instance.Parent.HideAsync().AsTask());
            }

            Assert.False(cut.Instance.FirstVisible);
            Assert.Equal(PopupModule.Invocations["attach"].Count, PopupModule.Invocations["detach"].Count);
            Assert.Equal(100, cut.Instance.Log.Count(e => e == "first:Closed:ParentClosed"));
        }

        // B-POPUP-ZI: the public minimum stacking level is sent in the position request (Spec R1, R2.1, R4).

        private int CallCount(string identifier)
        {
            return PopupModule.Invocations[identifier].Count();
        }

        [Fact(DisplayName = "B-POPUP-ZI-1 The default request carries zIndex 1000")]
        public void ZIndex_DefaultRequest()
        {
            Open();
            Assert.Equal(1000, LastRequest().GetProperty("zIndex").GetInt32());
        }

        [Fact(DisplayName = "B-POPUP-ZI-2 A custom ZIndex is sent as zIndex in the position request")]
        public void ZIndex_CustomRequest()
        {
            Open(p => p.Add(x => x.ZIndex, 2000));
            Assert.Equal(2000, LastRequest().GetProperty("zIndex").GetInt32());
        }

        [Fact(DisplayName = "B-POPUP-ZI-3 A ZIndex change while open sends one more position request, with no attach, detach, animate or lifecycle event")]
        public void ZIndex_LiveChange()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.Opened, e => _log.Add("Opened"))
                .Add(x => x.Closed, e => _log.Add("Closed"))
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
            int positions = CallCount("position");
            int attaches = CallCount("attach");
            int animates = CallCount("animate");
            int logged = _log.Count;

            cut.Render(p => p.Add(x => x.ZIndex, 2000));

            Assert.Equal(positions + 1, CallCount("position"));
            Assert.Equal(2000, LastRequest().GetProperty("zIndex").GetInt32());
            Assert.Equal(attaches, CallCount("attach"));
            Assert.Equal(0, CallCount("detach"));
            Assert.Equal(animates, CallCount("animate"));
            Assert.Equal(logged, _log.Count);
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-ZI-5 Disposing an open popup with a ZIndex calls detach, which releases its coordinator entry")]
        public async Task ZIndex_DisposeReleasesEntry()
        {
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.ZIndex, 2000));
            int detaches = CallCount("detach");

            await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

            Assert.Equal(detaches + 1, CallCount("detach"));
        }

        [Fact(DisplayName = "B-POPUP-ZI-6 A host-rendered popup sends its ZIndex and renders in the host")]
        public void ZIndex_HostRenderedSendsRequest()
        {
            IRenderedComponent<SfPopupHost> host = Render<SfPopupHost>(p => p.Add(x => x.Id, "zi-host"));
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.Id, "zi-host-popup")
                .Add(x => x.ZIndex, 2000)
                .Add(x => x.RenderMode, PopupRenderMode.Host)
                .Add(x => x.HostId, "zi-host"));

            Assert.Single(host.FindAll("#zi-host-popup"));
            Assert.Empty(cut.FindAll("#zi-host-popup"));
            Assert.Equal(2000, LastRequest().GetProperty("zIndex").GetInt32());
        }

        [Fact(DisplayName = "B-POPUP-ZI-4 Static SSR renders with ZIndex and calls no JavaScript")]
        public async Task ZIndex_StaticCallsNoJs()
        {
            string html = await StaticHtmlRenderer.RenderAsync<SfPopup>(new Dictionary<string, object?>
            {
                [nameof(SfPopup.Visible)] = true,
                [nameof(SfPopup.ZIndex)] = 2000,
                [nameof(SfPopup.ChildContent)] = (RenderFragment)(builder => builder.AddContent(0, "Body")),
            });
            Assert.Contains("e-popup-static", html, StringComparison.Ordinal);
            Assert.Equal(0, CallCount("position"));
            Assert.Equal(0, CallCount("attach"));
        }
    }
}
