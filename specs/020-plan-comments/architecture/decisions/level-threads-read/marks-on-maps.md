# D3 option B: Marks on map DTOs

Every map read under a plan marks threads, like Diffs Only: `CodeBoxDto`, `CodeLineDto`,
`FlowNodeDto`, `SystemDto`, `ExternalSystemDto` and `IntegrationDto` gain `ThreadIds`, and
`CodeMapDto` / `MethodFlowDto` gain `InsideThreads`. A `NotesChanged` makes the shown level reload.

## Changes

| Layer | File | Change |
|---|---|---|
| Core Api | the six DTOs above | `ThreadIds` |
| Core Api | `CodeMapDto`, `MethodFlowDto`, `SystemDto` | `InsideThreads` |
| Core ApiAdapters | `CodeMapMapper`, `FlowMapper`, `SystemMapper` | Fill the marks from resolved threads |
| Desktop ViewModels | `MapLevelViewModel` | Reload on `NotesChanged`; `CommentMarkers` reads the marks |

## Trade-offs

- ✅ Same pattern as `IsOutsideDiffs`.
- ✅ The command-line app's `map show` could print thread counts for free later.
- ⚠️ Every note, from either app, reloads and re-lays out the shown level.
- ⚠️ Six DTOs and three mappers change; the world level needs its own path through `SystemDto`.

## Class diagram

```mermaid
classDiagram
  class CodeBoxDto {
    +ThreadIds
  }
  class CodeLineDto {
    +ThreadIds
  }
  class CodeMapDto {
    +InsideThreads
  }
  class CodeMapMapper
  CodeMapMapper --> CodeBoxDto
  CodeMapMapper --> CodeLineDto
  CodeMapMapper --> CodeMapDto
```

## Flow: the agent replies while the desktop shows a level

```mermaid
flowchart LR
  A[watcher: plan file touched] -. NotesChanged .-> B[MapLevelViewModel.ReloadAsync]
  B --> C[IOpenSystem.CodeMapFor]
  C --> D[CodeMapMapper fills ThreadIds]
  D --> E[level re-lays out and draws]
```
