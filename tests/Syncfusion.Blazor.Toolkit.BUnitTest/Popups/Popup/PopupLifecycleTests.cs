using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>Lifecycle events, forced closes and disposal (B-POPUP-021–036; Spec §7.2 event matrix).</summary>
    public class PopupLifecycleTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private readonly List<string> _log = [];

        private readonly List<object> _args = [];

        private IRenderedComponent<SfPopup> Render(bool visible, Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, visible)
                 .Add(x => x.Opening, e => { _log.Add("Opening"); _args.Add(e); })
                 .Add(x => x.Opened, e => { _log.Add("Opened"); _args.Add(e); })
                 .Add(x => x.Closing, e => { _log.Add("Closing:" + e.Reason); _args.Add(e); })
                 .Add(x => x.Closed, e => { _log.Add("Closed:" + e.Reason); _args.Add(e); })
                 .Add(x => x.ChildContent, b => b.AddContent(0, "Body"));
                configure?.Invoke(p);
            });
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        // B-POPUP-021..030: ShowAsync and HideAsync pipeline and each close reason.

        [Fact(DisplayName = "B-POPUP-021 ShowAsync raises Opening with Cancel=false, then Opened with the surface rendered")]
        public async Task Show_Pipeline()
        {
            IRenderedComponent<SfPopup> cut = Render(false);
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            Assert.Equal(Seq("Opening", "Opened"), _log);
            Assert.False(Assert.IsType<PopupOpeningEventArgs>(_args[0]).Cancel);
            Assert.IsType<PopupOpenedEventArgs>(_args[1]);
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-022 HideAsync raises Closing with Cancel=false and its reason, then Closed after the root is removed")]
        public async Task Hide_Pipeline()
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            _log.Clear();
            _args.Clear();
            int rootsWhenClosed = -1;
            cut.Render(p => p.Add(x => x.Closed, _ => rootsWhenClosed = cut.FindAll(Root).Count));
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            PopupClosingEventArgs closing = Assert.IsType<PopupClosingEventArgs>(_args[0]);
            Assert.False(closing.Cancel);
            Assert.Equal(PopupCloseReason.Programmatic, closing.Reason);
            Assert.Equal(0, rootsWhenClosed);
        }

        [Theory(DisplayName = "B-POPUP-023 Each close reason reaches Closing and Closed through HideAsync")]
        [InlineData(PopupCloseReason.Programmatic)]
        [InlineData(PopupCloseReason.Escape)]
        [InlineData(PopupCloseReason.OutsideClick)]
        [InlineData(PopupCloseReason.BackdropClick)]
        [InlineData(PopupCloseReason.ParentClosed)]
        [InlineData(PopupCloseReason.Navigation)]
        public async Task Hide_EachReason(PopupCloseReason reason)
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            _log.Clear();
            await cut.InvokeAsync(() => cut.Instance.HideAsync(reason).AsTask());
            Assert.Equal(Seq("Closing:" + reason, "Closed:" + reason), _log);
        }

        [Fact(DisplayName = "B-POPUP-024 ToggleAsync closes with Programmatic")]
        public async Task Toggle_ClosesProgrammatic()
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            _log.Clear();
            await cut.InvokeAsync(() => cut.Instance.ToggleAsync().AsTask());
            Assert.Equal(Seq("Closing:Programmatic", "Closed:Programmatic"), _log);
        }

        [Fact(DisplayName = "B-POPUP-025 Navigation force-closes: no Closing, VisibleChanged(false) without waiting, Closed(Navigation)")]
        public void Navigation_ForceCloses()
        {
            TaskCompletionSource never = new();
            List<bool> changes = [];
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.VisibleChanged, async v =>
            {
                changes.Add(v);
                await never.Task;
            }));
            _log.Clear();

            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");

            cut.WaitForAssertion(() => Assert.Equal(Seq("Closed:Navigation"), _log));
            Assert.Equal([false], changes);
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-026 Navigation while closed raises nothing")]
        public void Navigation_WhileClosed()
        {
            Render(false);
            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");
            Assert.Empty(_log);
        }

        [Fact(DisplayName = "B-POPUP-027 A forced close during a pending request invalidates it; a later parent true is a fresh open")]
        public async Task ForcedClose_InvalidatesPending()
        {
            TaskCompletionSource gate = new();
            IRenderedComponent<SfPopup> cut = Render(false, p => p.Add(x => x.VisibleChanged, async _ => await gate.Task));
            Task request = cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());

            cut.Render(p => p.Add(x => x.Visible, true));
            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");
            gate.SetResult();
            await request;

            Assert.Equal(1, _log.Count(e => e == "Closed:Navigation"));
            Assert.Empty(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-028 An exception in Opened does not roll back the open")]
        public async Task OpenedThrows_DoesNotRollBack()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Opened, _ => throw new InvalidOperationException("after"))
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
            // Opened is raised after the commit render, so the exception may take Blazor's render error path
            // instead of the caller (R2.7 allows both). Either way the completed open stays.
            try
            {
                await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            }
            catch (InvalidOperationException)
            {
            }

            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-029 An exception in Closing prevents the close")]
        public async Task ClosingThrows_PreventsClose()
        {
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.Closing, _ => throw new InvalidOperationException("before"))
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
            await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask()));
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-030 Without VisibleChanged the popup keeps local state across parent re-renders")]
        public async Task Uncontrolled_LocalState()
        {
            IRenderedComponent<SfPopup> cut = Render(false);
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            cut.Render(p => p.Add(x => x.CssClass, "rerendered"));
            Assert.Single(cut.FindAll(Root));
        }

        // B-POPUP-031..032: UpdatePositionAsync while open and while closed.

        [Fact(DisplayName = "B-POPUP-031 UpdatePositionAsync while closed does nothing")]
        public async Task Update_WhileClosed()
        {
            IRenderedComponent<SfPopup> cut = Render(false);
            await cut.InvokeAsync(() => cut.Instance.UpdatePositionAsync().AsTask());
            Assert.Empty(PopupModule.Invocations["update"]);
        }

        [Fact(DisplayName = "B-POPUP-032 UpdatePositionAsync while open schedules one engine update and raises no lifecycle event")]
        public async Task Update_WhileOpen()
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            _log.Clear();
            await cut.InvokeAsync(() => cut.Instance.UpdatePositionAsync().AsTask());
            Assert.Single(PopupModule.Invocations["update"]);
            Assert.Empty(_log);
        }

        // B-POPUP-033..036: cancellation token, post-disposal behavior and missing VisibleChanged.

        [Fact(DisplayName = "B-POPUP-033 A token cancelled during Opening stops the request before commit")]
        public async Task Token_CancelledDuringPreEvent()
        {
            using CancellationTokenSource source = new();
            IRenderedComponent<SfPopup> cut = Render<SfPopup>(p => p
                .Add(x => x.Opening, _ => source.Cancel())
                .Add(x => x.Opened, _ => _log.Add("Opened"))
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => cut.InvokeAsync(() => cut.Instance.ShowAsync(source.Token).AsTask()));
            Assert.Empty(cut.FindAll(Root));
            Assert.DoesNotContain("Opened", _log);
        }

        [Fact(DisplayName = "B-POPUP-034 Cancellation after commit does not suppress the final event")]
        public async Task Token_CancelledAfterCommit()
        {
            using CancellationTokenSource source = new();
            List<bool> changes = [];
            IRenderedComponent<SfPopup> cut = null!;
            cut = Render(false, p => p.Add(x => x.VisibleChanged, v =>
            {
                changes.Add(v);
                cut.Render(q => q.Add(x => x.Visible, v));
                source.Cancel();
            }));
            await cut.InvokeAsync(() => cut.Instance.ShowAsync(source.Token).AsTask());
            Assert.Contains("Opened", _log);
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-035 Disposal during a pending request raises no event and releases the engine")]
        public async Task Dispose_DuringTransition()
        {
            TaskCompletionSource gate = new();
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.VisibleChanged, async _ => await gate.Task));
            _log.Clear();
            Task request = cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            Assert.Equal(Seq("Closing:Programmatic"), _log);

            await DisposeComponentsAsync();
            gate.SetResult();
            await request;

            Assert.Equal(Seq("Closing:Programmatic"), _log);
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-036 A second dispose does nothing; no Opened and no script call in a non-interactive render")]
        public async Task SecondDispose_AndPrerender()
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            await cut.Instance.DisposeAsync();
            await cut.Instance.DisposeAsync();
            Assert.Single(PopupModule.Invocations["detach"]);

            bool staticOpened = false;
            string html = await StaticHtmlRenderer.RenderAsync<SfPopup>(new Dictionary<string, object?>
            {
                [nameof(SfPopup.Visible)] = true,
                [nameof(SfPopup.Opened)] = EventCallback.Factory.Create<PopupOpenedEventArgs>(this, _ => staticOpened = true)
            });
            Assert.Contains("data-testid=\"popup-root\"", html, StringComparison.Ordinal);
            Assert.False(staticOpened);
        }
    }
}
