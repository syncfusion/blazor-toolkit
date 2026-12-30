# `SfPopup` usage patterns

## Anchors and placement

Use an `ElementReference` for a trigger rendered by the same component:

```razor
<button @ref="_trigger" @onclick="() => _visible = true">Open actions</button>
<SfPopup @bind-Visible="_visible"
         Anchor="@PopupAnchor.FromElement(_trigger)"
         Placement="PopupPlacement.BottomStart">
    <ChildContent>Actions</ChildContent>
</SfPopup>

@code {
    private ElementReference _trigger;
    private bool _visible;
}
```

Other sources:

- `PopupAnchor.FromSelector("#unique-target")` resolves a unique current
  document element.
- `PopupAnchor.FromClientPoint(args.ClientX, args.ClientY)` supports a context
  menu at a pointer location.
- `PopupAnchor.FromVirtualRectangle(rectangle)` supports caret or selection
  geometry. Supply a replacement `Anchor` when a snapshot changes.
- `PopupAnchor.Viewport()` or `null` uses viewport geometry.

`Auto` chooses `BottomStart` for anchored popups and `Center` for viewport
popups. Use `Collision` to choose no adjustment, flip, fit, or flip-then-fit.
Use `Distance` for an anchor-relative gap: positive values move away on the
placement main axis, negative values move toward the anchor, and a flipped
placement keeps the same outward gap. `OffsetX` and `OffsetY` are independent
physical shifts (positive right/down); `Center` ignores `Distance`.
`CollisionBoundary="ClippingAncestors"` intersects the anchor's actual clipping
ancestors with the viewport. Inline rendering remains subject to ancestor
clipping; use a different render destination when the popup must escape it.

`WidthMode` supports intrinsic content width, matching an anchor's width, or
using at least the anchor's width. Viewport-anchor dimensions are viewport
geometry, so width modes can result in viewport-scale widths. Set explicit
`Width` when a design calls for a fixed width; it takes precedence over
`WidthMode`.

## Body-level or named host rendering

`PopupRenderMode` is separate from Blazor's interactive Server, WebAssembly,
Auto, or static modes. `Inline` is the default. To render at document-body
level, register one body host per Blazor root:

```razor
@* MainLayout.razor, near the end of the layout *@
<SfPopupHost Id="popup-body" RenderToBody="true" />
```

```razor
<SfPopup RenderMode="PopupRenderMode.DocumentBody"
         Anchor="@PopupAnchor.FromElement(_trigger)"
         @bind-Visible="_visible">
    <ChildContent>Content that must escape an inline clipping container.</ChildContent>
</SfPopup>
```

Use `RenderMode="PopupRenderMode.Host"` and a unique `HostId` when the popup
should render through a local `<SfPopupHost Id="...">`. Missing or ambiguous
hosts reject the interactive open and produce a diagnostic rather than
silently falling back. Destination is resolved for each open and remains fixed
until that open lifetime ends; changing `RenderMode` or `HostId` while open
takes effect on a subsequent open.

## Content lifetime

| Mode | Content lifecycle |
|---|---|
| `DestroyOnClose` | Default. Creates content when opened and destroys it after the hide transition. |
| `KeepMounted` | Creates at initial render and retains hidden content after close. |
| `Lazy` | Creates on first successful open, then retains hidden content after close. |

Retained hidden content is hidden and inert. Pick retention only when child
component state must survive closing.

Closing a parent also closes its open popup descendants. A navigation-driven
close is forced and skips the normal cancellable close request and hide motion.

## Structural templates

Use the structural slots for consistent popup layout:

```razor
<SfPopup @bind-Visible="_visible" Anchor="@PopupAnchor.FromElement(_trigger)">
    <HeaderTemplate><h2>Filter results</h2></HeaderTemplate>
    <ContentTemplate><FilterFields /></ContentTemplate>
    <FooterTemplate><button @onclick="() => _visible = false">Apply</button></FooterTemplate>
</SfPopup>
```

`ContentTemplate` takes precedence over `ChildContent`, including when the
template is intentionally empty. Header/footer wrappers appear only when their
template is non-null.

## Dismissal and animation

Escape and outside click are opt-in. The visual backdrop is independent:

```razor
<SfPopup @bind-Visible="_visible"
         ShowBackdrop="true"
         DismissOnOutsideClick="true"
         CloseOnEscape="true"
         ShowAnimation="@_show"
         HideAnimation="@_hide">
    <ChildContent>Review the requested action.</ChildContent>
</SfPopup>

@code {
    private readonly PopupAnimationSettings _show = new()
    {
        Effect = PopupAnimationEffect.FadeScale,
        Duration = 180
    };

    private readonly PopupAnimationSettings _hide = new()
    {
        Effect = PopupAnimationEffect.Fade,
        Duration = 140
    };
}
```

`ShowBackdrop` alone does not close on backdrop press or make the surface modal.
With `DismissOnOutsideClick`, backdrop presses report
`PopupCloseReason.BackdropClick`; other outside presses report
`PopupCloseReason.OutsideClick`. Respect reduced-motion and Toolkit-wide
animation settings.

## Visibility events and programmatic methods

Use `@bind-Visible` for owner-controlled state. `ShowAsync`, `HideAsync`,
`ToggleAsync`, and dismissal requests use the same event pipeline. `Opening`
and `Closing` are cancellable before component-originated changes;
`Opened` follows positioning and entry animation; `Closed` follows exit
animation and lifetime handling. Use `PositionChanged` for requested/resolved
placement updates, not for pixel-by-pixel geometry changes.

Call `UpdatePositionAsync` after external geometry changes that are not
observed automatically. The component coalesces repeated requests while open.

## Initial focus ownership

`InitialFocusBehavior.Automatic` is the default. A valid connected,
focusable `InitialFocusTarget` inside the popup wins; otherwise the first
eligible descendant is focused. Invalid, disconnected, or outside targets are
ignored. If no eligible descendant exists, a modal popup focuses its root and
a non-modal popup preserves current focus. Set `InitialFocusBehavior="None"`
when the consumer owns focus movement (as picker-owned popup surfaces do).
Close-time restoration and modal focus containment remain active.
