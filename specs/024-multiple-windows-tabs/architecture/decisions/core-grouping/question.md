# D4: Once the system no longer holds a grouping, where does Core get one?

## Decision (2026-12-14)

Decided: A. Natural grouping for rules ([natural-for-rules.md](natural-for-rules.md)).

## What this decision is solving

Group Code by Folder stops being a saved setting of the system and becomes a choice each window
keeps (request 11.1). Core reads `system.CodeGrouping` today in map reads and in plan rules, so
each of those needs a grouping from somewhere else. Each language now has a natural grouping
(11.1.2), and the command-line app's commands that show code take an optional grouping (21).

| Today: Core reads the saved grouping | Where |
|---|---|
| The saved setting, its write and its change | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:143`, `:198`; `Editing/Changes/SetCodeGroupingChange.cs`; `Core.Api/IOpenSystem.cs:121`; `Core.Api/SystemDto.cs:35` |
| Saved in the system file | `Storage/SystemFileDocument.cs:17`, `Storage/JsonSystemFolderStore.cs:262`, `:1185` |
| Map reads and flow crumbs | `ApiAdapters/OpenSystemApi.cs:124`, `:143` |
| Find | `Finding/ItemFinder.cs:124` |
| Which comments show inside a box | `Planning/Feedback/ThreadResolver.cs:219` |
| A plan entry's recorded parent | `Planning/Entries/CodeNodeEntry.cs:43` |
| "Already in the actual state" check for a planned item | `Planning/OverlayMerge.cs:165` |
| A changed item's parent in the change list | `Planning/PlanItemRef.cs:366` |
| The parent a planned key is made from on Edit | `ApiAdapters/OpenSystemApi.cs:661` |
| The CLI's `code grouping` command | `src/Apps/VizArchitect.App.Cli/Commands/CodeCommands.cs:119` |

## What's fixed whatever is picked

- `SetCodeGrouping`, `SetCodeGroupingChange`, `ChangeAction.GroupingSet`, the saved
  `codeGrouping` field and `SystemDto.CodeGrouping` are removed. Old files' `codeGrouping` is
  ignored on read.
- `ICodeAdapter` gets `NaturalGrouping` (C#: by namespace). Core works out a system's starting
  grouping (`SystemDto.StartingGrouping`): its build units' languages' natural grouping, or by
  namespace when they differ, or when there's no build unit.
- `CodeMapRequest`, `FindRequest` and `MethodFlowRequest` carry the grouping the caller shows.
  The CLI passes `--grouping` or the starting grouping. The desktop passes the window's grouping.
- Package code is always by namespace, as today (`CodeIndex.GroupingFor`).

## The question

> "Should Core's plan rules use the language's natural grouping, so that only reads that show
> code take the window's grouping, or should those plan rules take the caller's grouping too?"

## Why it matters

The plan entry's recorded parent ends up in the `.vap` file. If it depends on the grouping a
window happens to show, two windows can record the same edit differently, and the CLI and the
desktop can disagree. The conventions put product rules in Core, independent of screen state
(`docs/architecture/modules/VizArchitect.Core.md`; desktop `conventions.md`, "Thematic Rules").
Both options are allowed. Only option A keeps saved data free of screen state.

## Options

| Option | File | Summary |
|---|---|---|
| A. Natural grouping for rules | [natural-for-rules.md](natural-for-rules.md) | reads that show code take the caller's grouping; plan rules use the item's language's natural grouping; the "already there" check matches either parent |
| B. Caller's grouping everywhere | [caller-everywhere.md](caller-everywhere.md) | reads and every write or plan read that needs a parent take the caller's grouping |

## Recommendation

**A.** Plans and keys come out the same whichever window or app made them, and the Core.Api
change stays small (three requests, plus the threads). B would be better if planned items had to
be placed differently by folder and by namespace. They don't: a planned item placed in a folder
already gets its parents from that folder (`SoftwareSystem.Planning.cs:436`).
