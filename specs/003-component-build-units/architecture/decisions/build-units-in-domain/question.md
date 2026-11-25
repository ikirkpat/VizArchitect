# D3: Where do build units sit in Core's domain model?

## Decision (2026-11-25)

**Component holds its build units.** `Component.BuildUnits` is a read-only list; `SoftwareSystem`'s build unit methods replace the component with an updated copy.

## What this decision is solving

A component now owns build units, each with an ID, name, optional description and optional code
path (request 3). Their ID and name are unique within their component (OQ2). Removing a component
removes them; a component's ID change keeps them (request 7). Today a component has nothing below
it.

| Current state | Where |
|---|---|
| `Component` is immutable: ID, name, description, owner system ID | `src/Core/VizArchitect.Core/Systems/Component.cs:6` |
| `SoftwareSystem` checks every rule and replaces a component on edit | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:120` |
| A system ID change rebuilds every component with the new owner ID | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:140` |
| `Restore` rebuilds a saved system through the same rules | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:33` |

## What's fixed

- New `BuildUnit` (ID, name, description, code path, owner component ID) and `CodePath` (a relative
  path inside the code location) types in `Systems/`.
- Every rule is checked in `Systems/` and breaks with `DomainRuleException`
  (`docs/architecture/modules/VizArchitect.Core.md`); `SoftwareSystem` stays the one entry point
  the change classes call.
- New change classes `AddBuildUnitChange`, `EditBuildUnitChange`, `RemoveBuildUnitChange`, each
  naming the component and the build unit.
- `Restore` takes build units too and checks them through the same rules.

## The question

> "Does each component hold its own build units, or does the system keep one list of build units
> that each point at their component?"

## Why it matters

The module doc keeps the domain in `Systems/` with no outside dependencies, and the domain doc says
a component **has many** build units. The shape decides where the "unique within the component"
rule lives, and whether removing a component and changing its ID take its build units along by
construction or by extra code.

## Options

| Option | File | Summary |
|---|---|---|
| Component holds its build units | [component-holds-build-units.md](component-holds-build-units.md) | `Component.BuildUnits` is a read-only list. `SoftwareSystem`'s build unit methods find the component and replace it with one whose list has the change. Removing or re-IDing a component carries its list along. |
| One list on the system | [flat-list-on-system.md](flat-list-on-system.md) | `SoftwareSystem.BuildUnits` holds every build unit, each with its `ComponentId`. Removing a component also removes its build units; a component ID change rewrites theirs. |

## Recommendation

**Component holds its build units.** It matches the domain ("a component has many build units"),
keeps the uniqueness check to one component's list, and makes "removed with its component" and
"follows an ID change" true by construction. One list on the system would be the better choice if
build units were soon shared between components (modules, U5), which is a later request.
