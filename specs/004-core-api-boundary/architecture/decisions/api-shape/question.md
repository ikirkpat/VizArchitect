# D1: What shape does the Core.Api contract take?

## Decision (2026-11-25)

**A method per action.** `ISystemSessions` starts and opens systems and returns an `IOpenSystem` with one method per user action, a `Current` snapshot `SystemDto`, and a `Changed` event carrying only an `ItemIdChange`.

## What this decision is solving

The app must reach Core only through `VizArchitect.Core.Api`: interfaces Core implements, plus DTOs
(structs or POCOs) for what crosses (request, Refactor goal). No domain entity may be in it. Today
the app reads Core's entities directly and edits the system by building Core's change classes and
passing them to `OpenSystem.Apply`.

| Current state | Where |
|---|---|
| Starting and opening a system: `SystemSessions.CreateNew`, `Open`, `CheckFolder` | `src/Core/VizArchitect.Core/Editing/SystemSessions.cs:11` |
| The app holds an `OpenSystem` and reads `OpenSystem.System` (a `SoftwareSystem` with `Component`s and `BuildUnit`s) | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs:54`, `ComponentLevelViewModel.cs:170` |
| Every edit is a change class the app builds and applies (`new AddBuildUnitChange(...)`, `OpenSystem.Apply`) | `src/Apps/VizArchitect.App.Desktop/ViewModels/BuildUnitDialogViewModel.cs:63` |
| Screens reload on `OpenSystem.Changed` and read the applied change to keep a box's spot through an ID change | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs:113`, `SystemMapViewModel.cs:168` |
| Code location: `CodeLocation`, `MachineCodeLocation`, `SetMachineCodeLocation`, `SetSharedCodeLocation`, `PickCodeLocationSource`, `CodePathFor` | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:75` |

## What's fixed

- Two new projects: `src/Core/VizArchitect.Core.Api` and `src/Core/VizArchitect.Domain.Common`
  (request; the design notes group projects by kind under `src/Core/`).
- `VizArchitect.Domain.Common` holds `ItemId`, `CodePath`, `CodeLocationSource`,
  `DomainRuleException` and `SystemFolderException`, moved from Core (namespace
  `VizArchitect.Domain.Common`). Core, Core.Api and the app reference it.
- DTOs are immutable `sealed record`s, or `readonly record struct`s for small ones, carrying
  Domain.Common types (request; module conventions: "small value types are immutable ... or are
  records").
- Write methods return nothing; screens reload on a change event (`docs/conventions/code-style.md`).
- Broken rules still throw `DomainRuleException`, unreadable folders `SystemFolderException`, with
  the same messages.
- `AddVizArchitectCore(options => ...)` in Core registers everything; only Core is in the container.

## The question

> "Is the open system an object with a method per action, or does the app send edit requests to
> one Apply method, and how does it read the system?"

## Why it matters

This is the contract every screen uses, and the request wants it "small and stable" so Core can
change behind it. The code style asks for write operations that return nothing and screens that
reload; the module doc says every change goes through one `Apply` inside Core. The shape decides how
many types the Api has and how much of Core's change model leaks into it.

## Options

| Option | File | Summary |
|---|---|---|
| A method per action | [method-per-action.md](method-per-action.md) | `ISystemSessions` starts and opens systems and returns an `IOpenSystem`. `IOpenSystem` has one method per user action (`AddComponent`, `EditBuildUnit`, `Save`, `SetMachineCodeLocation`, ...), a `Current` snapshot DTO of the system, and a `Changed` event whose args say only what screens need (an item's ID change). |
| Request DTOs and one Apply | [request-dtos.md](request-dtos.md) | Same `ISystemSessions` and snapshot, but edits are request records (`AddComponentRequest`, `EditBuildUnitRequest`, ...) sent to `IOpenSystem.Apply(request)`, mirroring today's change classes; the `Changed` event carries the request that was applied. |

## Recommendation

**A method per action.** Each action is one discoverable call with typed arguments, the Api has
about a dozen DTOs instead of twenty, and Core's change classes stay inside Core where the module doc
puts them. Request DTOs would be the better choice if edits had to be queued, sent elsewhere or
replayed (for example, a future plan feature that records changes outside Core).
