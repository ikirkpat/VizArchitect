# Option: On every box

| Layer | File | Change |
|---|---|---|
| Core.Api | `CodeBoxDto.cs` [CHANGED] | Gains `CodeSpotDto? Spot` |
| Core.Api | `CodeSpotDto.cs` [NEW] | As in the question |
| Core | `CodeMaps/CodeMapBuilder.cs` [CHANGED] | Fills `Spot` for every box, checking the disk for each |
| Desktop | `MapBoxViewModel.cs`, `MapLevelViewModel.cs` [CHANGED] | Keeps the box's spot; the menu and Ctrl+G read it |
| CLI | `OutputMapper.cs`, `BoxOutput.cs` [CHANGED] | Maps `Spot` to `code` |

**Trade-offs**
- ✅ No extra calls; the answer arrives with the map.
- ⚠️ Every map rebuild (after any change) checks the disk for every box shown.
- ⚠️ `CodeMapBuilder` stops being a pure, disk-free read; its unit tests need a disk fake.

```mermaid
classDiagram
  class CodeBoxDto {
    Spot: CodeSpotDto
  }
  CodeMapBuilder --> CodeSpotFinder
  MapBoxViewModel --> CodeBoxDto
```

```mermaid
flowchart LR
  subgraph Apps
    A[Any map reload]
  end
  subgraph Core
    B[CodeMapFor] --> C[CodeMapBuilder] --> D[CodeSpotFinder per box]
  end
  A --> B
  D --> E[(code on disk)]
```
