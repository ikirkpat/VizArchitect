# D2: When should a build unit's or package's key lookup be built?

## Decision (2026-12-14)

**A. Build on first use** ([on-first-use.md](on-first-use.md)).

## What this decision is solving

Each `BuildUnitCode` and `ExternalPackage` gets a direct lookup from code key to code item. We need
to decide when that lookup gets built.

| Today | Where |
|---|---|
| Code items are a plain list, searched one at a time | `src/Core/VizArchitect.Core/Systems/BuildUnitCode.cs:42`, `ExternalPackage.cs:53` |
| A new `BuildUnitCode` or `ExternalPackage` is made in 24 places, often with the same `Nodes` and new links (for example, re-pointing links while a plan is laid over the system) | `SoftwareSystem.Code.cs:346`, `SoftwareSystem.Planning.cs:224`, `:517`, `SoftwareSystem.CodeMoves.cs:270`, … |
| Snapshots are read from background threads | `ReadSnapshot`, `docs/architecture/modules/VizArchitect.Core.md` |
| Existing remembered answers are built on first use (`Lazy<CodeIndex>`, `PlannedSystem.StatusOf`) | `docs/architecture/modules/VizArchitect.Core.md` |

## What's fixed no matter which option is picked

- The lookup lives inside `BuildUnitCode` and `ExternalPackage`, which never change once built.
- When keys repeat, the first code item wins (`TryAdd` in list order).
- A new `NodeOf(CodeKey)` method answers the lookup. `Nodes` stays as it is.

## The question

> "Should each owner build its key lookup the first time it's asked, or when it's created?"

## Why it matters

Building it when the owner is created costs work every time one is made. That happens often while
a plan is laid over the system, mostly to change links, not code items. Building it on first use
avoids that, but needs a thread-safe one-time build, because snapshots are read from background
threads. Both follow the conventions: the module doc already uses both a lazy build
(`Lazy<CodeIndex>`) and remembered answers on parts that never change.

## Options

| Option | File | Summary |
|---|---|---|
| A. Build on first use | [on-first-use.md](on-first-use.md) | A thread-safe `Lazy<…>` field, built the first time `NodeOf` is called. |
| B. Build on creation | [on-creation.md](on-creation.md) | The constructor builds the lookup. Simplest code. |

## Recommendation

**A.** Owners are remade often with the same code items (24 places, many in the plan overlay), so
building on creation could add up to a 4,922-item build on every link change. A lazy build costs
nothing until a lookup is asked for, and it matches how `CodeIndex` is already built. B is the
better choice only if measuring shows owners are rarely remade on the hot paths.
