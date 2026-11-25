# Option: In the source build unit's file

## Changes

| Layer | Files | Change |
|---|---|---|
| Storage | `BuildUnitFileDocument.cs` | [CHANGED] adds `Integrations: IReadOnlyList<IntegrationFileDocument>?` (null or missing = none) |
| Storage | `IntegrationFileDocument.cs` | [NEW] `SourcePoint`, `TargetComponentId`, `TargetBuildUnitId`, `TargetPoint`, `Pattern` (strings) |
| Storage | `JsonSystemFolderStore.cs` | [CHANGED] `FormatVersion = 3`; writes each build unit's outgoing links; reads them and passes them to `Restore`; bad IDs and unknown points become `SystemFolderException` |
| Editing | `AddIntegrationChange`, `RemoveIntegrationChange` | [NEW] write the source build unit's file |
| Editing | `RemoveBuildUnitChange`, `EditBuildUnitChange`, `RemoveComponentChange`, `EditComponentChange` | [CHANGED] in `ApplyTo`, also write the files of other build units whose links pointed at the one removed or re-IDed |

Example `build-units/api.web.json`:

```json
{
  "id": "web",
  "name": "Web",
  "description": null,
  "codePath": "src/Web/Web.csproj",
  "componentId": "api",
  "integrations": [
    {
      "sourcePoint": "package-manager",
      "targetComponentId": "api",
      "targetBuildUnitId": "domain",
      "targetPoint": "package",
      "pattern": "package-reference"
    }
  ]
}
```

## API contract change

None.

## Trade-offs

- ✅ No new folder or file-name scheme; stays within "one file per item".
- ✅ Reading a build unit's file shows what it uses.
- ✅ Removing the source deletes its links with its file.
- ⚠️ Two branches adding links from the same build unit conflict in one file.
- ⚠️ Removing or re-IDing a target rewrites every source file that points at it.

## Flow: save and open links

```mermaid
flowchart LR
  subgraph Save
    P[pending changes] -->|ItemRef.ForBuildUnit source| W[JsonSystemFolderStore.Save]
    W --> F[(build-units/c.source.json<br/>integrations: ...)]
  end
  subgraph Open
    F2[(build-units/*.json)] --> L[Load: build units + outgoing links]
    L --> R[SoftwareSystem.Restore: same rules]
    R -->|rule broken| X[SystemFolderException naming file]
  end
```
