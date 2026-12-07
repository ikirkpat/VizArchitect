# D1 option A: Key plans by their file place

Every plan carries where its file is. That place is its key everywhere a plan is named.

## Changes

| Layer | File | Change |
|---|---|---|
| Domain | `Planning/PlanPlace.cs` [NEW] | Value: `InPlansFolder(fileName)` or `AtFile(fullPath)`; `FileName`, `IsInPlansFolder` |
| Domain | `Planning/Plan.cs` [CHANGED] | + `Place`; `WithPlace(place)` |
| Domain | `Systems/SoftwareSystem.Plans.cs` [CHANGED] | Plans found by place; ID unique only among plans in the plans folder; `AttachPlan` for a loaded outside plan; `MovePlan(place, newPlace)` |
| Editing | `Editing/Changes/*Plan*Change.cs` [CHANGED] | Name the plan by `PlanPlace`, not ID. `EditPlanChange` renames the file only if it was named after the old ID |
| Storage | `Storage/ItemRef.cs` [CHANGED] | `ForPlan(PlanPlace)` |
| Storage | `Storage/JsonSystemFolderStore.cs` [CHANGED] | `FilePathOf` uses the place; `LoadPlans` accepts any file name in `plans/`; new `LoadPlanFile(path)`; relative pointer worked out from the plan file's folder |
| API | `PlanRef.cs` [NEW], `PlanDto.cs`, `IOpenSystem.cs` [CHANGED] | See the contract |
| Desktop | `MainWindowViewModel.cs`, `SystemMapViewModel.cs`, `PlanDialogViewModel.cs`, plan-aware levels [CHANGED] | Use `OpenPlan` (a `PlanRef`) where they used `OpenPlanId` |
| CLI | `SystemFolderRunner.cs`, `PlanEdit.cs`, `OutputMapper.cs` [CHANGED] | Turn `--plan` into a `PlanRef`; print the plan's path |

## API contract change

```text
PlanRef            [NEW]  record struct (string? FileName, string? FilePath)  ForPlansFolder(name) | ForFile(path)
PlanDto            + Ref PlanRef, + FilePath string? (null until the system is first saved), + IsRecent bool
IOpenSystem.OpenPlan        PlanDto? [CHANGED from OpenPlanId ItemId?]
IOpenSystem.OpenPlan(PlanRef)                    [CHANGED from ItemId]
IOpenSystem.OpenPlanFile(string planFilePath)    [NEW] load a plan file against this system and open it
IOpenSystem.StartPlan(id, title, desc, links, string? filePath)   [CHANGED + filePath; null = plans folder]
IOpenSystem.EditPlan(PlanRef, id, title, desc, links)             [CHANGED key]
IOpenSystem.DeletePlan(PlanRef)                                   [CHANGED key]
IOpenSystem.SavePlanAs(string planFilePath)                       [NEW]
throws DomainRuleException: same-ID plan in the plans folder (OQ24)
```

## Trade-offs

- ✅ One way to name a plan, so same-ID copies and archives just work.
- ✅ Recent plans are real plans in the list. Open Plan… and `system show` read one list.
- ✅ Save As is "change the open plan's place, then save".
- ⚠️ A wide rename: every API caller of plan IDs moves to `PlanRef` (about 15 app files, plus their tests and fakes).
- ⚠️ Loading the system now also reads up to 10 recent plan files.

## Class diagram

```mermaid
classDiagram
  class Plan { Id; Title; Place: PlanPlace; Entries }
  class PlanPlace { FileName; FilePath; IsInPlansFolder }
  class SoftwareSystem { Plans; PlanAt(place); AttachPlan(plan); MovePlan(place, newPlace) }
  class IOpenSystem { <<interface>> Plans; OpenPlan; OpenPlan(PlanRef); OpenPlanFile(path); SavePlanAs(path) }
  class PlanRef
  SoftwareSystem "1" --> "*" Plan
  Plan --> PlanPlace
  IOpenSystem ..> PlanRef
```

## Flow: open a plan from the list

```mermaid
flowchart LR
  App[Desktop / CLI] -->|OpenPlan PlanRef| Api[OpenSystemApi]
  Api --> OS[OpenSystem: open plan = place]
  OS --> Sys[SoftwareSystem.PlanAt place]
  Sys --> Merge[OverlayMerge → PlannedView]
```
