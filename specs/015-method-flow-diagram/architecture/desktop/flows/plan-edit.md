# Flow: edit a method flow in a plan (request 7)

```mermaid
flowchart TB
  subgraph View[Views and Map]
    Pal[drag a step kind from the palette] --> Canvas[MapCanvas: drop on node or branch line]
    Drag[drag a step onto a node or branch line: no Core call at start] --> Canvas
    Panel[details panel: text, uses picker, Apply]
    Menu[right-click: Remove, Revert Change]
  end
  subgraph VM[View models]
    Level[MethodFlowLevelViewModel] --> Place[FlowPlace from drop target: parent, branch, after]
    Details[PlanItemDetailsViewModel] --> Picker[FlowUsesPicker: IOpenSystem.Find]
    Rev[PlanReverter: asks when dropping more than one change]
  end
  subgraph Api[Core.Api]
    W[AddFlowStep / MoveFlowStep / EditFlowStep / RemoveFlowStep]
    R[RevertPlanItem]
  end
  Canvas --> Level --> W
  Panel --> Details --> W
  Menu --> Level
  Menu --> Rev --> R
  W --> Changed[Changed: level re-reads MethodFlowFor]
  W -.->|DomainRuleException| Err[shown under the panel's fields or in a message box]
```

A dropped member use first opens a draft in the details panel, as the palette does today, and is
added when its member is picked. The palette and editing are off with no plan open, and while
another app holds the edit lock.
