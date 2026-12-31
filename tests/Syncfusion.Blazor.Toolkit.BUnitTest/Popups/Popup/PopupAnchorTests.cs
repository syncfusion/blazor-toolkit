using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Anchor resolution contract between SfPopup and popup.js (B-POPUP-042, 047–062): what each anchor kind sends to
    /// the engine, how selector and element failures are retried or rolled back, and when a replaced or updated anchor
    /// sends a new pass. The lookup itself runs in the browser (positioning.spec.ts, W-POPUP-001–013).
    /// </summary>
    public class PopupAnchorTests : PopupJsMock
    {
        private const string Root = "[data-testid='popup-root']";

        private readonly PopupTestLogger _logger = new();

        private readonly List<string> _log = [];

        public PopupAnchorTests()
        {
            Services.AddScoped<ILogger<SfPopup>>(_ => _logger);
        }

        private IRenderedComponent<SfPopup> Open(PopupAnchor? anchor)
        {
            return Render<SfPopup>(p => p
                .Add(x => x.Visible, true)
                .Add(x => x.Anchor, anchor)
                .Add(x => x.VisibleChanged, v => _log.Add("VisibleChanged:" + v))
                .Add(x => x.Opened, _ => _log.Add("Opened"))
                .Add(x => x.PositionChanged, e => _log.Add("PositionChanged:" + e.ResolvedPlacement))
                .Add(x => x.ChildContent, b => b.AddContent(0, "Body")));
        }

        private JsonElement Request(int index = -1)
        {
            IReadOnlyList<JSRuntimeInvocation> calls = PopupModule.Invocations["position"];
            object? json = calls[index < 0 ? calls.Count + index : index].Arguments[2];
            return JsonDocument.Parse(Assert.IsType<string>(json)).RootElement;
        }

        private int PositionCalls => PopupModule.Invocations["position"].Count;

        private void Respond(string json)
        {
            PopupModule.Setup<string>("position", _ => true).SetResult(json);
        }

        /// <summary>
        /// Opens with the first position call answered by <paramref name="first"/> and every later call by
        /// <paramref name="later"/>: the anchor resolves differently on the retry after render. The module mock is
        /// in-process, so calls return synchronously and are told apart by their order.
        /// </summary>
        private IRenderedComponent<SfPopup> OpenThenResolve(PopupAnchor anchor, string first, string later)
        {
            bool firstCall = true;
            PopupModule.Setup<string>("position", _ => !firstCall).SetResult(later);
            PopupModule.Setup<string>("position", _ =>
            {
                bool match = firstCall;
                firstCall = false;
                return match;
            }).SetResult(first);
            return Open(anchor);
        }

        [Fact(DisplayName = "B-POPUP-042 A null anchor asks the engine for Center in the viewport with no element or selector")]
        public void NullAnchor_Viewport()
        {
            Respond(PositionOk("Center"));
            Open(null);
            JsonElement request = Request();
            Assert.Equal("Viewport", request.GetProperty("anchorKind").GetString());
            Assert.Equal("Center", request.GetProperty("placement").GetString());
            Assert.False(request.TryGetProperty("selector", out _));
            Assert.Null(PopupModule.Invocations["position"][^1].Arguments[1]);
            Assert.Contains("PositionChanged:Center", _log);
        }

        // B-POPUP-047..050: selector zero matches, duplicate matches and refresh.

        [Fact(DisplayName = "B-POPUP-047 A selector with zero matches is retried once after render, then fails with 7100")]
        public void Selector_ZeroMatches()
        {
            Respond(PositionFailed("anchorNotFound"));
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromSelector("#missing"));
            Assert.Equal(2, PositionCalls);
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(_logger.Entries, e => e.EventId == 7100);
        }

        [Fact(DisplayName = "B-POPUP-048 A selector with duplicate matches fails with 7101 at once, without a retry")]
        public void Selector_Duplicate()
        {
            Respond(PositionFailed("anchorAmbiguous"));
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromSelector(".row"));
            Assert.Equal(1, PositionCalls);
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(_logger.Entries, e => e.EventId == 7101);
        }

        [Fact(DisplayName = "B-POPUP-049 A selector that matches after the next render opens with no diagnostic")]
        public void Selector_Refresh()
        {
            IRenderedComponent<SfPopup> cut = OpenThenResolve(PopupAnchor.FromSelector("#late"), PositionFailed("anchorNotFound"), PositionOk("BottomStart"));
            Assert.Equal(2, PositionCalls);
            Assert.DoesNotContain("e-popup-positioning", cut.Find(Root).ClassList);
            Assert.Equal(["PositionChanged:BottomStart", "Opened"], _log);
            Assert.Empty(_logger.Entries);
        }

        [Fact(DisplayName = "B-POPUP-050 Changing the selector while open sends the new selector in a new pass")]
        public void Selector_ChangedWhileOpen()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromSelector("#first"));
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromSelector("#second")));
            Assert.Equal(2, PositionCalls);
            Assert.Equal("#second", Request().GetProperty("selector").GetString());
        }

        // B-POPUP-051..052: failed selector resolution renders no surface.

        [Fact(DisplayName = "B-POPUP-051 A selector that never matches renders no surface and raises no Opened or PositionChanged")]
        public void Selector_NeverMatches_NoSurface()
        {
            Respond(PositionFailed("anchorNotFound"));
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromSelector("#missing"));
            Assert.Empty(cut.FindAll(Root));
            Assert.Equal(["VisibleChanged:False"], _log);
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        [Fact(DisplayName = "B-POPUP-052 An invalid selector renders no surface, logs 7109 and is not retried")]
        public void Selector_Invalid_NoSurface()
        {
            Respond(PositionFailed("invalidSelector"));
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromSelector("div[["));
            Assert.Equal(1, PositionCalls);
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(_logger.Entries, e => e.EventId == 7109);
            Assert.Equal(["VisibleChanged:False"], _log);
        }

        // B-POPUP-053..056: a disconnected ElementReference is deferred, then fails without a misplaced surface.

        [Fact(DisplayName = "B-POPUP-053 A disconnected element anchor is retried after render instead of failing at once")]
        public void Element_Disconnected_Deferred()
        {
            Respond(PositionFailed("anchorNotFound"));
            Open(PopupAnchor.FromElement(new ElementReference("later")));
            Assert.Equal(2, PositionCalls);
        }

        [Fact(DisplayName = "B-POPUP-054 An element anchor connected by the next render opens with no diagnostic")]
        public void Element_Disconnected_ThenConnected()
        {
            IRenderedComponent<SfPopup> cut = OpenThenResolve(PopupAnchor.FromElement(new ElementReference("later")), PositionFailed("anchorNotFound"), PositionOk("BottomStart"));
            Assert.Equal(2, PositionCalls);
            Assert.DoesNotContain("e-popup-positioning", cut.Find(Root).ClassList);
            Assert.Equal(["PositionChanged:BottomStart", "Opened"], _log);
            Assert.Empty(_logger.Entries);
        }

        [Fact(DisplayName = "B-POPUP-055 An element anchor still disconnected after the retry fails with 7100 and renders no surface")]
        public void Element_Disconnected_Fails()
        {
            Respond(PositionFailed("anchorNotFound"));
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromElement(new ElementReference("gone")));
            Assert.Empty(cut.FindAll(Root));
            Assert.Single(_logger.Entries, e => e.EventId == 7100);
        }

        [Fact(DisplayName = "B-POPUP-056 A failed element anchor rolls the open back: VisibleChanged(false) once, no Opened, engine detached")]
        public void Element_Disconnected_RollsBack()
        {
            Respond(PositionFailed("anchorNotFound"));
            Open(PopupAnchor.FromElement(new ElementReference("gone")));
            Assert.Equal(["VisibleChanged:False"], _log);
            Assert.Single(PopupModule.Invocations["detach"]);
        }

        // B-POPUP-057..062: anchor replacement and point or rectangle snapshot update while visible.

        [Fact(DisplayName = "B-POPUP-057 Replacing an element anchor with a selector while open sends a selector pass")]
        public void Replace_ElementWithSelector()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromElement(new ElementReference("first")));
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromSelector("#second")));
            JsonElement request = Request();
            Assert.Equal("Selector", request.GetProperty("anchorKind").GetString());
            Assert.Equal("#second", request.GetProperty("selector").GetString());
            Assert.Single(cut.FindAll(Root));
        }

        [Fact(DisplayName = "B-POPUP-058 A client-point anchor (context menu) sends its kind and client coordinates, BottomStart for Auto")]
        public void Point_Sent()
        {
            Open(PopupAnchor.FromClientPoint(120.5, -4));
            JsonElement request = Request();
            Assert.Equal("ClientPoint", request.GetProperty("anchorKind").GetString());
            Assert.Equal(120.5, request.GetProperty("x").GetDouble());
            Assert.Equal(-4, request.GetProperty("y").GetDouble());
            Assert.Equal("BottomStart", request.GetProperty("placement").GetString());
            Assert.Null(PopupModule.Invocations["position"][^1].Arguments[1]);
        }

        [Fact(DisplayName = "B-POPUP-059 A new client-point snapshot while open sends a pass with the new coordinates")]
        public void Point_SnapshotUpdated()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromClientPoint(10, 20));
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromClientPoint(30, 40)));
            Assert.Equal(2, PositionCalls);
            Assert.Equal(30, Request().GetProperty("x").GetDouble());
            Assert.Equal(40, Request().GetProperty("y").GetDouble());
        }

        [Fact(DisplayName = "B-POPUP-060 A virtual-rectangle anchor (editor caret) sends its kind, position and size")]
        public void Rectangle_Sent()
        {
            Open(PopupAnchor.FromVirtualRectangle(new PopupRectangle(5, 6, 0, 18)));
            JsonElement request = Request();
            Assert.Equal("VirtualRectangle", request.GetProperty("anchorKind").GetString());
            Assert.Equal(5, request.GetProperty("x").GetDouble());
            Assert.Equal(6, request.GetProperty("y").GetDouble());
            Assert.Equal(0, request.GetProperty("width").GetDouble());
            Assert.Equal(18, request.GetProperty("height").GetDouble());
        }

        [Fact(DisplayName = "B-POPUP-061 A new rectangle snapshot while open sends a pass with the new geometry")]
        public void Rectangle_SnapshotUpdated()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromVirtualRectangle(new PopupRectangle(5, 6, 0, 18)));
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromVirtualRectangle(new PopupRectangle(50, 60, 2, 18))));
            Assert.Equal(2, PositionCalls);
            Assert.Equal(50, Request().GetProperty("x").GetDouble());
            Assert.Equal(2, Request().GetProperty("width").GetDouble());
        }

        [Fact(DisplayName = "B-POPUP-062 An equal point snapshot while open sends no new pass")]
        public void Point_EqualSnapshot_NoPass()
        {
            IRenderedComponent<SfPopup> cut = Open(PopupAnchor.FromClientPoint(10, 20));
            cut.Render(p => p.Add(x => x.Anchor, PopupAnchor.FromClientPoint(10, 20)));
            Assert.Equal(1, PositionCalls);
        }
    }
}
