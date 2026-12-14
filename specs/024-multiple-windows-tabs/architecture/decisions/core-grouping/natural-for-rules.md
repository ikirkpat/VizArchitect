# D4 option A: reads take the caller's grouping, plan rules use the natural one

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `ICodeAdapter.cs` | [CHANGED] `CodeGrouping NaturalGrouping { get; }` |
| CodePort.Net | `CSharpCodeAdapter.cs` | [CHANGED] `NaturalGrouping => Namespace` |
| Core.Api | `CodeMapRequest`, `FindRequest`, `MethodFlowRequest` | [CHANGED] `+ CodeGrouping Grouping` |
| Core.Api | `ThreadViewRef`, `ThreadList()` | [CHANGED] `+ CodeGrouping Grouping` (which comments show inside a box, and the level each listed thread shows on) |
| Core.Api | `SystemDto` | [CHANGED] `− CodeGrouping`, `+ StartingGrouping` |
| Core.Api | `IOpenSystem` | [REMOVED] `SetCodeGrouping` |
| Core | `Systems/SoftwareSystem.cs` | [REMOVED] `CodeGrouping`, `SetCodeGrouping` |
| Core | `Systems/NaturalGroupings.cs` | [NEW] built from the adapters; `For(system, owner)` (the build unit's adapter's grouping) |
| Core | `Systems/StartingGrouping.cs` | [NEW] works out a system's starting grouping |
| Core | `CodeEntry`, `OverlayMerge`, `PlanItemRef`, `OpenSystemApi.EditCodeNode` | [CHANGED] `NaturalGroupings.For(system, owner)`; `HasNodeNamedLike` matches either parent |
| Core | `ItemFinder`, `ThreadResolver`, `CodeMapMapper`, `CodePaths` call sites | [CHANGED] use the request's grouping |
| Core | `SetCodeGroupingChange`, `ChangeAction.GroupingSet`, `SystemFileDocument.CodeGrouping`, store read/write | [REMOVED] |
| CLI | `CodeCommands.BuildGrouping`, `CodeGroupingOutput`, `ResultFields.CodeGrouping`, `SystemOutput.CodeGrouping` | [REMOVED] |
| CLI | `map show`, `flow show`, `find`, `comment list/show` | [CHANGED] `--grouping namespace|folder`, default `StartingGrouping` |

## API contract change

```
ICodeAdapter.NaturalGrouping : CodeGrouping                                [NEW]
CodeMapRequest   + Grouping : CodeGrouping                                 [CHANGED]
FindRequest      + Grouping : CodeGrouping                                 [CHANGED]
MethodFlowRequest+ Grouping : CodeGrouping                                 [CHANGED]
ThreadViewRef    + Grouping : CodeGrouping                                 [CHANGED]
ThreadList(CodeGrouping grouping) : IReadOnlyList<ListedThreadDto>         [CHANGED]
SystemDto        − CodeGrouping, + StartingGrouping : CodeGrouping         [CHANGED]
IOpenSystem.SetCodeGrouping(CodeGrouping)                                  [REMOVED]
```

## Trade-offs

- ✅ A plan file comes out the same from any window and from the CLI.
- ✅ Plan rules and keys don't depend on screen state.
- ⚠️ An entry recorded under a folder grouping before this change still holds a folder parent;
  the "already there" check accepts either parent so it still matches.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter { NaturalGrouping [NEW] }
  class SoftwareSystem { CodeGrouping [REMOVED] }
  class NaturalGroupings { [NEW] For(system, owner) }
  class StartingGrouping { [NEW] Of(system, adapters) }
  class CodeMapRequest { Grouping [NEW] }
  class OpenSystemApi { CodeMapFor(); Find(); MethodFlowFor(); ThreadsOn(); ThreadList(grouping) }
  OpenSystemApi --> CodeMapRequest
  OpenSystemApi --> StartingGrouping
  NaturalGroupings --> ICodeAdapter
  CodeNodeEntry --> NaturalGroupings
  OverlayMerge --> NaturalGroupings
```

## Flow: show a code level

```mermaid
flowchart LR
  W["window grouping (per window)"] --> R["CodeMapRequest(… Grouping)"] --> A["OpenSystemApi.CodeMapFor"] --> B["CodeMapBuilder(query.Grouping)"]
  E["Edit / plan rules"] --> N["NaturalGroupings.For(system, owner)"]
```
