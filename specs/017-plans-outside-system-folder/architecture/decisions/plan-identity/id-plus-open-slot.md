# D1 option B: ID key, plus an open slot

Folder plans stay keyed by ID, as today. A plan opened from a file outside the plans folder goes
into one separate "opened file" slot on the open system.

## Changes

| Layer | File | Change |
|---|---|---|
| Editing | `Editing/OpenSystem.cs` [CHANGED] | + `OpenedPlanFile` slot (path and plan); the open plan is either an ID or the slot |
| Editing | `Editing/Changes/*Plan*Change.cs` [CHANGED] | Each change targets "plan with ID" or "the slot plan"; edit, delete and set-entry branch on which |
| Storage | `Storage/JsonSystemFolderStore.cs` [CHANGED] | `LoadPlanFile(path)` / `SavePlanFile(path, plan)` for the slot; folder plans unchanged |
| Settings | recent plans store | Holds path and title only; recents aren't loaded until opened |
| API | `IOpenSystem.cs`, `PlanDto.cs` [CHANGED] | See the contract |
| Desktop / CLI | plan commands [CHANGED] | Open Plan… lists folder plans (by ID) and recent files (by path) as two kinds of entry |

## API contract change

```text
RecentPlanDto              [NEW]  (string FilePath, ItemId Id, string Title)
IOpenSystem.RecentPlans    IReadOnlyList<RecentPlanDto>  [NEW]
IOpenSystem.OpenPlanFilePath string?  [NEW] (set while the slot plan is open; OpenPlanId is then its ID)
IOpenSystem.OpenPlanFile(string path) [NEW]
IOpenSystem.StartPlan(…, string? filePath) [CHANGED]
IOpenSystem.SavePlanAs(string path)        [NEW]
OpenPlan(ItemId), EditPlan(ItemId…), DeletePlan(ItemId)  unchanged; act on the slot when OpenPlanFilePath is set
```

## Trade-offs

- ✅ The API keeps `ItemId`, so far fewer callers change.
- ✅ Loading a system doesn't read recent plan files.
- ⚠️ Two kinds of plan in every plan action ("folder or slot?"). That's easy to get wrong.
- ⚠️ A slot plan with the same ID as a folder plan makes `EditPlan(id)` and `DeletePlan(id)` ambiguous. They have to mean "the slot" while it's open: a hidden rule.
- ⚠️ The list has two shapes (`PlanDto` and `RecentPlanDto`) that both apps have to merge.

## Class diagram

```mermaid
classDiagram
  class OpenSystem { OpenPlanId; OpenedPlanFile; OpenPlanFile(path); SavePlanAs(path) }
  class OpenedPlanFile { FilePath; Plan }
  class SoftwareSystem { Plans by ID }
  class IOpenSystem { <<interface>> Plans; RecentPlans; OpenPlanFilePath; OpenPlanFile(path) }
  OpenSystem --> SoftwareSystem
  OpenSystem --> "0..1" OpenedPlanFile
```

## Flow: open a recent plan

```mermaid
flowchart LR
  App[Desktop / CLI] -->|OpenPlanFile path| Api[OpenSystemApi]
  Api --> OS[OpenSystem: load file into slot]
  OS --> Merge[OverlayMerge with slot plan → PlannedView]
  App -->|EditPlan id| Api2[OpenSystemApi] --> Check{slot open?} -->|yes| Slot[edit slot plan]
  Check -->|no| Folder[edit folder plan by ID]
```
