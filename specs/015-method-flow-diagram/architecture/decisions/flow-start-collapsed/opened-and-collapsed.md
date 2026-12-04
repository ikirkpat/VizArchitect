# D5 option A: Opened and collapsed lists

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `MethodFlowRequest.cs` | + `Opened` (paths of used members the architect opened), + `OpensUsedMembers` (true: every used member starts open, for `flow show`) |
| Core | `Flows/MethodFlowQuery.cs`, `MethodFlowBuilder.cs` | `IsOwnFlowOpen(path)`: false when the path is in `Collapsed`, or for a used member below the top unless `OpensUsedMembers` or the path is in `Opened`. A closed node isn't built under. A used member with its own flow closed keeps its passed inner functions and reports `IsCollapsed` |
| Desktop | `MethodFlowLevelViewModel.cs` | keeps `opened` and `collapsed`. Toggle on a closed node removes it from `collapsed`, and adds it to `opened` if it's a used member. Toggle on an open node removes it from `opened`, or adds it to `collapsed` |
| Desktop | `CodeLevelViewModel.cs` | the "why no flow" check sends empty lists, `OpensUsedMembers` false |
| CLI | `FlowCommands.cs` | `flow show` and step lookups send `OpensUsedMembers` true |

## API contract change

```text
MethodFlowRequest: Member CodeBoxRef, Collapsed IReadOnlyCollection<string>,
  Opened IReadOnlyCollection<string> [NEW], OpensUsedMembers bool [NEW], ShowsPlatformLibraries bool
FlowNodeDto.IsCollapsed: true also for a used member whose own flow is hidden [CHANGED meaning]
(rest unchanged)
```

## Trade-offs

- ✅ Each list means one thing; the builder's rule and the toggle read plainly.
- ✅ Building stops at closed nodes, so a first read stays small.
- ⚠️ One more list in the request and in the flow level.

## Class diagram

```mermaid
classDiagram
  class MethodFlowRequest { +Collapsed +Opened NEW +OpensUsedMembers NEW +ShowsPlatformLibraries }
  class MethodFlowBuilder { -IsOwnFlowOpen(path, isUsedMember) NEW }
  class MethodFlowLevelViewModel { -opened NEW -collapsed +Toggle(node) CHANGED }
  MethodFlowLevelViewModel --> MethodFlowRequest
  MethodFlowBuilder --> MethodFlowRequest
```

## Flow

```mermaid
flowchart LR
  subgraph VM[MethodFlowLevelViewModel]
    T[Toggle node] --> S{closed?}
    S -- yes --> O[remove from collapsed; used member: add to opened]
    S -- no --> C[used member in opened: remove; else add to collapsed]
  end
  subgraph Core
    B[MethodFlowBuilder: closed when in Collapsed, or used member not in Opened]
  end
  O --> R[MethodFlowFor] --> B
  C --> R
```
