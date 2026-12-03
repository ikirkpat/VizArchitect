# B. Own file per build unit, read on open

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/BuildUnitFlowsFileDocument.cs`, `FlowFileDocument.cs`, `FlowStepFileDocument.cs`, `FlowBranchFileDocument.cs` | `[NEW]` `flows/<component-id>.<build-unit-id>.json` shapes, keyed by member key |
| Storage | `Storage/ItemRef.cs` | `[CHANGED]` `ForBuildUnitFlows` |
| Storage | `Storage/JsonSystemFolderStore.cs` | `[CHANGED]` `FlowsFolderName`, read and write, rename and delete with the build unit, `FormatVersion` +1 |
| Editing/Changes | `GenerateCodeChange`, `RemoveBuildUnitChange`, `RemoveComponentChange`, `EditBuildUnitChange`, `EditComponentChange` | `[CHANGED]` also list the flows file |

No API change.

**Trade-offs**

- ✅ Code files stay as they are; tools reading them don't see flows.
- ✅ Flows still load with the system, so reads use memory.
- ⚠️ A new folder, `ItemRef` and five changes to keep in step on rename and remove.
- ⚠️ Opening reads the same amount of data as A.

```mermaid
classDiagram
  class BuildUnitFlowsFileDocument { +Flows by member key NEW }
  class FlowFileDocument { +Steps NEW }
  class ItemRef { +ForBuildUnitFlows() CHANGED }
  BuildUnitFlowsFileDocument --> FlowFileDocument
```

```mermaid
flowchart LR
  Save[OpenSystem.Save] --> Store[JsonSystemFolderStore]
  Store --> Code[(code/c.bu.json)]
  Store --> Flows[(flows/c.bu.json NEW)]
```
