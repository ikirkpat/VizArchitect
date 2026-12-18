# Flow: set where code artifacts are saved (breakdown 1, 1.3, 1.4, 2.2)

```mermaid
flowchart LR
  subgraph App[Front end]
    D[Edit System dialog]
  end
  subgraph Api[Core.Api]
    S["IOpenSystem.SetCodeArtifactsPlace(storage, folder) NEW"]
    H["IOpenSystem.CodeArtifactsFolderHolds(folder) NEW"]
  end
  subgraph Core[Core: application]
    W[OpenSystemApi: Writes.Run]
    A["OpenSystem.Apply (takes edit lock)"]
    C["SetCodeArtifactsPlaceChange NEW: FilesToWrite = TheSystem if storage changed"]
  end
  subgraph Domain
    SS["SoftwareSystem.SetCodeArtifactsStorage NEW"]
  end
  subgraph Data
    ST["ISystemFolderStore.HasCodeArtifacts NEW"]
    F[(folder)]
  end
  D -->|folder changed| H --> ST --> F
  D -->|OK| S --> W --> A --> C --> SS
  A -->|Changed| D
```

- Never wrapped in a plan entry, even with a plan open.
- Nothing reaches disk until Save; the folder rides on the change.
- Machine with a blank or relative folder → `DomainRuleException`, nothing changes.
