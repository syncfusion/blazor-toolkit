# `SfPopup` API reference

This guide reflects the current public surface in
`src/Components/Popups/Popup/SfPopup.razor.Members.cs`,
`SfPopup.razor.Methods.cs`, `PopupModels.cs`, `PopupEventArgs.cs`,
`PopupEnumerations.cs`, and `SfPopupHost.razor.cs`. `PopupRenderMode` means a
DOM destination; it is not the Blazor Server/WASM/Auto render mode.

## Visibility and anchor

| Parameter | Type | Default | Description |
|---|---|---|---|
| `Visible` | `bool` | `false` | Current open state. |
| `VisibleChanged` | `EventCallback<bool>` | — | Notifies the state owner of requested visibility changes. |
| `Anchor` | `PopupAnchor?` | `null` | Element, selector, client-point, virtual rectangle, or viewport geometry. Null uses viewport geometry. |
| `Placement` | `PopupPlacement` | `Auto` | Requested placement relative to the anchor or viewport. |
| `Distance` | `double` | `0` | Placement-relative gap in CSS pixels. Positive moves away from the anchor along the main axis; negative moves toward it. `Center` ignores it. |
| `OffsetX`, `OffsetY` | `double` | `0` | Physical shifts in CSS pixels, positive right/down; composed with `Distance` before collision resolution. |

`PopupAnchor` is immutable and exposes these factories:

| Factory | Use |
|---|---|
| `FromElement(ElementReference)` | Connected Blazor element; preferred for a local trigger. |
| `FromSelector(string)` | Existing document element; selector must be non-empty and resolve to exactly one element. |
| `FromClientPoint(double clientX, double clientY)` | Pointer/context-menu position in client-space CSS pixels. |
| `FromVirtualRectangle(PopupRectangle)` | Caret, text selection, or other virtual client-space geometry. |
| `Viewport()` | Explicit viewport anchor. |

`PopupRectangle` is `readonly record struct PopupRectangle(double X, double Y,
double Width, double Height)`. Width and height must be finite and
non-negative. Point and rectangle values are snapshots; replace `Anchor` when
their geometry changes.

## Placement and sizing

| Parameter | Type | Default | Description |
|---|---|---|---|
| `Collision` | `PopupCollision` | `FlipFit` | `None`, `Flip`, `Fit`, or `FlipFit`. |
| `CollisionBoundary` | `PopupCollisionBoundary` | `Viewport` | `Viewport` or `ClippingAncestors` intersected with the viewport. |
| `WidthMode` | `PopupWidthMode` | `Intrinsic` | `Intrinsic`, `MatchAnchor`, or `AtLeastAnchor`. |
| `Width`, `Height` | `string?` | `null` | Explicit CSS dimensions. |
| `MinWidth`, `MinHeight` | `string?` | `null` | CSS minimum dimensions. |
| `MaxWidth`, `MaxHeight` | `string?` | `null` | CSS maximum dimensions; max constraints apply before collision measurement. |

An explicit `Width` takes precedence over `WidthMode`. `PopupPlacement.Auto`
resolves to `BottomStart` for an element-like anchor and `Center` for a
viewport anchor. `Start` and `End` are logical for top/bottom placements and
follow inherited direction. CSS size values containing unsafe declaration
fragments (including semicolons, braces, `url(`, or `expression(`) are
rejected and logged instead of being written to the popup style.

The requested and flipped candidate positions both include side-relative
`Distance` and physical offsets. `FlipFit` retains the outward gap when the
boundary permits; fitting may reduce that gap only when necessary to keep the
popup inside the selected boundary.

## Content

| Parameter | Type | Default | Description |
|---|---|---|---|
| `HeaderTemplate` | `RenderFragment?` | `null` | Optional structural header. |
| `ContentTemplate` | `RenderFragment?` | `null` | Optional body; takes precedence over `ChildContent` when non-null. |
| `FooterTemplate` | `RenderFragment?` | `null` | Optional structural footer. |
| `ChildContent` | `RenderFragment?` | `null` | Body fallback when `ContentTemplate` is null. |

Null slots do not create wrappers; an empty but non-null fragment does. The
component does not parse content strings as HTML.

## Destination, lifetime, and dismissal

