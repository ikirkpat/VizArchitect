# A. On each member node

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/CodeNodeFileDocument.cs` | `[CHANGED]` optional `Flow` (`FlowFileDocument?`) |
| Storage | `Storage/FlowFileDocument.cs`, `FlowStepFileDocument.cs`, `FlowBranchFileDocument.cs` | `[NEW]` file shapes |
| Storage | `Storage/BuildUnitCodeFileDocument.cs` | `[CHANGED]` `HasFlows` |
| Storage | `Storage/CodeFiles.cs` | `[CHANGED]` maps flows both ways |
| Storage | `Storage/JsonSystemFolderStore.cs` | `[CHANGED]` `FormatVersion` +1 |

No API change.

**Trade-offs**

- ✅ One code file per build unit, as today; saving and `ItemRef` are unchanged.
- ✅ Flows load with the system, so `MethodFlowFor` reads only memory.
- ⚠️ Code files grow, and so do opens and saves of big build units.
- ⚠️ A refresh rewrites the whole file even when only flows changed (already true today).

```mermaid
classDiagram
  class CodeNodeFileDocument { +Flow FlowFileDocument? CHANGED }
  class FlowFileDocument { +Steps NEW }
  class FlowStepFileDocument { +Key +Kind +Target +Text +Line +Branches NEW }
  class FlowBranchFileDocument { +Label +Steps NEW }
  class BuildUnitCodeFileDocument { +HasFlows CHANGED }
  BuildUnitCodeFileDocument --> CodeNodeFileDocument
  CodeNodeFileDocument --> FlowFileDocument
  FlowFileDocument --> FlowStepFileDocument
  FlowStepFileDocument --> FlowBranchFileDocument
  FlowBranchFileDocument --> FlowStepFileDocument
```

```mermaid
flowchart LR
  subgraph Editing
    Save[OpenSystem.Save]
  end
  subgraph Storage
    Store[JsonSystemFolderStore] --> Map[CodeFiles: nodes + flows]
  end
  Save --> Store --> File[(code/c.bu.json: nodes with flow)]
  Open[Load] --> Store
```
