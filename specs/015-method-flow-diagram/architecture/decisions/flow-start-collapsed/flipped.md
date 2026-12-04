# D5 option B: One flipped list

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `MethodFlowRequest.cs` | `Collapsed` renamed `Flipped`: a path listed is the opposite of how it starts. + `OpensUsedMembers` |
| Core | `Flows/MethodFlowQuery.cs`, `MethodFlowBuilder.cs` | `StartsOpen(node)` (used member below the top: closed; anything else: open), then `IsOpen = StartsOpen XOR path in Flipped`. A closed node isn't built under |
| Desktop | `MethodFlowLevelViewModel.cs` | keeps one `flipped` set; Toggle flips the path in it, as today |
| Desktop | `CodeLevelViewModel.cs` | sends an empty list |
| CLI | `FlowCommands.cs` | sends `OpensUsedMembers` true |

## API contract change

```text
MethodFlowRequest: Member CodeBoxRef, Flipped IReadOnlyCollection<string> [CHANGED, was Collapsed],
  OpensUsedMembers bool [NEW], ShowsPlatformLibraries bool
FlowNodeDto.IsCollapsed: true also for a used member whose own flow is hidden [CHANGED meaning]
```

## Trade-offs

- ✅ One list; the flow level's toggle stays the same.
- ⚠️ A path's meaning depends on the starting rule. Every caller and reader has to know it.
- ⚠️ Renames a field that both apps already use.

## Class diagram

```mermaid
classDiagram
  class MethodFlowRequest { +Flipped CHANGED +OpensUsedMembers NEW +ShowsPlatformLibraries }
  class MethodFlowBuilder { -StartsOpen(node) NEW -IsOpen(node) CHANGED }
  class MethodFlowLevelViewModel { -flipped CHANGED +Toggle(path) }
  MethodFlowLevelViewModel --> MethodFlowRequest
  MethodFlowBuilder --> MethodFlowRequest
```

## Flow

```mermaid
flowchart LR
  T[Toggle path: flip in Flipped] --> R[MethodFlowFor]
  R --> B[MethodFlowBuilder: open = starts open XOR flipped]
```
