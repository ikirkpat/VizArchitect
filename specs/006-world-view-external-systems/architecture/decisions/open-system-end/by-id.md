# Option: By its ID

A link end for the open system is `LinkEnd.ForSystem(systemId)`. Files store the ID, like any other target.

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `EditDetails` re-points links whose end is the old system ID; external system IDs and names checked against the open system's, and the open system's against theirs |
| Editing | `Changes/EditSystemDetailsChange.cs` | [CHANGED] on an ID change, also writes the files of external systems whose links point at the open system |
| Storage | `SystemLinkFileDocument.cs` | [NEW] `SourcePoint`, `TargetSystem` (an ID), `TargetPoint`, `Pattern` |
| Storage | `JsonSystemFolderStore.cs` | [CHANGED] resolves `TargetSystem` against the open system's ID or an external system's ID |

## API contract change

None beyond the one-list change: the open system's end is `LinkEndRef.ForSystem(Current.Id)`.

## Trade-offs

- ✅ Every end is named the same way, in memory and in files.
- ✅ Files read plainly: `"targetSystem": "orders-api"`.
- ✅ The app keys the open system's box and its link ends by the same ID.
- ⚠️ An open system ID change writes the files of external systems that link to it, and needs a
  re-point step in `EditDetails`.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    EditDetails(id, ...) [CHANGED] re-points system link ends
  }
  class LinkEnd {
    ForSystem(systemId)
    ForExternalSystem(id)
  }
  class SystemLinkFileDocument {
    [NEW]
    SourcePoint
    TargetSystem: string (ID)
    TargetPoint
    Pattern
  }
```

## Flow: change the open system's ID

```mermaid
flowchart LR
  E[EditSystemDetailsChange.ApplyTo] --> S[SoftwareSystem.EditDetails<br/>re-point ends: old ID → new ID]
  S --> F[(pending: system.json, component files,<br/>external system files linking to it)]
```
