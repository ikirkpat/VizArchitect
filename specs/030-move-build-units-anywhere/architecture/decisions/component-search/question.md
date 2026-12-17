# D3: Where does the Move to Component… dialog search the components?

## Decision (2026-12-17)

Decided: B. Core's Find, components only.

## What this decision is solving

The Move to Component… dialog works like Find: type part of a name, see matches, pick one
(request 7). It lists the system's components only.

| Where | What's there today |
|---|---|
| `src/Apps/VizArchitect.App.Desktop/ViewModels/FindDialogViewModel.cs:64` | Find asks Core (`IOpenSystem.Find`) on every keystroke; Core ranks best match first |
| `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:114` | `Find(FindRequest)` searches components, build units and code; no way to ask for components only |
| `src/Apps/VizArchitect.App.Desktop/ViewModels/ShowHiddenDialogViewModel.cs:48` | Show Hidden… filters its own list in the view model by part of a name |
| `IOpenSystem.Current.Components` | every component, already in memory |

## Fixed no matter which option

- A new dialog: `MoveToComponentDialogViewModel` (a `RuleCheckedDialogViewModel`) and
  `MoveToComponentDialog` window, laid out like Find: search box on top, result rows (name, kind,
  plan status) below, Enter or double-click picks. Its OK calls `IOpenSystem.MoveBuildUnits`; a
  refusal shows under the list and the dialog stays open.
- It doesn't reuse the Find window: Find has Search Entire System and open-in-tab gestures that
  make no sense here, and "dialogs that share a window ask for the same fields".

## The question

> "Should the dialog filter the components itself, or ask Core's Find for components only?"

## Why it matters

A view model may check what a screen needs, but domain rules go to Core (desktop
`conventions.md`, Thematic Rules). Matching a short list by part of a name is screen work, as Show
Hidden… does. Find's "best match first" ranking lives in Core, and DRY asks us to reuse it if we
want the same order (`docs/conventions/code-style.md`).

## Options

| Option | File | Summary |
|---|---|---|
| A. Filter in the dialog | [filter-in-dialog.md](filter-in-dialog.md) | The view model filters `Current.Components` by part of the name or ID, ignoring capital letters, sorted by name. No Core change. |
| B. Core's Find, components only | [core-find.md](core-find.md) | `FindRequest` gains an optional kinds filter; the dialog asks `Find` for components only, so results rank like Find's. |

## Recommendation

**A. Filter in the dialog.** A system has a handful of components, so plain matching sorted by
name is enough, and it's the same approach as Show Hidden…. It needs no change to Core or its
API. Pick B if you want the dialog to rank results exactly like Find, for example when systems
have many similarly named components.
