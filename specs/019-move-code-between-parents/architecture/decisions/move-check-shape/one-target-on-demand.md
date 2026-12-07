# D3 option B: One target on demand

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.CodeMoveCheckFor` | Safe from any thread (reads the snapshot) |
| ApiAdapters | `OpenSystemApi` | `CodeMoveCheckFor` copies the snapshot's shown system and applies the move |
| Desktop | `CodeMoveMenu` | When a box menu opens, Paste shows disabled, and the check runs in the background; Paste is enabled when it answers. Ctrl+V runs the check in the background, then pastes or shows the reason |

## Trade-offs

- ✅ One read; no per-target loop test to keep in step with `MovePlannedCodeNode`.
- ✅ Nothing is worked out for targets the planner never looks at.
- ⚠️ Every menu and Ctrl+V waits for a check; Paste flickers from disabled to enabled.
- ⚠️ A menu built as data now changes after it opens, which no menu does today.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    <<interface>>
    CodeMoveCheckFor(node, toParent) [CHANGED: any thread]
  }
  class CodeMoveMenu { ItemsFor(box): Paste pending; Paste(): check in background }
  CodeMoveMenu --> IOpenSystem
```

## Flow: cut, then paste

```mermaid
flowchart LR
  subgraph UI[UI thread]
    Cut[Cut] --> Mark[CodeCut, box faded]
    Menu[box menu opens] --> Pending[Paste disabled]
    Paste[Ctrl+V] --> Wait[wait]
  end
  subgraph BG[background]
    Pending --> C1[CodeMoveCheckFor box]
    Wait --> C2[CodeMoveCheckFor target]
  end
  C1 --> Enable[Paste enabled or not]
  C2 --> Move[ask, then MoveCodeNode]
```
