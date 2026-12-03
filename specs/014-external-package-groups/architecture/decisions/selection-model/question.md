# D1: How does a map level hold a selection of many boxes and lines?

## Decision (2026-12-03)

**A. One selection object, amended:** `SelectedBox` and `SelectedLine` are removed entirely, with no read-through properties. Code that acts on one item reads `Selection.SingleBox` / `Selection.SingleLine` from `MapSelection`.

## What this decision is solving

Request 1 and 2 let the selection hold many boxes and lines. It is set by click, CTRL+click
(toggle), a CTRL+drag selection box (replace) and CTRL+SHIFT+drag (add). It is read by the
highlight, the right-click menu, Delete, multi-drag, line highlighting and Center on selection.
Selected items that stop being shown stay selected (request 1.5).

| Today | Where |
|---|---|
| A level holds one `SelectedBox` or one `SelectedLine`, never both | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:21-30`, `:771-789` |
| Changing either re-raises the menus and ~10 commands' CanExecute | `MapLevelViewModel.cs:814-829` |
| The canvas sets `SelectedBox` on every press | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:355-359` |
| Reloads keep the selection by key | `MapLevelViewModel.cs:718-748` |
| Highlight: `LookOf` and `LineLookOf` compare with the one selected item | `Map/MapCanvas.Links.cs:100-144` |

## What's fixed no matter which option

- Selection is screen state on the level's view model, never sent to Core.
- Items are kept by key, so they survive reloads and hiding (request 1.5); actions use only the
  selected items that are shown now.
- Hit-testing a selection box ("fully inside, shown, every open depth") is plain math in `Map/`
  (`BoxPlacements.BoxesInside`), unit tested.
- The canvas reads `KeyModifiers` and turns pointer input into level calls; it decides nothing else.

## The question

> "Should the level keep one selection object that replaces `SelectedBox` and `SelectedLine`, or
> keep those two and add lists beside them?"

## Why it matters

The desktop conventions say selection and remove commands live on the level and that the canvas
only draws and turns input into calls
([conventions](../../../../../docs/architecture/components/vizarchitect-app-desktop/conventions.md)).
Both options follow that. The difference is how many places can disagree about what's selected,
and how much existing code changes.

## Options

| Option | File | Summary |
|---|---|---|
| A. One selection object | [selection-object.md](selection-object.md) | New `MapSelection` (box keys + lines) replaces `SelectedBox`/`SelectedLine`; `SelectedBox` becomes a read of "the one selected box, if exactly one". |
| B. Lists beside the single fields | [lists-beside.md](lists-beside.md) | Keep `SelectedBox`/`SelectedLine` as the "primary" item; add `ExtraSelectedBoxes`/`ExtraSelectedLines`. |

## Recommendation

**A. One selection object.** One source of truth for what's selected means the highlight, menu,
Delete and drag can't disagree, and the toggle/replace/add rules live in one tested class. B
changes less code today but leaves two places to keep in step for every new action. B would be
better only if multi-select were a short-lived experiment.
