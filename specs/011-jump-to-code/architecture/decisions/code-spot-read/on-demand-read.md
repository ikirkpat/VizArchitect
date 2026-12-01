# Option: On-demand read

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` [CHANGED] | `CodeSpotDto? CodeSpotFor(CodeBoxRef box)`; null = nothing to open |
| Core.Api | `CodeSpotDto.cs` [NEW] | `record(string? FilePath, CodePath? Path, int? Line, string? Problem)` |
| Core | `CodeSpots/CodeSpotFinder.cs` [NEW] | Works out the spot from the node, its build unit and the code location; checks the disk |
| Core | `ApiAdapters/OpenSystemApi.cs` [CHANGED] | Implements `CodeSpotFor` |
| Desktop | `MapLevelViewModel.cs` [CHANGED] | Asks for the selected box when building its menu, and on Ctrl+G |
| CLI | `MapCommands.cs`, `OutputMapper.cs`, `BoxOutput.cs` [CHANGED] | Asks per box; `BoxOutput` gains `code` |

**Trade-offs**
- ✅ Map building stays pure and fast.
- ✅ One disk check per right-click on the desktop.
- ⚠️ `map show` makes one call per box (a file check each); fine for a few hundred boxes.

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    CodeSpotFor(CodeBoxRef) CodeSpotDto
  }
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi --> CodeSpotFinder
  MapLevelViewModel --> IOpenSystem
  MapCommands --> IOpenSystem
```

```mermaid
flowchart LR
  subgraph Apps
    A[Right-click / Ctrl+G / map show]
  end
  subgraph Core
    B[OpenSystemApi.CodeSpotFor] --> C[CodeSpotFinder]
  end
  A --> B
  C --> D[(code on disk: exists? folder?)]
```
