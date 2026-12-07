# D5 option B: Everything through the real move

## Changes

| Layer | File | Change |
|---|---|---|
| Systems | `SoftwareSystem` | `PlannedCodeMoveTargetsFor` copies the system and runs `MovePlannedCodeNode` per target, catching the reason. `LoopAfterMove` is dropped |
| Systems | `BuildUnitDependencies` | Stays static: `LoopIn`, `LinksNeeded`, `LinksUnused` on a moved system |

## Trade-offs

- ✅ One rule, and no new graph code.
- ⚠️ One system copy and one full dependency scan per target: on a big system, every Cut does
  thousands of copies. Off the UI thread, but Paste stays grayed out for a long time.
- ⚠️ `Reaches` and the build-unit loop still walk links separately.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    +PlannedCodeMoveTargetsFor() Copy + MovePlannedCodeNode per target
    +MovePlannedCodeNode() moves, then RequireNoBuildUnitLoop
  }
  class BuildUnitDependencies { <<static>> LoopIn(); LinksNeeded(); LinksUnused() }
  SoftwareSystem --> BuildUnitDependencies
```

## Flow

```mermaid
flowchart LR
  T[CodeMoveTargetsFor] --> Each[per target: Copy, MovePlannedCodeNode]
  Each --> Loop[BuildUnitDependencies.LoopIn on the copy]
```
