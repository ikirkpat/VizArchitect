# D1: How is a plan stored, and how does it turn into what the map shows?

## Decision (2026-12-01)

**B. Item overlay.** In the main design, `OverlayMerge` applies the entries through
`SoftwareSystem`'s own methods in a fixed order (removals, then renames, moves and edits, then
additions, parents before children), so the domain rules are still checked only in `Systems/`, and
an entry a rule refuses is flagged with Core's message. That takes the place of the separate
`OverlayRules` the option write-up shows.

## What this decision is solving

A plan is a difference from the actual state (request 1.5). Core has to keep that difference, check
it against the domain rules, and turn it into "the system as if the plan were built". That result
has to include removed items (still drawn, in red), give each item its plan statuses (new, removed,
modified, renamed, moved, with modified rippling up), and flag changes that no longer line up when
the actual state moves under them (request 7).

| Today | Where |
|---|---|
| Every change is an `ISystemChange` that calls one `SoftwareSystem` method | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:279` |
| Domain rules are checked in `SoftwareSystem`, and a broken rule throws `DomainRuleException` before anything changes | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:203` |
| The open system holds one `SoftwareSystem`, the actual state with unsaved changes applied | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:113` |
| Every map level, Find result and DTO is worked out from that one `SoftwareSystem` | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:53`, `:70`, `:82` |
| One JSON file per item in the system folder | `docs/architecture/modules/VizArchitect.Core.md` ("The system folder: one JSON file per item") |

## What's fixed no matter which option

- Plans live in a new `Planning/` folder in `VizArchitect.Core` (no new project; see
  [Service Architecture](../../../../../docs/conventions/service-architecture.md)).
- Each plan is saved as one file, `plans/<plan-id>.json`, holding its details and its changes.
  It's a new `ItemRef` (`ItemRef.ForPlan`), so it's written and deleted through the normal
  pending-changes save.
- `SoftwareSystem` holds the system's plans (`Plans`), so plan edits are `ISystemChange`s that go
  through `OpenSystem.Apply`, take the edit lock, and wait for File → Save like any change.
- `CodeMapBuilder`, `ItemFinder` and `SystemMapper` keep working on a `SoftwareSystem`. Under a
  plan they're handed the **shown system**: the system as planned, with removed items put back, plus
  a status lookup they read from.

## The question

> "Should a plan keep the steps the planner took, and replay them over the actual state, or keep
> the planned end state of each item it touches, and lay that over the actual state?"

## Why it matters

This choice decides where the plan's rules are checked, how flags are found, and how hard revert
is. The Core module doc says every domain rule lives in `Systems/` and every edit goes through an
`ISystemChange` ("Every change goes through `OpenSystem.Apply`"). It also says to reuse existing
building blocks before adding new ones ([Code Style](../../../../../docs/conventions/code-style.md),
DRY).

## Options

| Option | File | Summary |
|---|---|---|
| A. Replay steps | [replay-steps.md](replay-steps.md) | The plan is an ordered list of steps, each one of today's change kinds (plus new ones for code items and packages). The shown system is a copy of the actual state with each step applied in turn. A step that no longer applies is flagged. |
| B. Item overlay | [item-overlay.md](item-overlay.md) | The plan is a set of per-item entries (added, removed, or the item's new fields), keyed by the item's place in the actual state. The shown system is the actual state with each entry merged in. An entry whose item is gone is flagged. |

## Recommendation

**A. Replay steps.** It reuses `SoftwareSystem`'s rules and the change classes as they are, so a
plan step obeys exactly the same rules as a change to the actual state. Flags fall out of the
replay: a step that throws `DomainRuleException` is flagged with that message. B would be better if
plans grew very long (thousands of steps) and replaying became slow, or if people needed to
hand-edit plan files, since an overlay reads more like the end result.
