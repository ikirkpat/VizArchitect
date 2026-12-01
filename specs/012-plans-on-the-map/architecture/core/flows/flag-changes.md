# Core flow: flag changes that no longer line up (request 7)

```mermaid
flowchart LR
  subgraph Triggers
    T1[OpenPlan]
    T2[Changed: a change to the actual state, generation, refresh]
    T3[reload of what another app saved]
  end
  subgraph Editing
    V[OpenSystem rebuilds PlannedView]
  end
  subgraph Planning
    M[OverlayMerge.Build]
    F0{Added entry, and the actual state now has that item from the code?}
    FC[PlanFlag: AlreadyInCodeReason]
    F1{Changed or Removed: item still in the actual state? Added: goes on}
    F2{SoftwareSystem method accepts it?}
    F[PlanFlag: entry + reason]
    OK[applied to the shown system]
  end
  subgraph ApiAdapters
    P[mappers: PlanStatus.Problem on the item's DTO and its PlanChangeDto]
  end
  T1 & T2 & T3 --> V --> M --> F0
  F0 -- yes --> FC
  F0 -- no --> F1
  FC --> P
  F1 -- no --> F
  F1 -- yes, or Added --> F2
  F2 -- DomainRuleException --> F
  F2 -- yes --> OK
  F --> P
  OK --> P
```

- A flagged `Changed` or `Removed` entry whose item still exists keeps the item drawn, with the
  problem on it. A flagged `Added` entry has nothing to draw, so its problem shows only in the change
  list (and in the CLI's `changes`).
- **An added item that now exists in the code** gets its own reason, `OverlayMerge.AlreadyInCodeReason`:
  "This already exists in the code." It's checked before the domain rules, so the planner sees good
  news rather than "ID already in use". It applies when an `Added` code node, package or code link
  has the same key in the same owner as one generation read, or an `Added` build unit has the same
  code path as an existing one. The planner can revert it; marking it "built" instead is a follow-up
  (see the system architecture).
- Other reasons are Core's own messages, for example "There's no component with the ID orders." or a
  domain rule's refusal.
- Nothing in a plan changes on its own: a flag stays until the planner edits or reverts the entry.
