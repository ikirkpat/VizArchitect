# Option: A fixed marker

A link end for the open system is `LinkEnd.ForTheSystem` with no ID, like `ItemRef.TheSystem`.
Files say "the open system" with a flag instead of an ID.

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/LinkEnd.cs` | [CHANGED] `ForTheSystem` (no ID) |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] external system IDs and names checked against the open system's; `EditDetails` unchanged for links |
| Storage | `SystemLinkFileDocument.cs` | [NEW] `SourcePoint`, `TargetSystem` (null for the open system), `TargetIsTheSystem`, `TargetPoint`, `Pattern` |
| Api | `LinkEndRef.cs` | [CHANGED] `ForTheSystem` (no ID) |
| App | `WorldLevelViewModel.cs` | [CHANGED] maps between the open system's box key (its ID) and the marker |

## API contract change

```text
LinkEndRef [CHANGED]
  static ForTheSystem      (Kind System, no Id)
```

## Trade-offs

- ✅ An open system ID change touches no link and writes no external system file.
- ⚠️ Two ways to name an end: by ID, or by the marker.
- ⚠️ Files carry a flag and a nullable ID, so they read less plainly.
- ⚠️ The world view maps between its box key (the ID) and the marker at every link.

## Class diagram

```mermaid
classDiagram
  class LinkEnd {
    ForTheSystem [NEW] no ID
    ForExternalSystem(id)
  }
  class SystemLinkFileDocument {
    [NEW]
    SourcePoint
    TargetSystem: string?
    TargetIsTheSystem: bool
    TargetPoint
    Pattern
  }
```

## Flow: change the open system's ID

```mermaid
flowchart LR
  E[EditSystemDetailsChange.ApplyTo] --> S[SoftwareSystem.EditDetails]
  S --> F[(pending: system.json, component files)]
```
