# Option: A file per link

## Changes

| Layer | Files | Change |
|---|---|---|
| Storage | `ItemRef.cs` | [CHANGED] `ForIntegration(...)`, `IsIntegration` |
| Storage | `IntegrationFileDocument.cs` | [NEW] every ID of the link, as strings |
| Storage | `JsonSystemFolderStore.cs` | [CHANGED] `FormatVersion = 3`; `integrations/` folder; file name `<component>.<source>.<source-point>.<target>.<target-point>.json`; checks the name matches the data |
| Editing | `AddIntegrationChange`, `RemoveIntegrationChange` | [NEW] write or delete the link's file |
| Editing | `RemoveBuildUnitChange`, `EditBuildUnitChange`, `RemoveComponentChange`, `EditComponentChange` | [CHANGED] in `ApplyTo`, delete the files of links removed, and rename (delete + write) links of a re-IDed build unit or component |

## API contract change

None.

## Trade-offs

- ✅ Each link is its own file, so links added on different branches never conflict.
- ✅ Adding or removing a link touches exactly one file.
- ⚠️ A new folder and a five-part file name, stretching "named after the item" (links have no ID).
- ⚠️ A build unit or component ID change renames every link file touching it.
- ⚠️ Many tiny files in a large system.

## Flow: save and open links

```mermaid
flowchart LR
  subgraph Save
    P[pending changes] -->|ItemRef.ForIntegration| W[JsonSystemFolderStore.Save]
    W --> F[(integrations/c.s.sp.t.tp.json)]
  end
  subgraph Open
    F2[(integrations/*.json)] --> L[Load links] --> R[SoftwareSystem.Restore]
  end
```
