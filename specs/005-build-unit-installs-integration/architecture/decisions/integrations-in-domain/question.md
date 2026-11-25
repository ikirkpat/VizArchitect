# D1: Where do integrations live in Core's domain model?

## Decision (2026-11-25)

**A list on the system.** `SoftwareSystem.Integrations` holds every link; each end names its component and build unit.

## What this decision is solving

A link ("integration") joins a source point on one build unit to a target point on another,
following a pattern (request breakdown 5, 6). Core must keep every link, check the loop and
"already linked" rules across links (4.1.1, 4.1.2), remove links when a build unit or component
goes (11.1), and keep them when a build unit's ID changes (11.2). Today the domain has nowhere for
links.

| Current state | Where |
|---|---|
| The system holds components; each component holds its build units | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:87`, `Component.cs` |
| Removing or editing a build unit rebuilds its component's list | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:177`, `:199` |
| Removing a component drops it with its build units | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:146` |
| A saved system is rebuilt through the same rules | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:34` |
| Request 003 put build units inside their component (its D1) | `specs/003-component-build-units/architecture/decisions/build-units-in-domain/question.md` |

## What's fixed

- An `Integration` is an immutable value in `Systems/`: source build unit, source point ID, target
  build unit, target point ID, pattern ID. It has no ID or name of its own (request OQ7).
- The built-in patterns and points are a fixed catalog in Core (`Integrations/`), not saved
  (request OQ8). Links refer to them by ID.
- Every rule is checked in `SoftwareSystem` and throws `DomainRuleException`
  (`docs/architecture/modules/VizArchitect.Core.md`, "Domain rules live in `Systems/`").
- Every change goes through `OpenSystem.Apply` as an `ISystemChange`.
- How links are written to the folder is D2.

## The question

> "Does the system, the component, or the source build unit hold the links?"

## Why it matters

The holder decides how simple the rules are to write and to keep correct. The loop check walks
links across many build units. Removing or re-IDing a build unit must fix links that point at it
from elsewhere. The product notes plan links across components later (request OQ10), and the
module doc asks for every rule to live in `Systems/`, checked before anything changes.

## Options

| Option | File | Summary |
|---|---|---|
| A list on the system | [system-list.md](system-list.md) | `SoftwareSystem.Integrations`: one flat list. Each end names its component and build unit. |
| A list on each component | [component-list.md](component-list.md) | `Component.Integrations`: the links between that component's build units. |
| On the source build unit | [source-build-unit.md](source-build-unit.md) | `BuildUnit.Integrations`: the links that start at it, like a project file's references. |

## Recommendation

**A list on the system.** The loop check, "already linked", and the clean-up on remove or ID change
all work over one list, in one place. Links across components (planned, OQ10) then need no move.
A list on each component would be the better choice if links were never to cross components,
because then removing a component takes its links with it for free.
