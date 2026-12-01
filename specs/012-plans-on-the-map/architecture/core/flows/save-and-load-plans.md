# Core flow: save and load plans (request 1.5, 3.6)

```mermaid
flowchart LR
  subgraph Editing
    A[OpenSystem.Save: merges FilesToWrite / FilesToDelete]
    L[SystemSessions.Open / LoadSteady]
  end
  subgraph Storage
    B[JsonSystemFolderStore.Save]
    C[PlanFileDocument: id, title, description, links, createdAt, updatedAt, entries]
    D[PlanEntryFileDocument: item, change, kind-specific fields]
    E[(plans/&lt;id&gt;.json)]
    R[JsonSystemFolderStore.Load: reads plans/ if present]
  end
  subgraph Systems
    S[SoftwareSystem.Restore + plans]
  end
  A --> B --> C --> D --> E
  L --> R --> E
  R --> S
  R -- bad JSON / bad ID / file name ≠ plan ID --> X[SystemFolderException naming the file]
```

- `FormatVersion` becomes `6`; folders without `plans/` (versions 1 to 5) still open.
- Entries that don't line up with the actual state load fine and are flagged (see
  [flag-changes](flag-changes.md)); only a file that can't be read or parsed is an error.
- The folder watcher and stamps already cover every file in the folder, so another app's plan
  changes reload like any other save.
