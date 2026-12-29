# SfTab

`SfTab<TItem>` shows related content in panels. One `role="tablist"` holds one
`role="tab"` per visible tab; every tab has a `role="tabpanel"` shell, so
`aria-controls` and `aria-labelledby` always resolve. The authoritative contract
is `.github/specs/Tab/API.md`.

## Item sources

Use declarative children or data-bound `Items`. Supplying both throws.

```razor
<SfTab TItem="object" AriaLabel="Settings">
    <SfTabItem Id="general" Header="General">General settings</SfTabItem>
    <SfTabItem Id="privacy" Header="Privacy" Disabled="true">Privacy settings</SfTabItem>
</SfTab>

<SfTab Items="_docs" AriaLabel="Documents"
       ItemKey="@(d => d.Id)" HeaderSelector="@(d => d.Title)"
       @bind-SelectedItem="_current">
    <ContentTemplate Context="doc">@doc.Body</ContentTemplate>
</SfTab>
```

- Selectors win over `*Field` names. Prefer selectors: field names use reflection.
- Identity is `SfTabItem.Id` or the `ItemKey` result. Duplicates throw.
- IDs are `{Id or tab-n}-tab-{identity}` and `{Id or tab-n}-panel-{identity}`.
  They are the same in prerender and after hydration.

## Selection

- Event order: `Selecting` (cancellable) → state → bind callback → `Selected`.
- Arrow keys, Home and End move focus only. Enter or Space selects (manual activation).
- Selecting the selected tab again does nothing.
- A controlled value that names a missing, disabled or hidden tab is moved to the
  first enabled tab. The bind callback runs once; `Selecting` and `Selected` do not run.
- Precedence: controlled binding, then URL, then stored state, then the first enabled tab.

## Close, pin and reorder

| Parameter | Adds |
|---|---|
| `AllowClose` | A "Close {header}" button beside each closable tab, the Delete key, `CloseAsync`, `CloseItemAsync` |
| `AllowPin` | A pin toggle, `PinAsync`; pinned tabs lead. The toggle shows the pinned state; a pin marker appears in the header only when a pinned tab has no toggle |
| `AllowReorder` | Drag and drop, Alt+Shift+Arrow, `ReorderAsync`; moves stay inside the pin group |

Shift+F10 on a tab opens its actions menu. The component never changes your
collection. A closed tab stays hidden until you remove it from your model or call
`ReopenAsync(id)`.

## Overflow

`OverflowMode` is `Auto` (default), `Scroll` or `Popup`. `Auto` scrolls when the
header strip is at least 256 CSS px wide and uses the "More tabs" menu below that.
The More tabs button uses the same `e-more-horizontal-1` glyph as SfToolbar and SfAppBar.

- The **More tabs** menu is hosted in an `SfPopup` (inline, fixed position) anchored to the More
  tabs button, with `Collision="FlipFit"` and a 4px gap. It flips to the other side when there is
  no room and is not clipped by an ancestor with `overflow: hidden` or `auto`. SfPopup handles
  outside presses; the tab keeps the `role="menu"` items, Up/Down/Home/End and focus moves, and
  returns focus to the button on Escape or an outside press. Its placement follows `Orientation`
  (see below).
- The **Shift+F10 actions** menu is not an SfPopup: `tab.js` places it with `position: fixed`
  under its tab.

Static SSR renders all headers with no overflow control. Changing `OverflowMode`,
`HeaderStyle` or `Orientation` at run time measures the strip again.

## Orientation

`Orientation` (`TabOrientation`) places the headers: `Top` (default), `Bottom`, `Left` or `Right`.

```razor
<SfTab TItem="object" AriaLabel="Project" Orientation="TabOrientation.Left" style="block-size: 320px;">
    <SfTabItem Id="overview" Header="Overview">…</SfTabItem>
    <SfTabItem Id="schedule" Header="Schedule">…</SfTabItem>
</SfTab>
```

