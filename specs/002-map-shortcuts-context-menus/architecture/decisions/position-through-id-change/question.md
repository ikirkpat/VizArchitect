# D2: How does a box keep its spot when its component's ID changes?

## Decision (2026-11-24)

**Changed event says what changed.** `OpenSystem.Changed` carries a `SystemChangedEventArgs` with
the applied change (null after a save or a code location change). `EditComponentChange` exposes
`CurrentId` and `Id`. On reload, the map view model sets the new box's `PreviousKey` to
`CurrentId` when the ID changed, and `MapCanvas` moves the spot over.

## What this decision is solving

Edit and Rename can change a component's ID (request breakdown 8.1, 8.2, OQ7). Boxes are keyed by
the component's ID, so after an ID change the map sees one box disappear and a new one appear. The
box must stay where it was (OQ13).

| Current state | Where |
|---|---|
| A box's key is its component's ID | `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentBoxViewModel.cs:8` |
| `Changed` carries no detail about what changed | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:49`, `:146` |
| `EditComponentChange` knows the old and new ID, privately | `src/Core/VizArchitect.Core/Editing/Changes/EditComponentChange.cs` |
| Screens reload on `Changed`; a command doesn't patch its own screen state from a change's result | `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "Thematic rules" |

## What's fixed

- Positions are kept inside `MapCanvas` (D1). The canvas can't tell an ID change from a remove
  plus an add on its own, so the box view model gets a `PreviousKey` the canvas reads to carry the
  spot over. This decides who knows the old key.
- Box keys stay the component's ID; Core gets no extra "session key" for components.
- The map still reloads every box on `Changed`.

## The question

> "How does the map learn that a box with a new key is the same box as one whose key just went
> away?"

## Why it matters

Getting it wrong makes a box jump to an automatic spot after a rename, breaking OQ13. The
conventions say screens re-read state on `Changed` rather than patching themselves after a
command, which rules out moving the position by hand once the dialog closes.

## Options

| Option | File | Summary |
|---|---|---|
| Remembered by the map view model | [remembered-by-map-view-model.md](remembered-by-map-view-model.md) | Before opening Edit or Rename, the map view model notes which box is being edited. On reload, if that key is gone and one new key appeared, the new box gets `PreviousKey` = the edited key, and the canvas moves the spot over. App only. |
| Changed event says what changed | [changed-event-says-what-changed.md](changed-event-says-what-changed.md) | Core's `Changed` event carries the change that was applied, and `EditComponentChange` exposes its old and new ID. On reload the map view model sets the new box's `PreviousKey` from it, and the canvas moves the spot over. Core and app. |

## Recommendation

**Remembered by the map view model.** Today only the map's own Edit and Rename can change an ID, so
the map already knows which box is being edited; this keeps Core free of a screen-only concern.
Pick "Changed event says what changed" once IDs can change from outside the map (for example, a
plan or a refresh from code), where the map can't know beforehand.
