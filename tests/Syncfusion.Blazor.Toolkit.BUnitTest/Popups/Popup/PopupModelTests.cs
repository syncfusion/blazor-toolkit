using Microsoft.AspNetCore.Components;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    public class PopupModelTests
    {
        [Fact(DisplayName = "B-POPUP-037 FromElement stores the element and kind Element")]
        public void FromElement_StoresElement()
        {
            ElementReference element = new("el-1");
            PopupAnchor anchor = PopupAnchor.FromElement(element);
            Assert.Equal(PopupAnchorKind.Element, anchor.Kind);
            Assert.Equal("el-1", anchor.Element!.Value.Id);
            Assert.Null(anchor.Selector);
            Assert.Null(anchor.ClientX);
            Assert.Null(anchor.Rectangle);
        }

        [Fact(DisplayName = "B-POPUP-038 FromSelector stores the selector and kind Selector")]
        public void FromSelector_StoresSelector()
        {
            PopupAnchor anchor = PopupAnchor.FromSelector("[data-x=\"1\"]");
            Assert.Equal(PopupAnchorKind.Selector, anchor.Kind);
            Assert.Equal("[data-x=\"1\"]", anchor.Selector);
            Assert.Null(anchor.Element);
        }

        [Fact(DisplayName = "B-POPUP-039 FromClientPoint stores both coordinates and kind ClientPoint")]
        public void FromClientPoint_StoresPoint()
        {
            PopupAnchor anchor = PopupAnchor.FromClientPoint(12.5, -4);
            Assert.Equal(PopupAnchorKind.ClientPoint, anchor.Kind);
            Assert.Equal(12.5, anchor.ClientX);
            Assert.Equal(-4, anchor.ClientY);
            Assert.Null(anchor.Rectangle);
        }

        [Fact(DisplayName = "B-POPUP-040 FromVirtualRectangle stores the rectangle and kind VirtualRectangle")]
        public void FromVirtualRectangle_StoresRectangle()
        {
            PopupRectangle rect = new(1, 2, 3, 4);
            PopupAnchor anchor = PopupAnchor.FromVirtualRectangle(rect);
            Assert.Equal(PopupAnchorKind.VirtualRectangle, anchor.Kind);
            Assert.Equal(rect, anchor.Rectangle);
            Assert.Null(anchor.ClientX);
        }

        [Fact(DisplayName = "B-POPUP-041 Viewport has kind Viewport and no geometry")]
        public void Viewport_HasNoGeometry()
        {
            PopupAnchor anchor = PopupAnchor.Viewport();
            Assert.Equal(PopupAnchorKind.Viewport, anchor.Kind);
            Assert.Null(anchor.Element);
            Assert.Null(anchor.Selector);
            Assert.Null(anchor.ClientX);
            Assert.Null(anchor.ClientY);
            Assert.Null(anchor.Rectangle);
        }

        [Fact(DisplayName = "B-POPUP-043 Zero-size virtual rectangle is valid")]
        public void ZeroSizeRectangle_IsValid()
        {
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(10, 10, 0, 0))));
        }

        [Fact(DisplayName = "B-POPUP-044 Negative rectangle width or height is invalid")]
        public void NegativeRectangleSize_IsInvalid()
        {
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(0, 0, -1, 5))));
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(0, 0, 5, -1))));
        }

        [Fact(DisplayName = "B-POPUP-045 NaN rectangle value is invalid")]
        public void NaNRectangle_IsInvalid()
        {
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(double.NaN, 0, 1, 1))));
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(0, 0, double.NaN, 1))));
        }

        [Fact(DisplayName = "B-POPUP-046 Infinite rectangle value is invalid")]
        public void InfiniteRectangle_IsInvalid()
        {
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(0, double.PositiveInfinity, 1, 1))));
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromVirtualRectangle(new PopupRectangle(0, 0, 1, double.NegativeInfinity))));
        }

        [Fact(DisplayName = "B-POPUP-063 Client point at zero is valid")]
        public void ZeroPoint_IsValid()
        {
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(0, 0)));
        }

        [Fact(DisplayName = "B-POPUP-064 Negative finite client point is valid")]
        public void NegativePoint_IsValid()
        {
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(-120, -3.5)));
        }

        [Fact(DisplayName = "B-POPUP-065 Client point far outside the viewport is valid")]
        public void FarPoint_IsValid()
        {
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(1e6, 1e6)));
        }

        [Fact(DisplayName = "B-POPUP-066 NaN client point is invalid")]
        public void NaNPoint_IsInvalid()
        {
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(double.NaN, 0)));
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(0, double.NaN)));
        }

        [Fact(DisplayName = "B-POPUP-067 Infinite client point is invalid")]
        public void InfinitePoint_IsInvalid()
        {
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(double.PositiveInfinity, 0)));
            Assert.False(PopupGeometry.IsValid(PopupAnchor.FromClientPoint(0, double.NegativeInfinity)));
        }

        [Fact(DisplayName = "B-POPUP-068 Element, selector, viewport and null anchors need no geometry validation")]
        public void NonGeometricAnchors_AreValid()
        {
            Assert.True(PopupGeometry.IsValid(null));
            Assert.True(PopupGeometry.IsValid(PopupAnchor.Viewport()));
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromSelector("#a")));
            Assert.True(PopupGeometry.IsValid(PopupAnchor.FromElement(new ElementReference("x"))));
        }

        [Fact(DisplayName = "B-POPUP-164 Negative duration and delay normalize to zero")]
        public void NegativeAnimation_NormalizesToZero()
        {
            PopupAnimationSettings input = new() { Effect = PopupAnimationEffect.Fade, Duration = -5, Delay = -1 };
            PopupAnimationSettings result = PopupGeometry.Normalize(input, out bool normalized);
            Assert.True(normalized);
            Assert.Equal(0, result.Duration);
            Assert.Equal(0, result.Delay);
            Assert.Equal(PopupAnimationEffect.Fade, result.Effect);

            PopupAnimationSettings valid = new() { Duration = 150, Delay = 10 };
            Assert.Same(valid, PopupGeometry.Normalize(valid, out bool unchanged));
            Assert.False(unchanged);
        }

        [Fact(DisplayName = "B-POPUP-162 None defaults: effect None, zero duration and delay")]
        public void AnimationDefaults_AreNone()
        {
            PopupAnimationSettings settings = new();
            Assert.Equal(PopupAnimationEffect.None, settings.Effect);
            Assert.Equal(0, settings.Duration);
            Assert.Equal(0, settings.Delay);
        }

        [Fact(DisplayName = "B-POPUP-195 Undefined enum value falls back to the default with one diagnostic")]
        public void UndefinedEnum_FallsBack()
        {
            Assert.Equal(PopupPlacement.Auto, PopupGeometry.Defined((PopupPlacement)99, PopupPlacement.Auto, out bool fellBack));
            Assert.True(fellBack);
            Assert.Equal(PopupPlacement.Top, PopupGeometry.Defined(PopupPlacement.Top, PopupPlacement.Auto, out bool kept));
            Assert.False(kept);
            Assert.Equal(PopupCollision.FlipFit, PopupGeometry.Defined((PopupCollision)42, PopupCollision.FlipFit, out _));
        }
    }
}
