# D4 option B: the caller's grouping everywhere

## Changes

As option A for the port, the reads, `SystemDto`, the removals and the CLI, plus:

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.EditCodeNode`, `AddCodeNode`, `MoveCode`, `Changes()` | [CHANGED] `+ CodeGrouping grouping` |
| Core | `CodeNodeEntry.FieldsIn`, `PlanItemRef.CodeParentOf`, `OverlayMerge` | [CHANGED] take the grouping from the call |
| Desktop | every planning write | [CHANGED] passes the window's grouping |

## Trade-offs

- ✅ What's recorded matches what that window showed.
- ⚠️ The same edit recorded from two windows (or the CLI) can hold different parents.
- ⚠️ Writes depend on screen state, against "product rules in Core".
- ⚠️ A wider Core.Api change: every planning write gains a parameter.

## Class diagram

```mermaid
classDiagram
  class IOpenSystem {
    EditCodeNode(…, grouping) [CHANGED]
    AddCodeNode(…, grouping) [CHANGED]
    MoveCode(…, grouping) [CHANGED]
    Changes(grouping) [CHANGED]
  }
  CodeNodeEntry --> CodeGrouping : from the call
```

## Flow: edit a planned code item

```mermaid
flowchart LR
  W["window grouping"] --> E["EditCodeNode(…, grouping)"] --> P["parent = ParentIn(grouping)"] --> K["KeyFor(parent)"] --> V[".vap entry Parent"]
```
