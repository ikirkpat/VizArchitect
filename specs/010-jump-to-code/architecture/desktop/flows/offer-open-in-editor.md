# Flow: offer Open in Editor on a box's right-click menu

Breakdown 1.3, 1.3.1, 1.3.2, 1.4, 1.5.

```mermaid
flowchart LR
  subgraph Views
    A[Right-click a box]
    H["Context menu\nOpen in Editor  Ctrl+G / Cmd+G"]
  end
  subgraph ViewModels
    B["Code / Component level reload\nMapBoxViewModel.Spot ← CodeBoxDto.Spot"]
    C["BoxMenuItems\n+ OpenInEditorMenuItem() only if Spot != null"]
  end
  subgraph CoreApi["Core.Api"]
    D[IOpenSystem.CodeMapFor]
  end
  subgraph Core
    E[CodeSpotFinder.WithSpots]
  end
  B --> D --> E --> D --> B
  A --> C --> H
```

A box whose `Spot` is null (namespace, folder, package and its nodes, component, a build unit with
no code path or a folder code path) gets no item. A box whose `Spot` has a `Problem` still gets it.
