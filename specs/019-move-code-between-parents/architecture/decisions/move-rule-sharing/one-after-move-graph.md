# D5 option A: One after-move graph

## Changes

| Layer | File | Change |
|---|---|---|
| Systems | `BuildUnitDependencies` | A value, not static: `Of(system)` counts, per pair of build units, the saved "package reference" links and the code links between them. `WithMove(movedLinks, fromOwner, toOwner)` returns the counts after a move (moved links' old ends lose a count, new ends gain one). Asks: `Loop()` (path or null), `LinksNeeded()`, `LinksUnused(owners)` |
| Systems | `CodeMoveLinks` | New small record: the code links into or out of a moved subtree, found once per item (`Of(system, owner, key)`) |
| Systems | `LinkPaths` | New: `Find<T>(from, to, next)` → path or null, breadth-first. `Reaches` uses it (path != null), and `Loop()` uses it to name the loop |
| Systems | `SoftwareSystem` | `CodeMoveVerdictFor(owner, key, toOwner, toParent, dependencies, movedLinks)` → `CodeMoveVerdict` (refusal reason, or the links the move adds and leaves unused) = `CodeMoveRefusalOf` then the after-move graph. `MovePlannedCodeNode` asks it before moving and throws on a reason. `PlannedCodeMoveTargetsFor` builds the graph and moved links once and asks it per target. `RequireNoBuildUnitLoop` and `LoopAfterMove` are dropped |
| ApiAdapters | `OpenSystemApi` | `PrepareMove` asks `CodeMoveVerdictFor` on the snapshot's shown system: no `Copy` |

## Trade-offs

- ✅ One rule, one function: the move, the check and the targets can't disagree.
- ✅ No system copies; the graph is built once per snapshot (per move during a plan merge).
- ✅ The saved-link loop check and the build-unit loop share one path finder.
- ⚠️ The graph keeps counts, not just "depends or not", so a move only removes the dependencies
  its own links made. It needs careful unit tests of `WithMove`.
- ⚠️ The move checks the loop before moving instead of after, so the graph must see the plan's
  shown system as it is at that point of the merge (it does: it's built from `this`).

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    +MovePlannedCodeNode() asks CodeMoveVerdictFor, throws on a reason
    +CodeMoveVerdictFor(owner, key, toOwner, toParent, deps, moved) CodeMoveVerdict
    +PlannedCodeMoveTargetsFor(owner, key) CodeMoveTargets
    +CodeMoveRefusalOf() string?
    -Reaches() uses LinkPaths
  }
  class BuildUnitDependencies {
    +Of(system)$
    +WithMove(moved, fromOwner, toOwner) BuildUnitDependencies
    +Loop() path?
    +LinksNeeded()
    +LinksUnused(owners)
  }
  class CodeMoveLinks { <<record>> +Of(system, owner, key)$ }
  class LinkPaths { <<static>> +Find(from, to, next) path? }
  class CodeMoveVerdict { <<record>> RefusedReason; LinksAdded; LinksUnused }
  SoftwareSystem --> BuildUnitDependencies
  SoftwareSystem --> CodeMoveLinks
  SoftwareSystem --> CodeMoveVerdict
  BuildUnitDependencies --> LinkPaths
  SoftwareSystem --> LinkPaths
```

## Flow: every caller, one verdict

```mermaid
flowchart LR
  Move[MovePlannedCodeNode, in the merge] --> V
  Check[CodeMoveCheckFor, one target] --> V
  Targets[CodeMoveTargetsFor, each target] --> V
  V[CodeMoveVerdictFor] --> R[CodeMoveRefusalOf: kind, inside itself, same name]
  V --> G[deps.WithMove moved links → Loop, LinksNeeded, LinksUnused]
  G --> P[LinkPaths.Find]
```
