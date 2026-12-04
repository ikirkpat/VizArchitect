# Flow: save and load flows (request 1.4, 2; D1)

```mermaid
flowchart TB
  subgraph Editing
    Save[OpenSystem.Save] --> Files[GenerateCodeChange.FilesToWrite: code files]
  end
  subgraph Storage
    Store[JsonSystemFolderStore] --> CF[CodeFiles: CodeNode.Flow <-> CodeNodeFileDocument.Flow]
    CF --> HF[BuildUnitCodeFileDocument.HasFlows]
    Store --> Ver[FormatVersion +1; older folders load with HasFlows false]
  end
  Files --> Store --> Folder[(code/c.bu.json)]
  Load[SystemSessions.Open / reload] --> Store
  Store --> Restore[SoftwareSystem.Restore: flows checked like other code]
  Plans[(plans/id.vap)] -->|FlowStepEntry as fields, no shape change| Store
```
