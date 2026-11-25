# Option: A file per component

## Changes

| Layer | Files | Change |
|---|---|---|
| Storage | `ItemRef.cs` | [CHANGED] `ForComponentIntegrations(componentId)` |
| Storage | `ComponentIntegrationsFileDocument.cs`, `IntegrationFileDocument.cs` | [NEW] the component's ID and its list of links |
| Storage | `JsonSystemFolderStore.cs` | [CHANGED] `FormatVersion = 3`; `integrations/<component>.json` |
| Editing | `AddIntegrationChange`, `RemoveIntegrationChange` | [NEW] write the component's links file |
| Editing | `RemoveBuildUnitChange`, `EditBuildUnitChange` | [CHANGED] write the component's links file when links changed |
| Editing | `RemoveComponentChange`, `EditComponentChange` | [CHANGED] delete or rename the component's links file |

## API contract change

None.

## Trade-offs

- ✅ One file to read for every link in a component.
- ✅ A build unit ID change rewrites one file.
- ⚠️ Any two branches that change links in the same component conflict.
- ⚠️ Links across components (OQ10) won't fit one component's file.
- ⚠️ A file that isn't one item, against "one JSON file per item".

## Flow: save and open links

```mermaid
flowchart LR
  P[pending changes] -->|ItemRef.ForComponentIntegrations| W[JsonSystemFolderStore.Save]
  W --> F[(integrations/component.json)]
  F --> L[Load] --> R[SoftwareSystem.Restore]
```
