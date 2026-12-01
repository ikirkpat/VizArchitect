# D3: How do plan statuses and flags reach the front ends?

## Decision (2026-12-01)

**A. A field on each DTO.**

## What this decision is solving

Under a plan, every item a front end shows needs its plan statuses ("new", "removed", "modified",
"renamed", "moved", or "unchanged") and, if flagged, its problem (request 5, 6.3, 7.1). The desktop
colors boxes, lines, Find results and change-list entries; the CLI writes `planStatus` and
`planProblem` on every item.

| Today | Where |
|---|---|
| DTOs already carry session marks Core works out: `BuildUnitDto.IsMarkedNew` | `src/Core/VizArchitect.Core.Api/BuildUnitDto.cs:28` |
| …and on map boxes: `CodeBoxDto.IsMarkedNew`, `Distance`, `Spot` | `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs:35` |
| Map lines carry what Core worked out: `Mismatch`, `IsMissingReference`, `Breakdown` | `src/Core/VizArchitect.Core.Api/CodeLineDto.cs` |
| The CLI maps DTOs to its own output records | `src/Apps/VizArchitect.App.Cli/Output/OutputMapper.cs` |

## What's fixed no matter which option

- Core works out every status and flag, including ripple-up and rolled-up lines (all new → new, all
  removed → removed, otherwise modified). Front ends never work them out.
- A new Api value `PlanStatusDto(IReadOnlyList<PlanStatus> Statuses, string? Problem)`, and a
  `PlanStatus` enum in `VizArchitect.Domain.Common` (`New`, `Removed`, `Modified`, `Renamed`, `Moved`,
  `Unchanged`).
- The change tree comes from its own read, `IOpenSystem.PlanChanges`.

## The question

> "Should each DTO carry its own plan status, or should front ends look statuses up from one
> separate read?"

## Why it matters

The [Core.Api doc](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) says front
ends read the system only through DTOs, and `CodeMapFor` "does the map's thinking: the app passes
what's shown and expanded, and draws what comes back". Where statuses sit decides how much joining
each front end does.

## Options

| Option | File | Summary |
|---|---|---|
| A. A field on each DTO | [field-on-each-dto.md](field-on-each-dto.md) | `PlanStatus` (a `PlanStatusDto?`, null with no plan open) on `SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `ExternalPackageDto`, `IntegrationDto`, `CodeBoxDto`, `CodeLineDto`, `FoundItemDto`. |
| B. A lookup read | [lookup-read.md](lookup-read.md) | `IOpenSystem.PlanStatusOf(PlanItemRef)` answers one item's status; DTOs don't change. Front ends call it per item they show. |

## Recommendation

**A. A field on each DTO.** It's how the Api already carries what Core works out per item
(`IsMarkedNew`, `Distance`, `Mismatch`), it keeps "Core does the thinking, the app draws", and the
CLI gets `planStatus` on every item by mapping one more field. B would be better if many more
front ends were coming that never show plans, since it leaves every DTO as it is.
