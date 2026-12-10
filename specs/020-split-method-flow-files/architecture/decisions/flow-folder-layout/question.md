# D2: Where do flow files go in the system folder?

## Decision (2026-12-09)

Decided: **`flows/` folder per build unit** ([flows-folder-per-build-unit.md](flows-folder-per-build-unit.md)).

## What this decision is solving

Thousands of flow files need a place. A refresh must replace a build unit's flows and leave
nothing stale (request 1.6), and removing or re-IDing a build unit must take its flows with it
(request 1.7).

| Current state | Where |
|---|---|
| One top-level folder per kind of item: `components/`, `build-units/`, `code/`, `external-packages/`, … | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:65-73` |
| Build unit files are flat, named `<component-id>.<build-unit-id>.json` | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:849` |
| Removing or re-IDing a build unit deletes its code file through `ItemRef.ForBuildUnitCode` | `src/Core/VizArchitect.Core/Editing/Changes/EditBuildUnitChange.cs:105`, `Editing/Changes/CodeFileRefs.cs:20` |

**Fixed no matter which option:** flow files are written and deleted as part of the build unit's
code (`ItemRef.ForBuildUnitCode`), so no change in `Editing/` lists them. Their names come from D1.

## The question

> "Should flow files sit in a new top-level `flows/` folder with one subfolder per build unit,
> in a subfolder beside the build unit's code file, or flat in `flows/`?"

## Why it matters

`docs/architecture/modules/VizArchitect.Core.md` ("The system folder: one JSON file per item")
gives each kind of item its own top-level folder and keeps them flat. Neither "flat" nor
"subfolder per owner" is ruled out, so several options are valid. The choice decides how a whole
build unit's flows are cleared, and how many files sit in one folder (2,100 for MiRead's biggest
build unit).

## Options

| Option | File | Summary |
|---|---|---|
| `flows/` folder per build unit | [flows-folder-per-build-unit.md](flows-folder-per-build-unit.md) | `flows/<component-id>.<build-unit-id>/<flow-file>` |
| Beside the code file | [beside-code-file.md](beside-code-file.md) | `code/<component-id>.<build-unit-id>/<flow-file>` |
| Flat `flows/` | [flat-flows-folder.md](flat-flows-folder.md) | `flows/<component-id>.<build-unit-id>.<flow-file>` |

## Recommendation

**`flows/` folder per build unit.** It keeps the one-top-level-folder-per-kind rule, and a build
unit's flows are one folder, so clearing them is one delete and nothing stale can be left behind.
Pick **beside the code file** if you'd rather everything generated for a build unit sat together
under `code/`.
