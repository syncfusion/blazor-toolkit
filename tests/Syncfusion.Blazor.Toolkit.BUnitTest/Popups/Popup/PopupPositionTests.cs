using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Component-to-script contract of positioning (B-POPUP-069–094, 173–180). The geometry itself runs in
    /// popup.js and is measured in the browser by positioning.spec.ts (W-POPUP-001–046); these tests check what
    /// SfPopup sends to the script and how it handles each result.
    /// </summary>
    public class PopupPositionTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private readonly PopupTestLogger _logger = new();

        private readonly List<PopupPositionChangedEventArgs> _changes = [];

        public PopupPositionTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private IRenderedComponent<SfPopup> Open(Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Open(PopupAnchor.FromSelector("#target"), configure);
        }

        private IRenderedComponent<SfPopup> Open(PopupAnchor? anchor, Action<ComponentParameterCollectionBuilder<SfPopup>>? configure = null)
        {
            return Render<SfPopup>(p =>
            {
                p.Add(x => x.Visible, true)
                 .Add(x => x.Anchor, anchor)
                 .Add(x => x.PositionChanged, e => _changes.Add(e))
                 .Add(x => x.ChildContent, b => b.AddContent(0, "Body"));
                configure?.Invoke(p);
            });
        }

        private JsonElement LastRequest()
        {
            object? json = PopupModule.Invocations["position"][^1].Arguments[2];
            return JsonDocument.Parse(Assert.IsType<string>(json)).RootElement;
        }

        private int PositionCalls => PopupModule.Invocations["position"].Count;

        private void Respond(string json)
        {
            PopupModule.Setup<string>("position", _ => true).SetResult(json);
        }

        private PopupInterop Callbacks()
        {
            object? reference = PopupModule.Invocations["attach"][^1].Arguments[2];
            return Assert.IsType<DotNetObjectReference<PopupInterop>>(reference).Value;
        }

        private void AssertSent(PopupPlacement placement)
        {
            Respond(PositionOk(placement.ToString()));
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.Placement, placement));
            Assert.Equal(placement.ToString(), LastRequest().GetProperty("placement").GetString());
            PopupPositionChangedEventArgs change = Assert.Single(_changes);
            Assert.Equal(placement, change.RequestedPlacement);
            Assert.Equal(placement, change.ResolvedPlacement);
            Assert.DoesNotContain("e-popup-positioning", cut.Find(Root).ClassList);
        }

        // B-POPUP-069..081: each explicit placement reaches the script unchanged.

        [Fact(DisplayName = "B-POPUP-069 Placement Top is sent to the engine")]
        public void Top() { AssertSent(PopupPlacement.Top); }

        [Fact(DisplayName = "B-POPUP-070 Placement TopStart is sent to the engine")]
        public void TopStart() { AssertSent(PopupPlacement.TopStart); }

        [Fact(DisplayName = "B-POPUP-071 Placement TopEnd is sent to the engine")]
        public void TopEnd() { AssertSent(PopupPlacement.TopEnd); }

        [Fact(DisplayName = "B-POPUP-072 Placement Bottom is sent to the engine")]
        public void Bottom() { AssertSent(PopupPlacement.Bottom); }

        [Fact(DisplayName = "B-POPUP-073 Placement BottomStart is sent to the engine")]
        public void BottomStart() { AssertSent(PopupPlacement.BottomStart); }

        [Fact(DisplayName = "B-POPUP-074 Placement BottomEnd is sent to the engine")]
        public void BottomEnd() { AssertSent(PopupPlacement.BottomEnd); }

        [Fact(DisplayName = "B-POPUP-075 Placement Left is sent to the engine")]
        public void Left() { AssertSent(PopupPlacement.Left); }

        [Fact(DisplayName = "B-POPUP-076 Placement LeftStart is sent to the engine")]
        public void LeftStart() { AssertSent(PopupPlacement.LeftStart); }

        [Fact(DisplayName = "B-POPUP-077 Placement LeftEnd is sent to the engine")]
        public void LeftEnd() { AssertSent(PopupPlacement.LeftEnd); }

        [Fact(DisplayName = "B-POPUP-078 Placement Right is sent to the engine")]
        public void Right() { AssertSent(PopupPlacement.Right); }

        [Fact(DisplayName = "B-POPUP-079 Placement RightStart is sent to the engine")]
        public void RightStart() { AssertSent(PopupPlacement.RightStart); }

        [Fact(DisplayName = "B-POPUP-080 Placement RightEnd is sent to the engine")]
        public void RightEnd() { AssertSent(PopupPlacement.RightEnd); }

        [Fact(DisplayName = "B-POPUP-081 Placement Center is sent to the engine")]
        public void Center() { AssertSent(PopupPlacement.Center); }

        [Fact(DisplayName = "B-POPUP-082 Auto with an element anchor resolves to BottomStart before it reaches the engine")]
        public void Auto_WithAnchor()
        {
            IRenderedComponent<SfPopup> cut = Open();
            Assert.Equal("BottomStart", LastRequest().GetProperty("placement").GetString());
            Assert.Equal("Selector", LastRequest().GetProperty("anchorKind").GetString());
            Assert.Equal("#target", LastRequest().GetProperty("selector").GetString());
            PopupPositionChangedEventArgs change = Assert.Single(_changes);
            Assert.Equal(PopupPlacement.Auto, change.RequestedPlacement);
            Assert.Equal(PopupPlacement.BottomStart, change.ResolvedPlacement);
            Assert.NotNull(cut.Find(Root));
        }

        [Fact(DisplayName = "B-POPUP-083 Auto without an anchor resolves to Center")]
        public void Auto_WithoutAnchor()
        {
            Respond(PositionOk("Center"));
            Open(anchor: null);
            Assert.Equal("Center", LastRequest().GetProperty("placement").GetString());
            Assert.Equal("Viewport", LastRequest().GetProperty("anchorKind").GetString());
            Assert.Equal(PopupPlacement.Center, Assert.Single(_changes).ResolvedPlacement);
        }

        [Theory(DisplayName = "B-POPUP-084 Collision value is sent to the engine (None, Flip, Fit, FlipFit)")]
        [InlineData(PopupCollision.None)]
        [InlineData(PopupCollision.Flip)]
        [InlineData(PopupCollision.Fit)]
        [InlineData(PopupCollision.FlipFit)]
        public void Collision(PopupCollision collision)
        {
            Open(p => p.Add(x => x.Collision, collision));
            Assert.Equal(collision.ToString(), LastRequest().GetProperty("collision").GetString());
        }

        [Fact(DisplayName = "B-POPUP-085 Collision defaults to FlipFit")]
        public void Collision_Default()
        {
            Open();
            Assert.Equal("FlipFit", LastRequest().GetProperty("collision").GetString());
        }

        [Fact(DisplayName = "B-POPUP-086 Collision change while open recomputes without reopening")]
        public void Collision_ChangeWhileOpen()
        {
            IRenderedComponent<SfPopup> cut = Open();
            int calls = PositionCalls;
            cut.Render(p => p.Add(x => x.Collision, PopupCollision.Fit));
            Assert.Equal(calls + 1, PositionCalls);
            Assert.Equal("Fit", LastRequest().GetProperty("collision").GetString());
            Assert.Single(PopupModule.Invocations["attach"]);
        }

        [Fact(DisplayName = "B-POPUP-087 An unknown collision value falls back to FlipFit with 7106")]
        public void Collision_Unknown()
        {
            Open(p => p.Add(x => x.Collision, (PopupCollision)99));
            Assert.Equal("FlipFit", LastRequest().GetProperty("collision").GetString());
            Assert.Contains(_logger.Entries, e => e.EventId == 7106);
        }

        [Fact(DisplayName = "B-POPUP-088 Boundary Viewport is the default")]
        public void Boundary_Viewport()
        {
            Open();
            Assert.Equal("Viewport", LastRequest().GetProperty("boundary").GetString());
        }

        [Fact(DisplayName = "B-POPUP-089 Boundary ClippingAncestors is sent to the engine")]
        public void Boundary_ClippingAncestors()
        {
            Open(p => p.Add(x => x.CollisionBoundary, PopupCollisionBoundary.ClippingAncestors));
            Assert.Equal("ClippingAncestors", LastRequest().GetProperty("boundary").GetString());
        }

        [Fact(DisplayName = "B-POPUP-090 Logical placement is sent unmirrored; the engine applies direction")]
        public void Rtl_LogicalPlacement()
        {
            Respond(PositionOk("TopEnd"));
            Open(p => p.Add(x => x.Placement, PopupPlacement.TopEnd).Add(x => x.HtmlAttributes, new Dictionary<string, object> { ["dir"] = "rtl" }));
            Assert.Equal("TopEnd", LastRequest().GetProperty("placement").GetString());
            Assert.Equal(PopupPlacement.TopEnd, Assert.Single(_changes).ResolvedPlacement);
        }

        [Fact(DisplayName = "B-POPUP-091 Physical offsets are sent unchanged and culture-invariant")]
        public void Offsets_Physical()
        {
            System.Globalization.CultureInfo previous = System.Globalization.CultureInfo.CurrentCulture;
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            try
            {
                Open(p => p.Add(x => x.OffsetX, -4.5).Add(x => x.OffsetY, 12.25));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = previous;
            }

            Assert.Equal(-4.5, LastRequest().GetProperty("offsetX").GetDouble());
            Assert.Equal(12.25, LastRequest().GetProperty("offsetY").GetDouble());
        }

        [Fact(DisplayName = "B-POPUP-206 Placement-relative distance is sent separately from physical offsets")]
        public void Distance_ComposesWithPhysicalOffsets()
        {
            Open(p => p.Add(x => x.Distance, 6.5).Add(x => x.OffsetX, -4.5).Add(x => x.OffsetY, 12.25));

            JsonElement request = LastRequest();
            Assert.Equal(6.5, request.GetProperty("distance").GetDouble());
            Assert.Equal(-4.5, request.GetProperty("offsetX").GetDouble());
            Assert.Equal(12.25, request.GetProperty("offsetY").GetDouble());
        }

        [Fact(DisplayName = "B-POPUP-086 Replacing the element anchor while open sends a new pass")]
        public void ElementAnchor_Replaced()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromElement(new ElementReference("first")));
            int calls = PositionCalls;
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromElement(new ElementReference("second"))));
            Assert.Equal(calls + 1, PositionCalls);
        }

        [Fact(DisplayName = "B-POPUP-092 A re-render with unchanged geometry inputs sends no new position pass")]
        public void Unchanged_NoRedundantPass()
        {
            IRenderedComponent<SfPopup> cut = Open();
            int calls = PositionCalls;
            cut.Render(p => p.Add(x => x.CssClass, "other"));
            Assert.Equal(calls, PositionCalls);
        }

        [Fact(DisplayName = "B-POPUP-093 A zero-size boundary fails the open with 7108; size and width mode are sent")]
        public void Oversize_ZeroBoundary()
        {
            Respond(PositionFailed("zeroBoundary"));
            IRenderedComponent<SfPopup> cut = Open(p => p.Add(x => x.WidthMode, PopupWidthMode.MatchAnchor).Add(x => x.MaxWidth, "200px"));
            Assert.Equal("MatchAnchor", LastRequest().GetProperty("widthMode").GetString());
            Assert.Empty(cut.FindAll(Root));
            Assert.Contains(_logger.Entries, e => e.EventId == 7108);
        }

        [Fact(DisplayName = "B-POPUP-093 Oversize caps for a list: explicit Width and MaxWidth, MaxHeight reach the engine")]
        public void Oversize_CapsSent()
        {
            Open(p => p.Add(x => x.WidthMode, PopupWidthMode.AtLeastAnchor).Add(x => x.Width, "320px").Add(x => x.MaxWidth, " 90vw ").Add(x => x.MaxHeight, "240px"));
            JsonElement request = LastRequest();
            Assert.True(request.GetProperty("hasWidth").GetBoolean());
            Assert.Equal("90vw", request.GetProperty("maxWidth").GetString());
            Assert.Equal("240px", request.GetProperty("maxHeight").GetString());
            Assert.Equal("AtLeastAnchor", request.GetProperty("widthMode").GetString());
        }

        [Fact(DisplayName = "B-POPUP-094 Repeated UpdatePositionAsync calls are forwarded to the engine's coalesced update")]
        public async Task Update_Coalesced()
        {
            IRenderedComponent<SfPopup> cut = Open();
            await cut.InvokeAsync(async () =>
            {
                await cut.Instance.UpdatePositionAsync();
                await cut.Instance.UpdatePositionAsync();
            });
            Assert.Equal(2, PopupModule.Invocations["update"].Count);
            Assert.Empty(_changes.Skip(1));
        }

        // B-POPUP-173..180: PositionChanged rules and failure handling.

        [Fact(DisplayName = "B-POPUP-173 The surface stays hidden until the first position is written, then raises PositionChanged once")]
        public void FirstFrame_Hidden()
        {
            PopupModule.Setup<string>("position", _ => true);
            IRenderedComponent<SfPopup> cut = Open();
            Assert.Contains("e-popup-positioning", cut.Find(Root).ClassList);
            Assert.Empty(_changes);
        }

        [Fact(DisplayName = "B-POPUP-174 Opened is raised only after the first successful position")]
        public void Opened_AfterPosition()
        {
            List<string> log = [];
            PopupModule.Setup<string>("position", _ => true);
            Open(p => p.Add(x => x.Opened, _ => log.Add("Opened")));
            Assert.Empty(log);

            Respond(PositionOk("BottomStart"));
            List<string> second = [];
            Open(p => p.Add(x => x.Opened, _ => second.Add("Opened")));
            Assert.Equal(["Opened"], second);
        }

        [Fact(DisplayName = "B-POPUP-175 A requested placement change while open raises PositionChanged")]
        public void RequestedChange_Raises()
        {
            IRenderedComponent<SfPopup> cut = Open();
            Respond(PositionOk("Top"));
            cut.Render(p => p.Add(x => x.Placement, PopupPlacement.Top));
            Assert.Equal(2, _changes.Count);
            Assert.Equal(PopupPlacement.Top, _changes[1].RequestedPlacement);
            Assert.Equal(PopupPlacement.Top, _changes[1].ResolvedPlacement);
        }

        [Fact(DisplayName = "B-POPUP-176 An engine-reported resolved change raises PositionChanged; pixel-only movement does not")]
        public async Task EngineChange_Raises()
        {
            IRenderedComponent<SfPopup> cut = Open();
            PopupInterop callbacks = Callbacks();
            await cut.InvokeAsync(() => callbacks.OnPlacementChanged("TopStart", 1));
            await cut.InvokeAsync(() => callbacks.OnPlacementChanged("TopStart", 2));
            Assert.Equal(2, _changes.Count);
            Assert.Equal(PopupPlacement.Auto, _changes[1].RequestedPlacement);
            Assert.Equal(PopupPlacement.TopStart, _changes[1].ResolvedPlacement);
        }

        [Fact(DisplayName = "B-POPUP-176 An engine report older than the latest position result raises nothing")]
        public async Task EngineChange_StaleIgnored()
        {
            IRenderedComponent<SfPopup> cut = Open();
            PopupInterop callbacks = Callbacks();
            await cut.InvokeAsync(() => callbacks.OnPlacementChanged("TopStart", 2));

            // A parameter render positions synchronously (sequence 4) while the frame report of sequence 3 is in flight.
            Respond(PositionOk("BottomStart", 4));
            cut.Render(p => p.Add(x => x.OffsetX, 1));
            await cut.InvokeAsync(() => callbacks.OnPlacementChanged("TopStart", 3));

            Assert.Equal(3, _changes.Count);
            Assert.Equal(PopupPlacement.BottomStart, _changes[^1].ResolvedPlacement);
        }

        [Fact(DisplayName = "B-POPUP-177 An anchor removed while open keeps the popup open and logs 7100 once")]
        public async Task AnchorLost_KeepsOpen()
        {
            IRenderedComponent<SfPopup> cut = Open();
            PopupInterop callbacks = Callbacks();
            await cut.InvokeAsync(() => callbacks.OnAnchorLost());
            await cut.InvokeAsync(() => callbacks.OnAnchorLost());
            Assert.Single(cut.FindAll(Root));
            Assert.Single(_logger.Entries, e => e.EventId == 7100);
        }

        [Fact(DisplayName = "B-POPUP-178 A first-position failure rolls the open back: closed, 7108, no Opened, VisibleChanged(false) once")]
        public void FirstFailure_RollsBack()
        {
            Respond(PositionFailed("failed"));
            List<string> log = [];
            IRenderedComponent<SfPopup> cut = Open(p => p
                .Add(x => x.VisibleChanged, v => log.Add("VisibleChanged:" + v))
                .Add(x => x.Opened, _ => log.Add("Opened")));

            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(["VisibleChanged:False"], log);
            Assert.Contains(_logger.Entries, e => e.EventId == 7108);
            Assert.Empty(_changes);
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Theory(DisplayName = "B-POPUP-178 Anchor failures on open map to their diagnostic and keep the popup closed")]
        [InlineData("anchorAmbiguous", 7101)]
        [InlineData("invalidSelector", 7109)]
        [InlineData("anchorNotFound", 7100)]
        public void AnchorFailure_Diagnostic(string status, int eventId)
        {
            Respond(PositionFailed(status));
            IRenderedComponent<SfPopup> cut = Open();
            Assert.Empty(cut.FindAll(Root));
            Assert.Contains(_logger.Entries, e => e.EventId == eventId);
            Assert.All(_logger.Entries, e => Assert.DoesNotContain("#target", e.Message, StringComparison.Ordinal));
        }

        [Fact(DisplayName = "B-POPUP-178 A selector with no match is retried once after the next render")]
        public void Selector_RetriedOnce()
        {
            Respond(PositionFailed("anchorNotFound"));
            Open();
            Assert.Equal(2, PositionCalls);
        }

        [Fact(DisplayName = "B-POPUP-178 An invalid point anchor fails with 7104 without calling the engine")]
        public void InvalidPoint_7104()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromClientPoint(double.NaN, 4));
            Assert.Empty(cut.FindAll(Root));
            Assert.Contains(_logger.Entries, e => e.EventId == 7104);
            Assert.Empty(PopupModule.Invocations["position"]);
        }

        [Fact(DisplayName = "B-POPUP-179 A later failure keeps the last position, logs 7108 and raises no PositionChanged")]
        public void LaterFailure_KeepsPosition()
        {
            IRenderedComponent<SfPopup> cut = Open();
            Respond(PositionFailed("failed"));
            cut.Render(p => p.Add(x => x.OffsetX, 8));
            Assert.Single(cut.FindAll(Root));
            Assert.Single(_changes);
            Assert.Contains(_logger.Entries, e => e.EventId == 7108);
        }

        [Fact(DisplayName = "B-POPUP-180 PositionChanged never reports Auto as the resolved placement")]
        public async Task Resolved_NeverAuto()
        {
            Respond(PositionOk("Auto"));
            IRenderedComponent<SfPopup> cut = Open();
            Assert.Empty(_changes);
            Assert.Empty(cut.FindAll(Root));
            Assert.Contains(_logger.Entries, e => e.EventId == 7108);

            Respond(PositionOk("BottomStart"));
            IRenderedComponent<SfPopup> other = Open();
            await other.InvokeAsync(() => Callbacks().OnPlacementChanged("Auto", 1));
            Assert.All(_changes, c => Assert.NotEqual(PopupPlacement.Auto, c.ResolvedPlacement));
        }

        [Fact(DisplayName = "B-POPUP-180 Closing detaches the engine and disposal ignores late callbacks")]
        public async Task Close_Detaches()
        {
            IRenderedComponent<SfPopup> cut = Open();
            PopupInterop callbacks = Callbacks();
            cut.Render(p => p.Add(x => x.Visible, false));
            Assert.Single(PopupModule.Invocations["detach"]);

            await DisposeComponentsAsync();
            await callbacks.OnPlacementChanged("Top", 1);
            await callbacks.OnAnchorLost();
            Assert.Single(_changes);
        }
    }
}
