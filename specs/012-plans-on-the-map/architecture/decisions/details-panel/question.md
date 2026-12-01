# D6: Where does the details panel for palette-added and code items go?

## Decision (2026-12-01)

**A. Docked panel.**

## What this decision is solving

The request says items dragged from the palette get their details filled in "in a side panel"
(OQ5), and code items, which have no dialog today, are edited there too (request 3.2.1 to 3.2.3).
The desktop's conventions say anything that needs input opens a modal dialog, so **no option can
follow the conventions** and also meet the request.

| Today | Where |
|---|---|
| "Anything that needs input opens a modal dialog owned by the main window" | `docs/architecture/components/vizarchitect-app-desktop/conventions.md:137` |
| Dialogs keep themselves open with the reason when Core refuses a change | same doc, same rule |
| The main window docks the menu and banner at the top and the map fills the rest | `src/Apps/VizArchitect.App.Desktop/Views/MainWindow.axaml:14` |

## What's fixed no matter which option

- The change list is a collapsible side panel (the request says so); this decision is only about
  the **details** panel.
- The details panel is non-modal, bound to a `PlanItemDetailsViewModel` that changes the system only
  through `IOpenSystem`, and shows Core's `DomainRuleException` message under its fields, like a
  dialog does today.
- Today's dialogs (component, build unit, external system, rename) stay as they are and, under a
  plan, change the plan.

## The question

> "Should the details panel be docked beside the map, or float next to the item it edits?"

## Why it matters

Both options break the desktop rule that input happens in modal dialogs, so the conventions doc
gets an exception either way. The choice decides how much of the map stays visible while planning,
and how the panel works with the change list, which is already a side panel.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| A. Docked panel | [docked-panel.md](docked-panel.md) | A collapsible panel docked on the right; the change list docks on the left. It shows the selected planned item's details. | "Anything that needs input opens a modal dialog" |
| B. Floating card | [floating-card.md](floating-card.md) | A card drawn on the map next to the selected item, moving with it, closed with Escape or by clicking away. | "Anything that needs input opens a modal dialog"; also "views hold no product logic" gets harder, since the map canvas has to place and hit-test the card |

## Recommendation

**A. Docked panel.** It breaks only the modal-dialog rule, uses the same docking as the change list
(an Avalonia `DockPanel`, like the banner today), and stays out of the custom map canvas. B would be
better on small screens, where two docked panels leave little room for the map.
