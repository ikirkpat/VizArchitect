# Option: Component ID in the file name

## Changes

| Layer | Files | Change |
|---|---|---|
| Storage | `Storage/ItemRef.cs` | [CHANGED] `ForBuildUnit(componentId, buildUnitId)`; `BuildUnitId`; `IsBuildUnit` |
| Storage | `Storage/BuildUnitFileDocument.cs` | [NEW] `Id`, `Name`, `Description`, `CodePath`, `ComponentId` |
| Storage | `Storage/JsonSystemFolderStore.cs` | [CHANGED] `BuildUnitsFolderName = "build-units"`; file name `<component-id>.<build-unit-id>.json`; loads build units after components; refuses a file whose name and data disagree, or whose component doesn't exist; `FormatVersion = 2` |

## Folder shape

```text
<system folder>/
  system.json                       formatVersion: 2
  components/
    billing.json
    orders.json
  build-units/
    billing.api.json                { id: "api", componentId: "billing", codePath: "src/Billing.Api/Billing.Api.csproj" }
    orders.api.json                 { id: "api", componentId: "orders", ... }
```

## API contract change

None (the app has no API).

## Trade-offs

- ✅ One flat folder per level, like `components/`.
- ✅ Ownership is still read from the data; the name only keeps files apart.
- ✅ A component ID change renames files in one folder.
- ⚠️ The file name isn't only the item's ID (an exception to request 001 D2).
- ⚠️ A file renamed by hand so the name and data disagree is refused on open.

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
    Load() [CHANGED] build-units/
    Save() [CHANGED] build-units/
  }
  JsonSystemFolderStore --> BuildUnitFileDocument
  JsonSystemFolderStore --> ItemRef
```

## Flow: open a system with build units

```mermaid
flowchart TB
  L[JsonSystemFolderStore.Load] --> C[read components/*.json]
  C --> B[read build-units/*.json]
  B --> N{name = componentId.id<br/>and component exists?}
  N -->|no| X[SystemFolderException<br/>names the file]
  N -->|yes| R[SoftwareSystem.Restore<br/>same rules as adding]
```
