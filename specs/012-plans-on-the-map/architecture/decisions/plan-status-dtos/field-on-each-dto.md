# Option A: A field on each DTO

Each DTO a front end shows gains `PlanStatusDto? PlanStatus`, null when no plan is open.
`SystemMapper`, `CodeMapMapper` and the Find mapping fill it from the `PlannedSystem`.

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `PlanStatus.cs` [NEW] | enum |
| Api | `PlanStatusDto.cs` [NEW] | `readonly record struct PlanStatusDto(IReadOnlyList<PlanStatus> Statuses, string? Problem)` |
| Api | `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto` | `PlanStatusDto? PlanStatus = null` (last, optional) |
| Core / ApiAdapters | `SystemMapper`, `CodeMapMapper`, `OpenSystemApi.Find` | fill it from `PlannedSystem.StatusOf` |
| Core / CodeMaps | `CodeMapBuilder` | carries each box's and line's status (rolled-up lines combine theirs) |
| Desktop | `MapBoxViewModel`, `MapLineViewModel`, `FoundItemViewModel` | read `PlanStatus` for color |
| CLI | `OutputMapper` and output records | write `planStatus` (lower-case strings) and `planProblem` |

## API contract change

| DTO | Field |
|---|---|
| `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto` | `+ PlanStatusDto? PlanStatus` |
| `PlanStatusDto` [NEW] | `Statuses: PlanStatus[]`, `Problem: string?` |

## Trade-offs

- ✅ Same pattern as `IsMarkedNew`, `Distance`, `Mismatch`: Core decides, the app draws.
- ✅ One read gives a front end everything it shows; no extra calls per box.
- ✅ The CLI's "every item carries `planStatus`" is a field mapping.
- ⚠️ Nine DTOs change, and their constructors in tests and fakes gain an optional argument.

## Class diagram

```mermaid
classDiagram
  class PlanStatusDto {
    Statuses
    Problem
  }
  class CodeBoxDto {
    PlanStatus
  }
  class CodeLineDto {
    PlanStatus
  }
  class ComponentDto {
    PlanStatus
  }
  class FoundItemDto {
    PlanStatus
  }
  CodeBoxDto --> PlanStatusDto
  CodeLineDto --> PlanStatusDto
  ComponentDto --> PlanStatusDto
  FoundItemDto --> PlanStatusDto
```

## Flow: color a box

```mermaid
flowchart LR
  subgraph Desktop
    A[CodeLevelViewModel] --> B[MapBoxViewModel.PlanStatus] --> C[MapCanvas fill / border]
  end
  subgraph Core
    D[OpenSystemApi.CodeMapFor] --> E[CodeMapBuilder on shown system] --> F[CodeMapMapper + PlannedSystem.StatusOf]
  end
  A --> D
  F --> A
```
