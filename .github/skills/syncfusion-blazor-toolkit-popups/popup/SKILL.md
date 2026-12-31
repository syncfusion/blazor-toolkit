---
license: MIT
name: syncfusion-blazor-toolkit-popup
description: >
  Implement Syncfusion Blazor Toolkit SfPopup, an accessible anchored surface.
  USE FOR: custom flyouts, filter panels, suggestion lists, context menus,
  anchor and placement configuration, collision handling, popup render
  destinations, content lifetime, templates, dismissal, and show/hide animation.
  DO NOT USE FOR: modal confirmations or form dialogs (use the Dialog skill),
  brief hover/focus help (use the Tooltip skill), or application-specific
  menus requiring their own selection and keyboard semantics.
compatibility: ".NET 8+, render-modes: Server, WebAssembly, Auto; Static SSR renders without interactivity"
metadata:
  author: "Syncfusion Inc"
  version: "1.0.0"
---

# Syncfusion Blazor Toolkit: Popup (`SfPopup`)

`SfPopup` is a shared positioning/lifecycle component whose root defaults to
`role="dialog"`. Use it for custom floating content when the application owns
the trigger and interaction model. Override `Role` for tooltip, menu, listbox,
or other patterns; the base does not implement their pattern-specific keys.

## Core rules

1. **Choose by interaction semantics.** Use `SfDialog` for modal or modeless
   dialog windows and `SfTooltip` for brief hover/focus help. Use `SfPopup` for
   an application-specific anchored surface.
2. **Control visibility as state.** Use `@bind-Visible`, or supply both
   `Visible` and `VisibleChanged`. A `Visible` parameter without a state owner
   does not provide two-way binding. Component-originated `ShowAsync`,
   `HideAsync`, and `ToggleAsync` requests follow the same lifecycle.
3. **Choose an explicit anchor for anchored content.** Use
   `PopupAnchor.FromElement` for a trigger, `FromSelector` for a unique existing
   element, `FromClientPoint` for a context-menu pointer, or
   `FromVirtualRectangle` for caret/selection geometry. Null and
   `PopupAnchor.Viewport()` position relative to the viewport.
4. **`PopupRenderMode` is a DOM destination, not a Blazor render mode.**
   `Inline` needs no host. `DocumentBody` needs exactly one
   `<SfPopupHost RenderToBody="true">` per Blazor root. `Host` uses a unique
   `HostId` and a matching local host.
5. **Supply the accessible name and trigger semantics.** Set `AriaLabel` or
   `AriaLabelledBy`; provide an accessible trigger with `aria-expanded` and
   `aria-controls`. Override `Role` when the content is not a dialog.
6. **Focus and modal behavior.** `InitialFocusBehavior.Automatic` is the
   default: a connected, focusable `InitialFocusTarget` inside the popup is
   used, otherwise the first eligible descendant receives focus. If none
   exists, a modal popup focuses its root and a non-modal popup preserves
   focus. Disconnected, outside, and otherwise invalid targets follow the same
   fallback; `InitialFocusBehavior.None` suppresses automatic focus movement.
   Focus restores to the invoker on an eligible close. `ShowBackdrop` defaults
   to `false`; when enabled it activates `aria-modal`, background inertness,
   and modal Tab containment. Outside-click dismissal remains separately
   configurable. `CloseOnEscape` defaults to `true` and is handled by the
   topmost popup.
7. **Separate anchor gap from physical shifts.** `Distance` defaults to zero
   and moves away from the anchor along the placement main axis when positive;
   a flip retains that outward gap. `OffsetX` and `OffsetY` remain physical
   pixel shifts (positive right/down). `Center` ignores `Distance`.
8. **Use separate enter and exit settings.** `ShowAnimation` and
   `HideAnimation` each accept `PopupAnimationSettings` with an effect, duration,
   and delay. `PopupAnimationEffect.None` with zero timing is the default.

## Minimal anchored popup

```razor
@using Syncfusion.Blazor.Toolkit

<button @ref="_trigger"
        type="button"
        aria-expanded="@(_visible ? "true" : "false")"
        aria-controls="help-popup"
        @onclick="() => _visible = !_visible">
    Workspace actions
</button>

<SfPopup Id="help-popup"
         @bind-Visible="_visible"
         Anchor="@PopupAnchor.FromElement(_trigger)"
         Placement="PopupPlacement.BottomStart"
         Collision="PopupCollision.FlipFit"
         CloseOnEscape="true"
         Role="region"
         AriaLabel="Workspace actions">
    <ChildContent>
        <p>Review recent activity and manage workspace settings.</p>
        <button type="button" @onclick="() => _visible = false">Close</button>
    </ChildContent>
</SfPopup>

@code {
    private ElementReference _trigger;
    private bool _visible;
}
```

For project registration, a body-host example, and the complete setup sequence,
see [getting started](../references/popup-getting-started.md).

## API and implementation guide

| Need | Read |
|---|---|
| Parameters, defaults, value types, events, methods, host | [API reference](references/api-reference.md) |
| Anchors, placement, collision, sizing, templates, lifetime, render destinations, animation | [Usage patterns](references/patterns.md) |
| First setup and minimal integration | [Getting started](../references/popup-getting-started.md) |
| Component selection and Dialog/Tooltip distinctions | [Popup router](../SKILL.md) |

## Common pitfalls

| Pitfall | Correct approach |
|---|---|
| Using the default dialog role for a tooltip, menu, or picker | Override `Role` with the semantic role appropriate to the derived component. |
| Setting `RenderMode="DocumentBody"` without a body host | Register exactly one body-level `SfPopupHost` in the same Blazor root. |
| Treating `PopupRenderMode` as Server/WASM/Auto | It chooses where Blazor renders the popup in the DOM; configure Blazor interactivity separately. |
| Assuming the backdrop closes the popup | Set `DismissOnOutsideClick="true"`; `ShowBackdrop` only controls the visual layer. |
| Expecting outside dismissal by default | `DismissOnOutsideClick` defaults to `false`; `CloseOnEscape` defaults to `true`. |
| Changing an anchor's geometry without notifying the component | Replace immutable `Anchor` geometry or call `UpdatePositionAsync` while open. |
| Relying on base handling for widget-specific keys | The base handles Escape and modal Tab containment only; implement arrows, typeahead, selection, and activation in the semantic owner. |

**Demo:** `/popups/popup`
