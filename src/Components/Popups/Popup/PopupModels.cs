using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    /// <summary>
    /// Describes one anchor source for shared popup positioning.
    /// </summary>
    /// <remarks>
    /// Use one instance for an element, selector, client point, virtual rectangle, or viewport anchor.
    /// Point and rectangle values use CSS-pixel client coordinates relative to the browser visual viewport.
    /// Instances are immutable; replace the value to move a visible popup.
    /// </remarks>
    /// <example>
    /// <code><![CDATA[
    /// <button @ref="trigger">Open</button>
    /// <SfPopup Anchor="@PopupAnchor.FromElement(trigger)" @bind-Visible="open">Content</SfPopup>
    /// ]]></code>
    /// </example>
    public sealed class PopupAnchor
    {
        private PopupAnchor(PopupAnchorKind kind)
        {
            Kind = kind;
        }

        /// <summary>Gets the kind of geometry represented by this anchor.</summary>
        /// <value>One of the <see cref="PopupAnchorKind"/> values.</value>
        public PopupAnchorKind Kind { get; }

        /// <summary>Gets the element reference when <see cref="Kind"/> is <see cref="PopupAnchorKind.Element"/>.</summary>
        /// <value>The anchor element, or <see langword="null"/> for other kinds.</value>
        public ElementReference? Element { get; private init; }

        /// <summary>Gets the selector when <see cref="Kind"/> is <see cref="PopupAnchorKind.Selector"/>.</summary>
        /// <value>The CSS selector, or <see langword="null"/> for other kinds.</value>
        public string? Selector { get; private init; }

        /// <summary>Gets the client-space horizontal coordinate for a point anchor.</summary>
        /// <value>The coordinate in CSS pixels, or <see langword="null"/> for other kinds.</value>
        public double? ClientX { get; private init; }

        /// <summary>Gets the client-space vertical coordinate for a point anchor.</summary>
        /// <value>The coordinate in CSS pixels, or <see langword="null"/> for other kinds.</value>
        public double? ClientY { get; private init; }

        /// <summary>Gets the client-space geometry for a virtual rectangle anchor.</summary>
        /// <value>The rectangle, or <see langword="null"/> for other kinds.</value>
        public PopupRectangle? Rectangle { get; private init; }

        /// <summary>Creates an anchor from a Blazor element reference.</summary>
        /// <param name="element">The element used for positioning.</param>
        /// <returns>An element anchor.</returns>
        public static PopupAnchor FromElement(ElementReference element)
        {
            return new(PopupAnchorKind.Element) { Element = element };
        }

        /// <summary>Creates an anchor from a CSS selector for an existing element.</summary>
        /// <param name="selector">A non-empty selector that resolves to exactly one element.</param>
        /// <returns>A selector anchor.</returns>
        /// <remarks>The selector is passed only to <c>document.querySelectorAll</c>; it is never evaluated as script.</remarks>
        public static PopupAnchor FromSelector(string selector)
        {
            return new(PopupAnchorKind.Selector) { Selector = selector };
        }

        /// <summary>Creates an anchor from a pointer or other client-space point.</summary>
        /// <param name="clientX">The horizontal coordinate in CSS pixels.</param>
        /// <param name="clientY">The vertical coordinate in CSS pixels.</param>
        /// <returns>A client-point anchor.</returns>
        public static PopupAnchor FromClientPoint(double clientX, double clientY)
        {
            return new(PopupAnchorKind.ClientPoint) { ClientX = clientX, ClientY = clientY };
        }

        /// <summary>Creates an anchor from editor-caret or selection geometry.</summary>
        /// <param name="rectangle">The virtual client-space rectangle.</param>
        /// <returns>A virtual-rectangle anchor.</returns>
        public static PopupAnchor FromVirtualRectangle(PopupRectangle rectangle)
        {
            return new(PopupAnchorKind.VirtualRectangle) { Rectangle = rectangle };
        }

        /// <summary>Creates an explicit anchor that uses the viewport as its geometry.</summary>
        /// <returns>A viewport anchor.</returns>
        public static PopupAnchor Viewport()
        {
            return new(PopupAnchorKind.Viewport);
        }
    }

    /// <summary>Represents a rectangle in client-space CSS pixels.</summary>
    /// <param name="X">The horizontal coordinate.</param>
    /// <param name="Y">The vertical coordinate.</param>
    /// <param name="Width">The non-negative width.</param>
    /// <param name="Height">The non-negative height.</param>
    public readonly record struct PopupRectangle(double X, double Y, double Width, double Height);

    /// <summary>Describes the effect and timing for one popup transition.</summary>
    /// <example>
    /// <code><![CDATA[
    /// <SfPopup ShowAnimation="@(new PopupAnimationSettings { Effect = PopupAnimationEffect.Fade, Duration = 150 })" />
    /// ]]></code>
    /// </example>
    public sealed record PopupAnimationSettings
    {
        /// <summary>Gets or initializes the visual effect.</summary>
        /// <value>One of the <see cref="PopupAnimationEffect"/> values. The default is <see cref="PopupAnimationEffect.None"/>.</value>
        public PopupAnimationEffect Effect { get; init; }

        /// <summary>Gets or initializes the non-negative duration in milliseconds.</summary>
        /// <value>The duration. The default is zero. A negative value is treated as zero.</value>
        public int Duration { get; init; }

        /// <summary>Gets or initializes the non-negative delay in milliseconds.</summary>
        /// <value>The delay. The default is zero. A negative value is treated as zero.</value>
        public int Delay { get; init; }
    }
}
