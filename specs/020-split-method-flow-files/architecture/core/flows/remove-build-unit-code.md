# Flow: Remove or re-ID a build unit

Request action 1.7. Unchanged in `Editing/`: removing a build unit or component, or giving one a
new ID, already lists `ItemRef.ForBuildUnitCode` in `FilesToDelete`.

```mermaid
flowchart TB
  subgraph Editing[Core Editing]
    R[RemoveBuildUnitChange / RemoveComponentChange / Edit…Change with new ID]
    S[OpenSystem.Save]
  end
  subgraph Storage[Core Storage]
    Del["JsonSystemFolderStore.DeleteItem [NEW]"]
    F["delete flows/c.b/ folder"]
    C["delete code/c.b.json"]
    W["re-ID: WriteItem for the new ID (see save flow)"]
  end
  subgraph Disk[System folder]
    D1[(flows/c.b/)]
    D2[(code/c.b.json)]
  end
  R --> S --> Del --> F --> D1
  F --> C --> D2
  S --> W
```
