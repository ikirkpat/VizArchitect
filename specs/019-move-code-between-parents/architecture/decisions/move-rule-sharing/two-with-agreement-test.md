# D5 option C: Keep two, test they agree

## Changes

None: the design as it stood after D3 and D4. `PlannedCodeMoveTargetsFor` uses
`BuildUnitDependencies.LoopAfterMove`; `MovePlannedCodeNode` moves and then calls
`RequireNoBuildUnitLoop`; a unit test runs both on the same cases.

## Trade-offs

- ✅ No more design work.
- ⚠️ The loop rule is written twice; the agreement test only covers the cases someone thought of.
- ⚠️ `CodeMoveCheckFor` still copies the system for each check.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    +MovePlannedCodeNode() moves, then RequireNoBuildUnitLoop
    +PlannedCodeMoveTargetsFor() LoopAfterMove per target
  }
  class BuildUnitDependencies { <<static>> LoopIn(); LoopAfterMove(); LinksNeeded(); LinksUnused() }
  SoftwareSystem --> BuildUnitDependencies
```

## Flow

```mermaid
flowchart LR
  Move[MovePlannedCodeNode] --> LoopIn[LoopIn on the moved system]
  Targets[PlannedCodeMoveTargetsFor] --> After[LoopAfterMove on the graph]
  Test[agreement test] -.-> LoopIn
  Test -.-> After
```
