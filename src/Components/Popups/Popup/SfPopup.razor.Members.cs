using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit
{
    public partial class SfPopup
    {
        #region Members

        /// <summary>Gets or sets whether the popup is visible.</summary>
        /// <value><see langword="true"/> when the popup is open. The default is <see langword="false"/>.</value>
        /// <remarks>When <see cref="VisibleChanged"/> is bound, the parent stays authoritative: methods request a change and the popup commits it only after the parent supplies the matching value.</remarks>
        [Parameter]
        public bool Visible { get; set; }

        /// <summary>Occurs when a visibility change is requested.</summary>
        /// <value>A callback that receives the requested visibility. The default is an unassigned callback.</value>
        [Parameter]
        public EventCallback<bool> VisibleChanged { get; set; }

        /// <summary>Gets or sets the unified positioning anchor.</summary>
        /// <value>A <see cref="PopupAnchor"/>. The default is <see langword="null"/>, which uses viewport positioning.</value>
        [Parameter]
        public PopupAnchor? Anchor { get; set; }

        /// <summary>Gets or sets the requested placement.</summary>
        /// <value>One of the <see cref="PopupPlacement"/> values. The default is <see cref="PopupPlacement.Auto"/>.</value>
        /// <remarks>An undefined value falls back to <see cref="PopupPlacement.Auto"/>.</remarks>
        [Parameter]
        public PopupPlacement Placement { get; set; } = PopupPlacement.Auto;

        /// <summary>Gets or sets the collision strategy.</summary>
        /// <value>One of the <see cref="PopupCollision"/> values. The default is <see cref="PopupCollision.FlipFit"/>.</value>
        /// <remarks>An undefined value falls back to <see cref="PopupCollision.FlipFit"/>.</remarks>
        [Parameter]
        public PopupCollision Collision { get; set; } = PopupCollision.FlipFit;

        /// <summary>Gets or sets the collision boundary.</summary>
        /// <value>One of the <see cref="PopupCollisionBoundary"/> values. The default is <see cref="PopupCollisionBoundary.Viewport"/>.</value>
        /// <remarks>An undefined value falls back to <see cref="PopupCollisionBoundary.Viewport"/>.</remarks>
        [Parameter]
        public PopupCollisionBoundary CollisionBoundary { get; set; } = PopupCollisionBoundary.Viewport;

        /// <summary>Gets or sets the placement-relative distance from the anchor in CSS pixels.</summary>
        /// <value>The distance; a positive value moves away from the anchor along the placement's main axis, and a negative value moves toward it. The default is zero.</value>
        /// <remarks><see cref="PopupPlacement.Center"/> ignores this value. <see cref="OffsetX"/> and <see cref="OffsetY"/> remain independent physical shifts: positive values move right and down, respectively.</remarks>
        [Parameter]
        public double Distance { get; set; }

        /// <summary>Gets or sets the physical horizontal offset in CSS pixels.</summary>
        /// <value>The offset; a positive value moves right in every direction. The default is zero.</value>
        [Parameter]
        public double OffsetX { get; set; }

        /// <summary>Gets or sets the physical vertical offset in CSS pixels.</summary>
        /// <value>The offset; a positive value moves down. The default is zero.</value>
        [Parameter]
        public double OffsetY { get; set; }

        /// <summary>Gets or sets the minimum stacking level of the popup.</summary>
        /// <value>An integer stacking level. The default is <c>1000</c>.</value>
        /// <remarks>
        /// This is a minimum, not an exact CSS <c>z-index</c>. The shared stack coordinator uses the value as the lowest
        /// level for the popup surface and may assign a higher effective level to keep popups, backdrops and nested popups
        /// in the correct order. A value set while the popup is open raises its level immediately; a lower value takes effect
        /// at the next open.
        /// </remarks>
        /// <example>
        /// <code>
        /// &lt;SfPopup ZIndex="2000" Visible="@isOpen"&gt;...&lt;/SfPopup&gt;
        /// </code>
        /// </example>
        [Parameter]
        public int ZIndex { get; set; } = 1000;

        /// <summary>Gets or sets how the popup width relates to an element anchor.</summary>
        /// <value>One of the <see cref="PopupWidthMode"/> values. The default is <see cref="PopupWidthMode.Intrinsic"/>.</value>
        /// <remarks>An explicit <see cref="Width"/> wins. An undefined value falls back to <see cref="PopupWidthMode.Intrinsic"/>.</remarks>
        [Parameter]
        public PopupWidthMode WidthMode { get; set; } = PopupWidthMode.Intrinsic;

        /// <summary>Gets or sets a CSS width.</summary>
        /// <value>A CSS length such as <c>"240px"</c>. The default is <see langword="null"/>.</value>
        /// <remarks>A value containing <c>;</c>, <c>{</c>, <c>}</c>, <c>&lt;</c>, <c>&gt;</c>, <c>\</c>, <c>url(</c> or <c>expression(</c> is rejected and not written.</remarks>
        [Parameter]
        public string? Width { get; set; }

        /// <summary>Gets or sets a CSS height.</summary>
        /// <value>A CSS length. The default is <see langword="null"/>.</value>
        /// <remarks>Rejected values follow the rule described on <see cref="Width"/>.</remarks>
        [Parameter]
        public string? Height { get; set; }

        /// <summary>Gets or sets a CSS minimum width.</summary>
        /// <value>A CSS length. The default is <see langword="null"/>.</value>
        /// <remarks>Rejected values follow the rule described on <see cref="Width"/>.</remarks>
        [Parameter]
        public string? MinWidth { get; set; }

        /// <summary>Gets or sets a CSS minimum height.</summary>
        /// <value>A CSS length. The default is <see langword="null"/>.</value>
        /// <remarks>Rejected values follow the rule described on <see cref="Width"/>.</remarks>
        [Parameter]
        public string? MinHeight { get; set; }

        /// <summary>Gets or sets a CSS maximum width applied before collision measurement.</summary>
        /// <value>A CSS length. The default is <see langword="null"/>.</value>
        /// <remarks>Rejected values follow the rule described on <see cref="Width"/>.</remarks>
        [Parameter]
        public string? MaxWidth { get; set; }

        /// <summary>Gets or sets a CSS maximum height applied before collision measurement.</summary>
        /// <value>A CSS length. The default is <see langword="null"/>.</value>
        /// <remarks>Rejected values follow the rule described on <see cref="Width"/>.</remarks>
        [Parameter]
        public string? MaxHeight { get; set; }

        /// <summary>Gets or sets whether the visual backdrop is rendered and modal behavior is enabled.</summary>
        /// <value><see langword="true"/> to render the backdrop and enable modal behavior. The default is <see langword="false"/>.</value>
        /// <remarks>The backdrop adds <c>aria-modal</c>, background inertness and Tab containment while active.</remarks>
        [Parameter]
        public bool ShowBackdrop { get; set; }

        /// <summary>Gets or sets whether an outside pointer press requests closure.</summary>
        /// <value><see langword="true"/> to close on outside presses. The default is <see langword="false"/>.</value>
        /// <remarks>A press on the backdrop reports <see cref="PopupCloseReason.BackdropClick"/>; other presses report <see cref="PopupCloseReason.OutsideClick"/>.</remarks>
        [Parameter]
        public bool DismissOnOutsideClick { get; set; }

        /// <summary>Gets or sets whether Escape requests closure while this popup is topmost.</summary>
        /// <value><see langword="true"/> to close on Escape. The default is <see langword="true"/>.</value>
        [Parameter]
        public bool CloseOnEscape { get; set; } = true;

        /// <summary>Gets or sets the DOM destination.</summary>
        /// <value>One of the <see cref="PopupRenderMode"/> values. The default is <see cref="PopupRenderMode.Inline"/>.</value>
        /// <remarks>The destination is fixed for the current open lifetime; a change applies at the next open. An undefined value falls back to <see cref="PopupRenderMode.Inline"/>.</remarks>
        [Parameter]
        public PopupRenderMode RenderMode { get; set; } = PopupRenderMode.Inline;

        /// <summary>Gets or sets the id of the <see cref="SfPopupHost"/> used by <see cref="PopupRenderMode.Host"/>.</summary>
        /// <value>The host id. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? HostId { get; set; }

        /// <summary>Gets or sets the content mount lifetime.</summary>
        /// <value>One of the <see cref="PopupContentMode"/> values. The default is <see cref="PopupContentMode.DestroyOnClose"/>.</value>
        /// <remarks>A change applies at the next close. An undefined value falls back to <see cref="PopupContentMode.DestroyOnClose"/>.</remarks>
        [Parameter]
        public PopupContentMode ContentMode { get; set; } = PopupContentMode.DestroyOnClose;

        /// <summary>Gets or sets the entry effect and timing.</summary>
        /// <value>A <see cref="PopupAnimationSettings"/>. The default is <see cref="PopupAnimationEffect.None"/> with zero duration and delay.</value>
        [Parameter]
        public PopupAnimationSettings ShowAnimation { get; set; } = new();

        /// <summary>Gets or sets the exit effect and timing.</summary>
        /// <value>A <see cref="PopupAnimationSettings"/>. The default is <see cref="PopupAnimationEffect.None"/> with zero duration and delay.</value>
        [Parameter]
        public PopupAnimationSettings HideAnimation { get; set; } = new();

        /// <summary>Gets or sets the popup root id.</summary>
        /// <value>The id. The default is <see langword="null"/>, which generates a stable id of the form <c>sf-popup-{n}</c>.</value>
        [Parameter]
        public string? Id { get; set; }

        /// <summary>Gets or sets an optional consumer-selected role.</summary>
        /// <value>The ARIA role. The default is <c>dialog</c>.</value>
        [Parameter]
        public string? Role { get; set; } = "dialog";

        /// <summary>Gets or sets how the popup manages focus when it opens.</summary>
        /// <value>One of the <see cref="InitialFocusBehavior"/> values. The default is <see cref="InitialFocusBehavior.Automatic"/>.</value>
        /// <remarks><see cref="InitialFocusBehavior.Automatic"/> focuses a valid <see cref="InitialFocusTarget"/> or, when one is not available, the first focusable element in the popup. If no focusable element exists, a modal popup focuses its root; a non-modal popup preserves the current focus. <see cref="InitialFocusBehavior.None"/> leaves focus management to the consumer.</remarks>
        [Parameter]
        public InitialFocusBehavior InitialFocusBehavior { get; set; } = InitialFocusBehavior.Automatic;

        /// <summary>Gets or sets the element to receive focus when the popup opens automatically.</summary>
        /// <value>The initial focus target. The default is an unassigned element reference.</value>
        /// <remarks>A target is used only when connected, focusable, and contained by the popup. An invalid target is ignored and the automatic focus fallback is used.</remarks>
        [Parameter]
        public ElementReference InitialFocusTarget { get; set; }

        /// <summary>Gets or sets an optional consumer-provided accessible name.</summary>
        /// <value>The <c>aria-label</c> value. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? AriaLabel { get; set; }

        /// <summary>Gets or sets the id reference for the accessible label.</summary>
        /// <value>The <c>aria-labelledby</c> value. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? AriaLabelledBy { get; set; }

        /// <summary>Gets or sets the id reference for the accessible description.</summary>
        /// <value>The <c>aria-describedby</c> value. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? AriaDescribedBy { get; set; }

        /// <summary>Gets or sets additional root CSS classes.</summary>
        /// <value>A space-separated class list. The default is <see langword="null"/>.</value>
        [Parameter]
        public string? CssClass { get; set; }

        /// <summary>Gets or sets consumer CSS declarations for the root.</summary>
        /// <value>A CSS declaration list. The default is <see langword="null"/>.</value>
        /// <remarks><c>position</c>, <c>top</c>, <c>left</c>, <c>inset</c>, <c>z-index</c>, <c>visibility</c> and <c>--e-popup-stack-level</c> are owned by the component and written last.</remarks>
        [Parameter]
        public string? Style { get; set; }

        /// <summary>Gets or sets additional root attributes.</summary>
        /// <value>An attribute dictionary. The default is <see langword="null"/>.</value>
        /// <remarks>Typed parameters such as <see cref="Id"/>, <see cref="Role"/> and the ARIA parameters win over the same keys here; <c>class</c> and <c>style</c> are merged.</remarks>
        [Parameter]
        [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Blazor requires a setter for [Parameter] dictionaries.")]
        public Dictionary<string, object>? HtmlAttributes { get; set; }

        /// <summary>Gets or sets the optional structural header fragment.</summary>
        /// <value>A <see cref="RenderFragment"/>. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? HeaderTemplate { get; set; }

        /// <summary>Gets or sets the body fragment.</summary>
        /// <value>A <see cref="RenderFragment"/>. The default is <see langword="null"/>; a non-null value takes precedence over <see cref="ChildContent"/>.</value>
        [Parameter]
        public RenderFragment? ContentTemplate { get; set; }

        /// <summary>Gets or sets the optional structural footer fragment.</summary>
        /// <value>A <see cref="RenderFragment"/>. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? FooterTemplate { get; set; }

        /// <summary>Gets or sets body content used when <see cref="ContentTemplate"/> is null.</summary>
        /// <value>A <see cref="RenderFragment"/>. The default is <see langword="null"/>.</value>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>Occurs before a component-originated opening request; the request may be canceled.</summary>
        /// <value>The callback. The default is an unassigned callback.</value>
        [Parameter]
        public EventCallback<PopupOpeningEventArgs> Opening { get; set; }

        /// <summary>Occurs after content is mounted, positioned, and the entry motion completes.</summary>
        /// <value>The callback. The default is an unassigned callback.</value>
        [Parameter]
        public EventCallback<PopupOpenedEventArgs> Opened { get; set; }

        /// <summary>Occurs before a component-originated close request; the request may be canceled.</summary>
        /// <value>The callback. The default is an unassigned callback.</value>
        [Parameter]
        public EventCallback<PopupClosingEventArgs> Closing { get; set; }

        /// <summary>Occurs after the exit motion and content-lifetime policy complete.</summary>
        /// <value>The callback. The default is an unassigned callback.</value>
        [Parameter]
        public EventCallback<PopupClosedEventArgs> Closed { get; set; }

        /// <summary>Occurs after successful positioning when the requested and resolved placement pair changes, including the first successful position.</summary>
        /// <value>The callback. The default is an unassigned callback.</value>
        /// <remarks>Pixel-only movement, repeated identical calculations, failed positioning, and closed-state changes do not raise this event.</remarks>
        [Parameter]
        public EventCallback<PopupPositionChangedEventArgs> PositionChanged { get; set; }

        #endregion
    }
}
