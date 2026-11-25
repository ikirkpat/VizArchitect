# Flow: The Component level works like the System level (request breakdown 2.3, 8)

```mermaid
flowchart TB
  U((Architect))

  subgraph View
    PZ[MapCanvas: pan, zoom, drag a box<br/>on the current LevelScreenState]
    FS[MainWindow: Ctrl/Cmd+N, O, S<br/>window key bindings]
    SB[SystemMapView buttons:<br/>Edit system, Code location]
  end

  subgraph VM["View models"]
    MW[MainWindowViewModel commands]
    SM[SystemMapViewModel.EditSystemDetails /<br/>SetCodeLocation]
  end

  subgraph Core
    OS[OpenSystem]
  end

  U -->|drag, wheel, drag a box| PZ
  U -->|shortcuts| FS --> MW --> OS
  U -->|buttons on any level| SB --> SM --> OS
```

Pan, zoom and box positions stay in the canvas and are never unsaved work. Setting the code
location while on a Component level updates `CodePathFieldViewModel.CanBrowse` the next time a
build unit dialog opens.
