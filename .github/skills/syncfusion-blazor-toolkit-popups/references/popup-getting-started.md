# SfPopup: getting started

`SfPopup` is the Toolkit's accessible popup surface for anchored flyouts, filter panels, suggestion lists and other custom floating content. It defaults to `role="dialog"` (override `Role` for another pattern), positions content relative to an anchor, resolves collisions, manages focus entry/restoration, and enables `aria-modal`, background inertness, and modal Tab containment when `ShowBackdrop` is true. It does not add application-specific keyboard navigation; the consumer supplies that.

Use `SfDialog` for a dialog and `SfTooltip` for hover help. Use `SfPopup` for a custom surface such as a flyout, a filter panel or a suggestion list.

## 1. Register the Toolkit

`Program.cs` registers the Toolkit once. This also registers the service that `SfPopup` uses.

```csharp
builder.Services.AddSyncfusionBlazorToolkit();
```

## 2. Add the body host (only for `RenderMode.DocumentBody`)

A popup that must escape a clipping container renders at document-body level. Put one body host in the application shell, for example at the end of `MainLayout.razor`:

```razor
<SfPopupHost Id="popup-body" RenderToBody="true" />
```

There must be exactly one host with `RenderToBody="true"` in each Blazor root. A missing or duplicate host rejects the interactive open and logs a diagnostic; the popup never falls back to another destination. `RenderMode.Inline` (the default) needs no host. `RenderMode.Host` uses a local `<SfPopupHost Id="...">` selected by `HostId`.

## 3. Open a popup next to a button

```razor
@using Syncfusion.Blazor.Toolkit

<button type="button"
        @ref="trigger"
        aria-expanded="@(visible ? "true" : "false")"
        aria-controls="shortcuts-popup"
        @onclick="() => visible = true">
    Keyboard shortcuts
</button>

<SfPopup @bind-Visible="visible"
         Id="shortcuts-popup"
         Anchor="@PopupAnchor.FromElement(trigger)"
         Placement="PopupPlacement.BottomStart"
         Collision="PopupCollision.FlipFit"
         RenderMode="PopupRenderMode.DocumentBody"
         CloseOnEscape="true"
         Role="region"
         AriaLabel="Keyboard shortcuts">
    <ChildContent>
        <p><kbd>Ctrl</kbd>+<kbd>S</kbd> saves the document.</p>
        <button type="button" @onclick="() => visible = false">Close</button>
    </ChildContent>
</SfPopup>

@code {
    private ElementReference trigger;
    private bool visible;
}
```

## Things to know

- Open and close with `@bind-Visible`, or call `ShowAsync`, `HideAsync`, and `ToggleAsync` from a component reference. `UpdatePositionAsync` requests a coalesced position refresh while open.
- The anchor can be an element, a CSS selector (`PopupAnchor.FromSelector`), a client point for context menus (`PopupAnchor.FromClientPoint`), a virtual rectangle or the viewport.
- Placement, flip and fit are calculated in the browser after render. `PopupRenderMode` selects a DOM destination; it is unrelated to Blazor's Server, WebAssembly, Auto, or static render modes. In Static SSR, visible content renders in normal document flow without interactive positioning or dismissal.
- Give the popup an accessible name (`AriaLabel` or `AriaLabelledBy`) and override the default role when its content is not a dialog.
- `CloseOnEscape` defaults to `true`; `DismissOnOutsideClick` and `ShowBackdrop` default to `false`. Enabling `ShowBackdrop` activates full modal semantics but does not enable outside dismissal.
- See [the Popup skill](../popup/SKILL.md), its [API reference](../popup/references/api-reference.md), and [advanced patterns](../popup/references/patterns.md). Live demos are on the samples page `/popups/popup`.
