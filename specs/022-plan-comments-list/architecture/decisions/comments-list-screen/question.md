# D2: Where does the comments list's screen code live?

## Decision (2026-12-10)

Decided: Own view model ([own-view-model.md](own-view-model.md)).

## What this decision is solving

The Plan changes panel gets a second list. Its state (rows, empty message, reload on notes) and
its view have to live somewhere.

| What exists | Where |
|---|---|
| Change list view model: `IsShown`, `Header`, `IsCollapsed`, `Items`, `Reload()` | `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanChangesViewModel.cs` |
| Panel view: title, collapse toggle, tree | `src/Apps/VizArchitect.App.Desktop/Views/PlanChangesPanel.axaml` |
| Created and reloaded by the map | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:90`, `:1016` |

## Fixed no matter which option

- One collapse toggle (`IsCollapsed`) hides both lists (request Q3).
- Rows read `ThreadList()` (D1) off the UI thread on plan open, `Changed` and `NotesChanged`.
- A row click calls back into `SystemMapViewModel` (like the change list's `jump`).
- Text lives in `MapText`.

## The question

> "Should the comments list be its own view model and user control inside the panel, or be added
> to the change list's view model and view?"

## Why it matters

The desktop conventions group files by kind and say "a new screen adds its view to `Views/`, its
view model to `ViewModels/`", and that shared parts are their own view model with a matching user
control (`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, Thematic Rules and
"Shared fields are their own view model"). Both options fit; they differ in how big
`PlanChangesViewModel` gets and how the two reload rhythms (sync change tree, async notes) mix.

## Options

| Option | File | Summary |
|---|---|---|
| Own view model | [own-view-model.md](own-view-model.md) | `PlanCommentsViewModel` + `PlanCommentsList` user control; `PlanChangesViewModel` holds it as `Comments`. |
| Inside change list | [inside-change-list.md](inside-change-list.md) | Add `Threads` rows and the notes reload to `PlanChangesViewModel` and `PlanChangesPanel.axaml`. |

## Recommendation

**Own view model.** The comments list reloads on different events (notes) and in the background,
while the change list reloads in step with `Changed`; keeping them apart keeps each simple and
separately testable. Putting it inside the change list would be fine if the list stayed tiny and
never grew filters.
