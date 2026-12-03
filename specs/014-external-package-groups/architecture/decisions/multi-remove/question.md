# D3: How does removing several selected items reach Core?

## Decision (2026-12-03)

**B. One batch change.** Recorded as an exception to "each change class calls one `SoftwareSystem` method" in the Core module doc.

## What this decision is solving

Delete, Backspace and Remove remove every shown selected item, without asking (request 1.8.2,
OQ5). A selection can mix kinds: components, build units, external systems, links, code items and
packages (in a plan), and package groups (Ungroup).

| Today | Where |
|---|---|
| One remove method per kind on `IOpenSystem`, each one `ISystemChange` through `OpenSystem.Apply` | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:153,176,244,262,400,424` |
| Each `Apply` raises `Changed`; screens re-read on every `Changed` | `docs/architecture/modules/VizArchitect.Core.md` "Write methods return nothing" |
| Each level removes its own selected kind | `ComponentLevelViewModel.cs:377-387`, `CodeLevelViewModel.cs:268-300`, `WorldLevelViewModel.cs:~205` |

## What's fixed no matter which option

- Remove is offered only if every selected item can be removed on that level; a package group's
  "remove" is Ungroup.
- Several items are removed without asking; one item still asks as today.
- A removal that a rule refuses shows its error; the rest of the selection still goes.

## The question

> "Should the app remove each selected item with today's per-kind calls, or should Core take the
> whole list as one change?"

## Why it matters

The [Core module doc](../../../../../docs/architecture/modules/VizArchitect.Core.md) says each
change class calls one `SoftwareSystem` method, and every change raises `Changed`, which re-reads
the map. Several separate changes follow that pattern but re-read the map once per item; one
change for the list re-reads once but is a new kind of change that wraps others.

## Options

| Option | File | Summary |
|---|---|---|
| A. One call per item | [per-item-calls.md](per-item-calls.md) | The level loops over the shown selection and calls today's remove per kind. |
| B. One batch change | [batch-change.md](batch-change.md) | `IOpenSystem.RemoveItems(IReadOnlyList<PlanItemRef>)` applies one `RemoveItemsChange` wrapping each removal. |

## Recommendation

**A. One call per item.** It adds no new kind of change, reuses every existing rule and plan
path, and selections are usually a handful of items. B would be the better choice if people often
remove dozens of items at once on a large system, where a map re-read per item would feel slow.
