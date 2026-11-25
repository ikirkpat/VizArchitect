# Option: Folder per component

## Changes

| Layer | Files | Change |
|---|---|---|
| Storage | `Storage/ItemRef.cs` | [CHANGED] `ForBuildUnit(componentId, buildUnitId)`; `BuildUnitId`; `IsBuildUnit` |
| Storage | `Storage/BuildUnitFileDocument.cs` | [NEW] `Id`, `Name`, `Description`, `CodePath`, `ComponentId` |
| Storage | `Storage/JsonSystemFolderStore.cs` | [CHANGED] `build-units/<component-id>/<build-unit-id>.json`; loads each subfolder; refuses a file whose folder and data disagree; removes an emptied subfolder on save; `FormatVersion = 2` |

## Folder shape

```text
<system folder>/
  system.json                       formatVersion: 2
  components/
    billing.json
    orders.json
  build-units/
    billing/
      api.json                      { id: "api", componentId: "billing", ... }
    orders/
      api.json                      { id: "api", componentId: "orders", ... }
```

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Each file is named after its item.
- ✅ Easy to see one component's build units when browsing the folder.
- ⚠️ Ownership shows in the folder structure (an exception to request 001 D2), and the folder and
  data can disagree.
- ⚠️ A component ID change moves a whole subfolder, and save has to tidy empty subfolders.

## Class diagram

```mermaid
classDiagram
  class ItemRef {
    TheSystem
    ForComponent(id)
    ForBuildUnit(componentId, buildUnitId) [NEW]
  }
  class BuildUnitFileDocument {
    [NEW]
    Id, Name, Description, CodePath, ComponentId
  }
  class JsonSystemFolderStore {
    FormatVersion = 2 [CHANGED]
    Load() [CHANGED] build-units/*/
    Save() [CHANGED] build-units/*/, prune empty
  }
  JsonSystemFolderStore --> BuildUnitFileDocument
  JsonSystemFolderStore --> ItemRef
```

## Flow: open a system with build units

```mermaid
flowchart TB
  L[JsonSystemFolderStore.Load] --> C[read components/*.json]
  C --> B[read build-units/*/*.json]
  B --> N{folder = componentId<br/>and component exists?}
  N -->|no| X[SystemFolderException<br/>names the file]
  N -->|yes| R[SoftwareSystem.Restore]
```
