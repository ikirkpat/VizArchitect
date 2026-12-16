# Flow: 7. View a TypeScript build unit

**A**: nothing changes. The map reads saved code nodes the same way for every language. Grouping
by namespace shows the mirrored folders and files (D6).

```mermaid
flowchart LR
  subgraph UI[Desktop UI]
    V[map view / flow view / Open in Editor]
  end
  subgraph Api[Core.Api]
    V --> CM[IOpenSystem.CodeMap / MethodFlow / CodeSpot]
  end
  subgraph Core
    CM --> IDX[CodeIndex: by folder, or by namespace through ns-folder / ns-file nodes]
    CM --> FB[MethodFlowBuilder]
    CM --> SP[CodeSpotFinder]
  end
  subgraph Store
    IDX & FB & SP --> J[(system folder: code nodes JSON)]
  end
```