| Orientation | Layout | `aria-orientation` | Focus keys | More tabs menu (LTR / RTL) |
|---|---|---|---|---|
| `Top` | Horizontal headers above the panels | `horizontal` | Left/Right (mirrored in RTL) | `BottomEnd` / `BottomEnd` |
| `Bottom` | Horizontal headers below the panels, indicator on the top edge | `horizontal` | Left/Right (mirrored in RTL) | `TopEnd` / `TopEnd` |
| `Left` | Vertical headers on the start side | `vertical` | Up/Down | `RightStart` / `LeftStart` |
| `Right` | Vertical headers on the end side | `vertical` | Up/Down | `LeftStart` / `RightStart` |

- Root classes: `e-tab-top`, `e-tab-bottom`, `e-tab-left`, `e-tab-right`, plus `e-tab-vertical` for
  Left and Right. Static SSR renders the classes and `aria-orientation` without JavaScript.
- Left and Right are logical sides: in RTL, `Left` sits on the physical right.
- Vertical tabs: Up/Down move focus and wrap; Left/Right do nothing; Home/End, Enter/Space and
  Delete work as usual; Alt+Shift+Up/Down reorders. `Scroll` mode scrolls the strip up and down
  and the scroll buttons point up and down; `Popup` and `Auto` use the block size.
- A vertical tab overflows only within a block size: give the tab (`Height` or a style) or its
  container a fixed height. The tab is capped at `max-block-size: 100%` of its container.
- Changing `Orientation` at run time keeps the selected tab, pins, mounted panels and focus,
  re-measures the strip and closes an open More tabs menu.
- An undefined enum value is treated as `Top`.

## Appearance

- `HeaderStyle` is `Default`, `Fill` or `Background`, in every `Orientation`. Vertical tabs show
  the indicator on the edge next to the panels.
- Fluent light is the default. Dark comes from `e-dark-mode` on the tab or an ancestor, for
  example through `SfThemeRoot`. The operating system's colour scheme is not used.
- Restyle with the `--e-tab-*` custom properties on the tab or a wrapper. Isolated CSS cannot be
  reached from your stylesheet in any other way.
- Disabled tabs use the theme's disabled text colour and a not-allowed cursor, with no
  strikethrough.
- The pin button uses the `e-toolkit-icons` font: `e-pin` (U+E923) and `e-unpin` (U+E924).
- Windows High Contrast / Forced Colors: enabled tabs use `ButtonText` on `Button`; an unselected
  hovered tab uses `Highlight` with `HighlightText`; selected tabs and their action group use
  `Canvas` with `CanvasText` and a `CanvasText` bottom indicator. Disabled tabs use `GrayText` on
  `Canvas`. Keyboard focus shows a 2px `Highlight` outline. Overflow menus use `Canvas` and
  `CanvasText`, with `Highlight` and `HighlightText` for hovered or focused items. Drag targets use
  `Highlight`; hovered header controls use `Highlight` with `HighlightText`; disabled header
  controls use `GrayText`. The close control has `forced-color-adjust: none`.

## Panels

- `LoadOnDemand="true"` (default) mounts a panel's content when it is first selected.
- `KeepAlive="true"` keeps visited panels mounted (and hidden); it never mounts
  unvisited panels.
- Touch swipe on the panel selects the next or previous enabled tab when the
  gesture is at least 48 CSS px and mostly horizontal. It never wraps.

## URL and persistence

- `UrlBinding="Hash"` replaces the fragment with the tab ID. `Query` needs
  `UrlParameterName` and keeps other values and the fragment.
- `StatePersistence="Session"` or `Local` needs `PersistenceKey`. Only the tab ID
  is stored. Storage errors raise `PersistenceFailed`.
- Controlled selection writes neither the URL nor storage.

## Public methods

- `SelectAsync(int index)` selects an enabled visible tab and writes URL state when
  URL binding is active.
- `FocusAsync()` moves focus to the tab list's roving tab stop.
- `CloseAsync(int index)` and `CloseItemAsync(TItem item)` close an eligible tab.
- `ReopenAsync(string itemId)` restores a closed tab.
- `PinAsync(string itemId, bool isPinned)` applies a pin state.
- `ReorderAsync(string itemId, int newIndex)` moves a tab within its pin group.
- `ScrollToAsync(string itemId)` scrolls an overflowed tab into view.
