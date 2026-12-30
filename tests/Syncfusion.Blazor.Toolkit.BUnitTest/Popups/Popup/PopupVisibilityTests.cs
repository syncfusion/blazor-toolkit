using Bunit;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    public class PopupVisibilityTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private IRenderedComponent<PopupBindingHost> Host(bool controlled, bool visible = false, Action<ComponentParameterCollectionBuilder<PopupBindingHost>>? configure = null)
        {
            return Render<PopupBindingHost>(p =>
            {
                p.Add(x => x.Controlled, controlled).Add(x => x.Visible, visible);
                configure?.Invoke(p);
            });
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        private static bool IsOpen(IRenderedComponent<PopupBindingHost> cut)
        {
            return cut.FindAll(Root).Count == 1;
        }

        // B-POPUP-001..008: initial state, controlled and uncontrolled open and close.

        [Fact(DisplayName = "B-POPUP-001 Initial Visible=false renders no surface and raises nothing")]
        public void Initial_Closed()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false);
            Assert.False(IsOpen(cut));
            Assert.Empty(cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-002 Initial Visible=true renders the surface and raises Opened once, without Opening")]
        public void Initial_Open()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, visible: true);
            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opened"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-003 Uncontrolled ShowAsync opens with local state")]
        public async Task Uncontrolled_Show()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false);
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opening", "Opened"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-004 Uncontrolled HideAsync closes and reports its reason")]
        public async Task Uncontrolled_Hide()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false, visible: true);
            cut.Instance.Log.Clear();
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync(PopupCloseReason.OutsideClick).AsTask());
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq("Closing:OutsideClick", "Closed:OutsideClick"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-005 Controlled ShowAsync asks the parent and commits after the parent applies the value")]
        public async Task Controlled_Show()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true);
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opening", "VisibleChanged:True", "Opened"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-006 Controlled request the parent does not apply stays closed and can be asked again")]
        public async Task Controlled_NotApplied()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p.Add(x => x.ApplyRequests, false));
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq("Opening", "VisibleChanged:True"), cut.Instance.Log);

            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Assert.Equal(Seq("Opening", "VisibleChanged:True", "Opening", "VisibleChanged:True"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-007 ToggleAsync opens, then closes with Programmatic")]
        public async Task Toggle()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true);
            await cut.InvokeAsync(() => cut.Instance.Popup.ToggleAsync().AsTask());
            Assert.True(IsOpen(cut));
            await cut.InvokeAsync(() => cut.Instance.Popup.ToggleAsync().AsTask());
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq(
                "Opening", "VisibleChanged:True", "Opened",
                "Closing:Programmatic", "VisibleChanged:False", "Closed:Programmatic"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-008 A parent Visible change opens and closes without pre-events")]
        public void ParentChange()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true);
            cut.Render(p => p.Add(x => x.Visible, true));
            Assert.True(IsOpen(cut));
            cut.Render(p => p.Add(x => x.Visible, false));
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq("Opened", "Closed:Programmatic"), cut.Instance.Log);
        }

        // B-POPUP-009..014: before-event ordering, cancellation and after-event timing.

        [Fact(DisplayName = "B-POPUP-009 Opening comes before VisibleChanged, Opened after the surface is rendered")]
        public async Task Order_Open()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true);
            Task request = cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            await request;
            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opening", "VisibleChanged:True", "Opened"), cut.Instance.Log);
            Assert.Equal(1, cut.Instance.Log.Count(e => e == "Opened"));
        }

        [Fact(DisplayName = "B-POPUP-010 Opening with Cancel=true keeps the popup closed and skips VisibleChanged")]
        public async Task Cancel_Opening()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p.Add(x => x.CancelOpening, true));
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq("Opening"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-011 Closing with Cancel=true keeps the popup open and skips VisibleChanged")]
        public async Task Cancel_Closing()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, visible: true, configure: p => p.Add(x => x.CancelClosing, true));
            cut.Instance.Log.Clear();
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync(PopupCloseReason.Escape).AsTask());
            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Closing:Escape"), cut.Instance.Log);
        }

        [Theory(DisplayName = "B-POPUP-012 Every close reason reaches Closing and Closed unchanged")]
        [InlineData(PopupCloseReason.Programmatic)]
        [InlineData(PopupCloseReason.Escape)]
        [InlineData(PopupCloseReason.OutsideClick)]
        [InlineData(PopupCloseReason.BackdropClick)]
        [InlineData(PopupCloseReason.ParentClosed)]
        [InlineData(PopupCloseReason.Navigation)]
        public async Task CloseReasons(PopupCloseReason reason)
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, visible: true);
            cut.Instance.Log.Clear();
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync(reason).AsTask());
            Assert.Equal(Seq("Closing:" + reason, "VisibleChanged:False", "Closed:" + reason), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-013 An exception from Opening reaches the caller and leaves the state unchanged")]
        public async Task HandlerThrows()
        {
            InvalidOperationException error = new("handler failed");
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p.Add(x => x.OpeningException, error));
            InvalidOperationException thrown = await Assert.ThrowsAsync<InvalidOperationException>(
                () => cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask()));
            Assert.Same(error, thrown);
            Assert.False(IsOpen(cut));
            Assert.Equal(Seq("Opening"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-014 A token cancelled on entry cancels the ValueTask and raises nothing")]
        public async Task TokenCancelledOnEntry()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true);
            using CancellationTokenSource source = new();
            await source.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync(source.Token).AsTask()));
            Assert.False(IsOpen(cut));
            Assert.Empty(cut.Instance.Log);
        }

        // B-POPUP-015..020: equal-state no-op, external controlled change and rapid transitions.

        [Fact(DisplayName = "B-POPUP-015 Equal-state requests are no-ops")]
        public async Task EqualState_NoOp()
        {
            IRenderedComponent<PopupBindingHost> closed = Host(controlled: true);
            await closed.InvokeAsync(() => closed.Instance.Popup.HideAsync().AsTask());
            Assert.Empty(closed.Instance.Log);

            IRenderedComponent<PopupBindingHost> open = Host(controlled: true, visible: true);
            open.Instance.Log.Clear();
            await open.InvokeAsync(() => open.Instance.Popup.ShowAsync().AsTask());
            Assert.Empty(open.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-016 A parent re-render with an unchanged Visible does not acknowledge a pending request")]
        public async Task UnchangedParent_DoesNotAcknowledge()
        {
            TaskCompletionSource gate = new();
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p
                .Add(x => x.ApplyRequests, false)
                .Add(x => x.VisibleChangedGate, gate.Task));

            Task request = cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            cut.Render(p => p.Add(x => x.Revision, "re-rendered"));
            Assert.False(IsOpen(cut));

            gate.SetResult();
            await request;
            Assert.False(IsOpen(cut));
            Assert.DoesNotContain("Opened", cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-017 A parent change that matches a pending request commits it once")]
        public async Task MatchingParent_CommitsOnce()
        {
            TaskCompletionSource gate = new();
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p
                .Add(x => x.ApplyRequests, false)
                .Add(x => x.VisibleChangedGate, gate.Task));

            Task request = cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            cut.Render(p => p.Add(x => x.Visible, true));
            gate.SetResult();
            await request;

            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opening", "VisibleChanged:True", "Opened"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-018 Repeated requests for the pending target are coalesced")]
        public async Task Repeated_Coalesced()
        {
            TaskCompletionSource gate = new();
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: true, configure: p => p.Add(x => x.VisibleChangedGate, gate.Task));

            Task first = cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Task second = cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            Task third = cut.InvokeAsync(() => cut.Instance.Popup.ToggleAsync().AsTask());
            gate.SetResult();
            await Task.WhenAll(first, second);

            Assert.Equal(1, cut.Instance.Log.Count(e => e == "VisibleChanged:True"));
            Assert.Equal(1, cut.Instance.Log.Count(e => e == "Opening"));
            await third;
        }

        [Fact(DisplayName = "B-POPUP-019 Rapid show, hide, show settles open with deterministic event order")]
        public async Task Rapid_Transitions()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false);
            await cut.InvokeAsync(async () =>
            {
                await cut.Instance.Popup.ShowAsync();
                await cut.Instance.Popup.HideAsync();
                await cut.Instance.Popup.ShowAsync();
            });

            Assert.True(IsOpen(cut));
            Assert.Equal(Seq("Opening", "Opened", "Closing:Programmatic", "Closed:Programmatic", "Opening", "Opened"), cut.Instance.Log);
        }

        [Fact(DisplayName = "B-POPUP-019 A reopen while the close's engine detach is in flight is attached and placed by its own pass")]
        public async Task Reopen_DuringDetach_Repositions()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false);
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());
            int positions = PopupModule.Invocations["position"].Count;
            int attaches = PopupModule.Invocations["attach"].Count;

            // The close's detach does not return yet; the reopen commits while it is in flight.
            JSRuntimeInvocationHandler detach = PopupModule.SetupVoid("detach");
            await cut.InvokeAsync(() => cut.Instance.Popup.HideAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.Popup.ShowAsync().AsTask());

            // The mock answers position at once, so the reopen's own pass has already run; before the fix it was skipped
            // and the new surface showed unplaced.
            detach.SetVoidResult();
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(attaches + 1, PopupModule.Invocations["attach"].Count);
                Assert.Equal(positions + 1, PopupModule.Invocations["position"].Count);
                Assert.DoesNotContain("e-popup-positioning", cut.Find(Root).ClassList);
            });
        }

        [Fact(DisplayName = "B-POPUP-020 Methods after disposal throw ObjectDisposedException")]
        public async Task AfterDispose_Throws()
        {
            IRenderedComponent<PopupBindingHost> cut = Host(controlled: false);
            SfPopup popup = cut.Instance.Popup;
            await DisposeComponentsAsync();

            await Assert.ThrowsAsync<ObjectDisposedException>(() => popup.ShowAsync().AsTask());
            await Assert.ThrowsAsync<ObjectDisposedException>(() => popup.HideAsync().AsTask());
            await Assert.ThrowsAsync<ObjectDisposedException>(() => popup.ToggleAsync().AsTask());
            await Assert.ThrowsAsync<ObjectDisposedException>(() => popup.UpdatePositionAsync().AsTask());
        }
    }
}
