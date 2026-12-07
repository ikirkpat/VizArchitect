# D3 option A: All targets on Cut

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem` | New read `CodeMoveTargetsFor(CodeBoxRef node) → CodeMoveTargetsDto`; `CodeMoveCheckFor` safe from any thread |
| Core.Api | `CodeMoveTargetsDto` | `(IReadOnlyDictionary<CodeBoxRef, string?> RefusedReasons)`: every code box and owner top, null when allowed |
| ApiAdapters | `OpenSystemApi` | Both reads use `ReadSnapshot`; `CodeMoveTargetsFor` works out the dependency graph once (`BuildUnitDependencies.Of`) and checks kind, name and loop per target |
| Systems | `BuildUnitDependencies` | `LoopAfterMove(graph, movedEdges, toOwner)` tests a target owner without copying the system |
| Desktop | `SystemMapViewModel` / `CodeCut` | The cut holds the targets once they arrive (`CodeCut.Targets`, null while checking) |
| Desktop | `CodeMoveMenu` | Paste is enabled from `Targets`; Ctrl+V reads them (waits for the run if it's still going); Paste then runs `CodeMoveCheckFor` in the background for the links |

## API contract change

```text
CodeMoveTargetsDto [NEW] sealed record (IReadOnlyDictionary<CodeBoxRef, string?> RefusedReasons)
IOpenSystem.CodeMoveTargetsFor(CodeBoxRef node) → CodeMoveTargetsDto   [NEW] read, any thread
IOpenSystem.CodeMoveCheckFor(node, toParent) → CodeMoveCheckDto        [CHANGED] any thread (snapshot)
```

## Trade-offs

- ✅ Menus and Ctrl+V answer at once; the work happens once, while the planner moves to the target.
- ✅ Same pattern as linking (`LinkTargetsFor` + `LinkingViewModel`).
- ✅ The dependency graph is worked out once for all targets.
- ⚠️ A second read, and a faster loop test than "copy and move" for the many-targets case, which
  must give the same answers as `MovePlannedCodeNode` (tested against it).
- ⚠️ Any `Changed` makes the targets stale; the cut runs `CodeMoveTargetsFor` again.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    CodeMoveTargetsFor(node) [NEW]
    CodeMoveCheckFor(node, toParent) [CHANGED: any thread]
  }
  class CodeCut { Node; Targets CodeMoveTargetsDto? [NEW] }
  class CodeMoveMenu { Cut(): targets in background; Paste(): check in background }
  class BuildUnitDependencies { Of(); LoopAfterMove() [NEW] }
  CodeMoveMenu --> IOpenSystem
  CodeMoveMenu --> CodeCut
  IOpenSystem ..> BuildUnitDependencies
```

## Flow: cut, then paste

```mermaid
flowchart LR
  subgraph UI[UI thread]
    Cut[Cut] --> Mark[CodeCut, box faded]
    Menu[box menu opens] --> Read[Paste enabled from Targets]
    Paste[Paste / Ctrl+V] --> Move[MoveCodeNode]
  end
  subgraph BG[background]
    Mark --> T[CodeMoveTargetsFor on the snapshot]
    Paste --> C[CodeMoveCheckFor on the snapshot: links]
  end
  T --> Read
  C --> Ask[ask about unused links] --> Move
```
