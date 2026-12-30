---
license: MIT
name: syncfusion-blazor-toolkit-popups
description: >
  Choose and implement Syncfusion Blazor Toolkit popup components.
  USE FOR: routing between SfDialog (modal blocking), SfTooltip (brief
  hover/focus help), and SfPopup (custom anchored surfaces); implementing
  SfPopup flyouts, context menus, suggestion panels, placement, collision,
  render destinations, animation, and accessibility semantics.
  DO NOT USE FOR: implementing a dialog (load syncfusion-blazor-toolkit-dialog
  instead), implementing a tooltip (load syncfusion-blazor-toolkit-tooltip
  instead), or building non-blocking progress overlays (use
  syncfusion-blazor-toolkit-notifications).
metadata:
  author: "Syncfusion Inc"
  version: "1.0.0"   # skill document revision only — not the NuGet package version (package is 2.x)
---

# Syncfusion Blazor Toolkit: Popups (Router)

The popup components have different interaction semantics. Use this router to
choose between modal dialogs, informational tooltips, and custom anchored
popup surfaces. For implementation, open the matching sub-skill.

## Quick Routing

| Requirement | Component | Load |
|---|---|---|
| Confirmation modal (Yes/No) | `SfDialog` | [dialog/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md) |
| Form-in-modal (login, register, settings) | `SfDialog` | [dialog/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md) |
| Alert dialog ("Saved", "Error", "Confirm delete") | `SfDialog` | [dialog/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md) |
| Alert / confirm / prompt driven from code at many call sites | `SfDialogService` + `SfDialogProvider` | [dialog/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md) |
| Help text on an icon button | `SfTooltip` | [tooltip/SKILL.md](tooltip/SKILL.md) |
| Keyboard-shortcut hint ("Ctrl+S") | `SfTooltip` | [tooltip/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/tooltip/SKILL.md) |
| Brief status / validation copy on hover | `SfTooltip` | [tooltip/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/tooltip/SKILL.md) |
| HTML / rich content shown on hover | `SfTooltip` + `ContentTemplate` | [tooltip/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/tooltip/SKILL.md) |
| Custom flyout, filter panel or suggestion list next to a control | `SfPopup` | [popup/SKILL.md](popup/SKILL.md) |
| Context menu surface at the pointer | `SfPopup` + `PopupAnchor.FromClientPoint` | [popup/SKILL.md](popup/SKILL.md) |
| Overflow menu of `SfToolbar`, `SfTab` ("More tabs") or `SfAppBar` | Built in: each hosts its overflow menu in `SfPopup`; no extra popup needed | [syncfusion-blazor-toolkit-navigations](../syncfusion-blazor-toolkit-navigations/SKILL.md) |
| Popup that must escape an `overflow: hidden` container | `SfPopup` + `PopupRenderMode.DocumentBody` + one `SfPopupHost RenderToBody="true"` | [popup/SKILL.md](popup/SKILL.md) |

## Cross-Component Decision Matrix

📄 **Read:** [router/dialog-vs-tooltip-decision-matrix.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/router/dialog-vs-tooltip-decision-matrix.md)

**Read this when:**
- You're not sure which component to use
- You're reviewing someone else's code
- You're refactoring a `SfDialog` that is too heavyweight for its purpose
  (or vice-versa)

It covers lifecycle, ARIA, animation parity, common anti-patterns, and a
decision cheat-sheet.

## Sub-Skills

- [syncfusion-blazor-toolkit-dialog](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md) — `SfDialog`
- [syncfusion-blazor-toolkit-tooltip](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/tooltip/SKILL.md) — `SfTooltip`
- [Popup skill](popup/SKILL.md) — `SfPopup`

## Cross-References to Other Toolkit Skills

- Spinner overlay (full-page / region / modal-blocking): load
  **syncfusion-blazor-toolkit-notifications**
- Button triggers (`<SfButton>` is the most common tooltip/dialog target):
  load **syncfusion-blazor-toolkit-buttons**
- Form inputs inside a dialog (`<EditForm>` validation, etc.):
  load **syncfusion-blazor-toolkit-inputs**

## Don'ts

- Don't use `SfDialog` for a hover-help tooltip — use `SfTooltip` instead
- Don't use `SfTooltip` for a confirmation — use `SfDialog`
- Don't use `SfPopup` for a dialog — it adds no `role="dialog"`, modal semantics or focus trap; use `SfDialog`
- Don't import both `SfDialog` and `SfTooltip` namespaces into the same
  component when you only need one — clarity over completeness

## Next Steps

After reading the decision matrix:
- Building a modal? Open [dialog/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/dialog/SKILL.md).
- Building hover help? Open [tooltip/SKILL.md](https://github.com/syncfusion/blazor-toolkit/blob/main/.github/skills/syncfusion-blazor-toolkit-popups/tooltip/SKILL.md).
- Building an anchored flyout or custom popup surface? Open [popup/SKILL.md](popup/SKILL.md).