| Parameter | Type | Default | Description |
|---|---|---|---|
| `RenderMode` | `PopupRenderMode` | `Inline` | `Inline`, `DocumentBody`, or `Host`; fixed for one open lifetime. |
| `HostId` | `string?` | `null` | Required to resolve a `Host` destination. |
| `ContentMode` | `PopupContentMode` | `DestroyOnClose` | `DestroyOnClose`, `KeepMounted`, or `Lazy`. |
| `ShowBackdrop` | `bool` | `false` | Renders the backdrop and enables modal focus containment. |
| `DismissOnOutsideClick` | `bool` | `false` | Enables outside/backdrop pointer dismissal. |
| `CloseOnEscape` | `bool` | `true` | Enables Escape dismissal; only the topmost Popup receives the key. |

`SfPopupHost` parameters:

| Parameter | Type | Description |
|---|---|---|
| `Id` | `string` | Unique stable host id. |
| `RenderToBody` | `bool` | `true` marks the unique body host used by `DocumentBody`. |
| `CssClass` | `string?` | Additional host class. |
| `HtmlAttributes` | `Dictionary<string, object>?` | Additional host attributes. |

## Animation

`ShowAnimation` and `HideAnimation` each accept a `PopupAnimationSettings`
record with `Effect` (`PopupAnimationEffect`), `Duration` (milliseconds), and
`Delay` (milliseconds). Both default to `None`, 0 ms, 0 ms. Effects are
`None`, `Fade`, `Scale`, `FadeScale`, `SlideTop`, `SlideBottom`, `SlideLeft`,
and `SlideRight`. Negative duration/delay are normalized to zero with a
diagnostic. Reduced-motion preferences and Toolkit-wide animation settings
are respected.

## Consumer semantics and root attributes

| Parameter | Type | Description |
|---|---|---|
| `Role` | `string?` | Defaults to `dialog`; override for the semantic pattern. |
| `InitialFocusBehavior` | `InitialFocusBehavior` | Defaults to `Automatic`; `None` suppresses automatic focus movement. |
| `InitialFocusTarget` | `ElementReference` | Optional target used only when connected, focusable, and inside the popup. Invalid targets are ignored; `Automatic` focuses the first eligible descendant, then uses modal-root or non-modal-preserve fallback when none exists. |
| `AriaLabel`, `AriaLabelledBy`, `AriaDescribedBy` | `string?` | Consumer-supplied accessible name and description. |
| `Id` | `string?` | Root id; a stable generated id is used if omitted. |
| `CssClass`, `Style` | `string?` | Additional root classes and CSS declarations. |
| `HtmlAttributes` | `Dictionary<string, object>?` | Additional root attributes; component-owned attributes retain precedence. |

With `Automatic`, an invalid, disconnected, or external target is never
focused: the first eligible in-popup descendant receives focus. If there is no
such descendant, a modal popup focuses its root with a temporary programmatic
tab stop, while a non-modal popup leaves current focus untouched. `None` leaves
all initial focus movement to the consumer. Eligible close-time focus
restoration, modal containment, and the popup stack remain active independently.

## Events

| Event | Argument | Behavior |
|---|---|---|
| `Opening` | `PopupOpeningEventArgs` | Before component-originated opening; set `Cancel` to reject. |
| `Opened` | `PopupOpenedEventArgs` | After mount, positioning, and show motion. |
| `Closing` | `PopupClosingEventArgs` | Before component-originated close; set `Cancel` to reject; includes `Reason`. |
| `Closed` | `PopupClosedEventArgs` | After hide motion and content-lifetime handling; includes `Reason`. |
| `PositionChanged` | `PopupPositionChangedEventArgs` | After successful positioning when the requested/resolved placement pair changes. |

`PopupOpeningEventArgs.Cancel` and `PopupClosingEventArgs.Cancel` cancel their
component-originated request. `PopupClosingEventArgs.Reason` and
`PopupClosedEventArgs.Reason` use `Programmatic`, `Escape`, `OutsideClick`,
`BackdropClick`, `ParentClosed`, or `Navigation`.
`PopupPositionChangedEventArgs` carries `RequestedPlacement` and
`ResolvedPlacement`; the resolved value is concrete, never `Auto`. A
parent-supplied `Visible` value remains authoritative; child cancellation
applies to component-originated requests.

## Methods

| Method | Behavior |
|---|---|
| `ShowAsync(CancellationToken = default)` | Requests opening through the normal lifecycle. |
| `HideAsync(PopupCloseReason = Programmatic, CancellationToken = default)` | Requests closing through the normal lifecycle. |
| `ToggleAsync(CancellationToken = default)` | Requests the opposite of the committed or pending visibility state. |
| `UpdatePositionAsync(CancellationToken = default)` | Coalesces a position update while open; no-op while closed. |

