using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Show and hide motion (B-POPUP-153–166; Spec §10). popup.js runs the transition, applies reduced motion and
    /// bounds the wait at <c>Delay + Duration + 50 ms</c>; these tests cover the component side of that contract:
    /// when <c>animate</c> is called, with which settings, and how events and the surface wait for it.
    /// </summary>
    public class PopupAnimationTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private readonly List<string> _log = [];

        private readonly PopupTestLogger _logger = new();

        public PopupAnimationTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private static PopupAnimationSettings Motion(PopupAnimationEffect effect, int duration = 150, int delay = 0)
        {
            return new PopupAnimationSettings { Effect = effect, Duration = duration, Delay = delay };
        }

        private IRenderedComponent<SfPopup> Render(bool visible, Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, visible)
                 .Add(x => x.Opening, e => _log.Add("Opening"))
                 .Add(x => x.Opened, e => _log.Add("Opened"))
                 .Add(x => x.Closing, e => _log.Add("Closing:" + e.Reason))
                 .Add(x => x.Closed, e => _log.Add("Closed:" + e.Reason))
                 .Add(x => x.ChildContent, b => b.AddContent(0, "Body"));
                configure?.Invoke(p);
            });
        }

        private List<JSRuntimeInvocation> Animations(string phase)
        {
            return PopupModule.Invocations.Where(i => i.Identifier == "animate" && (string?)i.Arguments[1] == phase).ToList();
        }

        private static JsonElement Settings(JSRuntimeInvocation invocation)
        {
            return JsonDocument.Parse((string)invocation.Arguments[2]!).RootElement;
        }

        private static string[] Seq(params string[] items)
        {
            return items;
        }

        private sealed class PendingInProcessModule : IJSInProcessObjectReference
        {
            private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public TaskCompletionSource AsyncInvocationStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public bool SynchronousVoidInvocationUsed { get; private set; }

            public void Complete() => _completion.SetResult();

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;

            public TValue Invoke<TValue>(string identifier, params object?[]? args)
            {
                SynchronousVoidInvocationUsed = true;
                return default!;
            }

            public void InvokeVoid(string identifier, params object?[]? args) => SynchronousVoidInvocationUsed = true;

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                InvokeAsync<TValue>(identifier, CancellationToken.None, args);

            public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            {
                AsyncInvocationStarted.TrySetResult();
                await _completion.Task.WaitAsync(cancellationToken);
                return default!;
            }
        }

        [Fact(DisplayName = "B-POPUP-153 A show effect runs after the first position, and Opened waits for it")]
        public async Task ShowEffect_OpenedWaits()
        {
            JSRuntimeInvocationHandler show = PopupModule.SetupVoid("animate", i => (string?)i.Arguments[1] == "show");
            IRenderedComponent<SfPopup> cut = Render(false, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade)));

            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            JSRuntimeInvocation call = Assert.Single(Animations("show"));
            Assert.Equal("Fade", Settings(call).GetProperty("effect").GetString());
            Assert.True(PopupModule.Invocations.ToList().FindIndex(i => i.Identifier == "position")
                < PopupModule.Invocations.ToList().FindIndex(i => i.Identifier == "animate"));
            Assert.Equal(Seq("Opening"), _log);

            show.SetVoidResult();
            cut.WaitForAssertion(() => Assert.Equal(Seq("Opening", "Opened"), _log));
        }

        [Fact(DisplayName = "B-POPUP-154 A hide effect keeps the surface shown until it ends, then removes it and raises Closed")]
        public async Task HideEffect_SurfaceWaits()
        {
            JSRuntimeInvocationHandler hide = PopupModule.SetupVoid("animate", i => (string?)i.Arguments[1] == "hide");
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.SlideLeft)));
            _log.Clear();

            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            Assert.Equal("SlideLeft", Settings(Assert.Single(Animations("hide"))).GetProperty("effect").GetString());
            Assert.Single(cut.FindAll(Root));
            Assert.False(cut.Find(Root).HasAttribute("hidden"));
            Assert.Empty(PopupModule.Invocations["detach"]);
            Assert.Equal(Seq("Closing:Programmatic"), _log);

            hide.SetVoidResult();
            cut.WaitForAssertion(() => Assert.Equal(Seq("Closing:Programmatic", "Closed:Programmatic"), _log));
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-167 WebAssembly hide waits for the asynchronous animation Promise")]
        public async Task HideEffect_AwaitsInProcessModulePromise()
        {
            PendingInProcessModule module = new();
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));
            cut.Instance._popupInProcessModule = module;
            _log.Clear();

            cut.Render(p => p.Add(x => x.Visible, false));
            await module.AsyncInvocationStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

            Assert.False(module.SynchronousVoidInvocationUsed);
            Assert.Single(cut.FindAll(Root));
            Assert.False(cut.Find(Root).HasAttribute("hidden"));
            Assert.DoesNotContain(_log, e => e.StartsWith("Closed", StringComparison.Ordinal));

            module.Complete();
            cut.WaitForAssertion(() =>
            {
                Assert.Empty(cut.FindAll(Root));
                Assert.Equal(Seq("Closed:Programmatic"), _log);
            });
        }

        [Fact(DisplayName = "B-POPUP-155 A show effect with hide None animates only the show")]
        public async Task ShowOnly()
        {
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Scale)));
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());

            Assert.Single(Animations("show"));
            Assert.Empty(Animations("hide"));
            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(Seq("Opened", "Closing:Programmatic", "Closed:Programmatic"), _log);
        }

        [Fact(DisplayName = "B-POPUP-156 A hide effect with show None animates only the hide")]
        public async Task HideOnly()
        {
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.FadeScale)));
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());

            Assert.Empty(Animations("show"));
            Assert.Equal("FadeScale", Settings(Assert.Single(Animations("hide"))).GetProperty("effect").GetString());
        }

        [Theory(DisplayName = "B-POPUP-157 Every effect reaches popup.js by name, for show and for hide")]
        [InlineData(PopupAnimationEffect.Fade)]
        [InlineData(PopupAnimationEffect.Scale)]
        [InlineData(PopupAnimationEffect.FadeScale)]
        [InlineData(PopupAnimationEffect.SlideTop)]
        [InlineData(PopupAnimationEffect.SlideBottom)]
        [InlineData(PopupAnimationEffect.SlideLeft)]
        [InlineData(PopupAnimationEffect.SlideRight)]
        public async Task EveryEffect(PopupAnimationEffect effect)
        {
            IRenderedComponent<SfPopup> cut = Render(true, p => p
                .Add(x => x.ShowAnimation, Motion(effect))
                .Add(x => x.HideAnimation, Motion(effect)));
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());

            Assert.Equal(effect.ToString(), Settings(Assert.Single(Animations("show"))).GetProperty("effect").GetString());
            Assert.Equal(effect.ToString(), Settings(Assert.Single(Animations("hide"))).GetProperty("effect").GetString());
        }

        [Fact(DisplayName = "B-POPUP-158 Reopening during the hide motion keeps the popup open and raises no Closed")]
        public async Task ReopenDuringHide()
        {
            JSRuntimeInvocationHandler hide = PopupModule.SetupVoid("animate", i => (string?)i.Arguments[1] == "hide");
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));
            _log.Clear();

            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            hide.SetVoidResult();

            cut.WaitForAssertion(() => Assert.Contains("Opened", _log));
            Assert.DoesNotContain(_log, e => e.StartsWith("Closed", StringComparison.Ordinal));
            Assert.False(cut.Find(Root).HasAttribute("hidden"));
        }

        [Fact(DisplayName = "B-POPUP-159 A forced close skips the hide motion")]
        public void ForcedClose_NoMotion()
        {
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));
            Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");

            cut.WaitForAssertion(() => Assert.Contains("Closed:Navigation", _log));
            Assert.Empty(Animations("hide"));
            Assert.Empty(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-160 Duration and delay reach popup.js as given")]
        public void DurationAndDelay()
        {
            Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, 200, 50)));

            JsonElement settings = Settings(Assert.Single(Animations("show")));
            Assert.Equal(200, settings.GetProperty("duration").GetInt32());
            Assert.Equal(50, settings.GetProperty("delay").GetInt32());
        }

        [Fact(DisplayName = "B-POPUP-161 An effect with zero duration and delay runs no motion; a delay alone still waits")]
        public void ZeroTime()
        {
            Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, 0, 0)));
            Assert.Empty(Animations("show"));
            Assert.Equal(Seq("Opened"), _log);

            Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, 0, 100)));
            Assert.Single(Animations("show"));
        }

        [Fact(DisplayName = "B-POPUP-162 The defaults are None, 0 ms, 0 ms and run no motion")]
        public async Task Defaults()
        {
            IRenderedComponent<SfPopup> cut = Render(true);
            Assert.Equal(Motion(PopupAnimationEffect.None, 0, 0), cut.Instance.ShowAnimation);
            Assert.Equal(Motion(PopupAnimationEffect.None, 0, 0), cut.Instance.HideAnimation);

            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            Assert.DoesNotContain(PopupModule.Invocations, i => i.Identifier == "animate");
        }

        [Fact(DisplayName = "B-POPUP-163 GlobalAnimationMode.Disable is treated like reduced motion: no motion, events in order")]
        public async Task GlobalDisable()
        {
            Services.AddScoped(_ => new SyncfusionBlazorToolkitService(Options.Create(new GlobalOptions { Animation = GlobalAnimationMode.Disable })));
            IRenderedComponent<SfPopup> cut = Render(false, p => p
                .Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade))
                .Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));

            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            Assert.DoesNotContain(PopupModule.Invocations, i => i.Identifier == "animate");
            Assert.Equal(Seq("Opening", "Opened", "Closing:Programmatic", "Closed:Programmatic"), _log);
        }

        [Fact(DisplayName = "B-POPUP-164 A negative duration or delay is sent as zero and logged with 7105")]
        public void NegativeNormalized()
        {
            Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, -10, -5)));

            Assert.Empty(Animations("show"));
            Assert.Single(_logger.Entries, e => e.EventId == 7105);

            Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, 100, -5)));
            JsonElement settings = Settings(Assert.Single(Animations("show")));
            Assert.Equal(100, settings.GetProperty("duration").GetInt32());
            Assert.Equal(0, settings.GetProperty("delay").GetInt32());
        }

        [Fact(DisplayName = "B-POPUP-165 A failed or missing transition does not block the close")]
        public async Task FailedMotion_DoesNotBlock()
        {
            PopupModule.SetupVoid("animate", _ => true).SetException(new JSException("no transitionend"));
            IRenderedComponent<SfPopup> cut = Render(true, p => p
                .Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade))
                .Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));
            cut.WaitForAssertion(() => Assert.Equal(Seq("Opened"), _log));

            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());
            cut.WaitForAssertion(() => Assert.Equal(Seq("Opened", "Closing:Programmatic", "Closed:Programmatic"), _log));
            Assert.Empty(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-166 With zero motion the events keep their order and the root leaves before Closed")]
        public async Task ZeroMotion_Order()
        {
            IRenderedComponent<SfPopup> cut = Render(false);
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());
            await cut.InvokeAsync(() => cut.Instance.HideAsync().AsTask());

            Assert.Equal(Seq("Opening", "Opened", "Closing:Programmatic", "Closed:Programmatic"), _log);
            Assert.Empty(cut.FindAll(Root));
            Assert.DoesNotContain(PopupModule.Invocations, i => i.Identifier == "animate");
        }

        [Fact(DisplayName = "B-POPUP-206 The pass before the reveal carries the show motion, so no frame shows the surface at rest first")]
        public async Task FirstPass_CarriesShowMotion()
        {
            IRenderedComponent<SfPopup> cut = Render(false, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade, 300, 2000)));
            await cut.InvokeAsync(() => cut.Instance.ShowAsync().AsTask());

            string? motion = (string?)PopupModule.Invocations["position"].First().Arguments[3];
            Assert.Equal((string?)Assert.Single(Animations("show")).Arguments[2], motion);

            // A later pass moves a surface that is already shown; it must not hide it again.
            cut.Render(p => p.Add(x => x.OffsetX, 12));
            Assert.Equal(2, PopupModule.Invocations["position"].Count);
            Assert.Null(PopupModule.Invocations["position"][1].Arguments[3]);
        }

        [Fact(DisplayName = "B-POPUP-207 Without a show motion the first pass carries none")]
        public void FirstPass_NoShowMotion()
        {
            Render(true, p => p.Add(x => x.HideAnimation, Motion(PopupAnimationEffect.Fade)));
            Assert.Null(Assert.Single(PopupModule.Invocations["position"]).Arguments[3]);
            Assert.Empty(PopupModule.Invocations["resetMotion"]);
        }

        [Fact(DisplayName = "B-POPUP-208 A show motion removed before it runs leaves the surface at rest, not in its hidden start state")]
        public void ShowMotionRemoved_Resets()
        {
            JSRuntimeInvocationHandler<string> position = PopupModule.Setup<string>("position", _ => true);
            IRenderedComponent<SfPopup> cut = Render(true, p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.Fade)));
            cut.Render(p => p.Add(x => x.ShowAnimation, Motion(PopupAnimationEffect.None)));
            position.SetResult(PositionOk("BottomStart"));

            cut.WaitForAssertion(() => Assert.Equal(Seq("Opened"), _log));
            Assert.Empty(Animations("show"));
            Assert.Single(PopupModule.Invocations["resetMotion"]);
        }
    }
}
