# Flow: drag packages into or out of a group (request 4.1–4.3)

```mermaid
flowchart LR
  User([Architect]) --> Dr[Drag a selected box]
  subgraph Map
    Dr --> Mv[BoxPlacements.MoveAll: every shown selected box; packages inside groups move free, not clamped]
    Mv --> Rel[Release] --> T[PackageDrop.TargetOf: every dragged box a package? group box under pointer? left its group?]
    T -- mixed or no change --> Stay[boxes just move]
  end
  subgraph ViewModels
    T -- onto a group --> In[Level.DropPackages names, group] --> Ex[add group to expanded set]
    T -- out of their group --> Out[Level.DropPackages names, null]
  end
  subgraph Core[Core.Api]
    In --> C[IOpenSystem.MovePackagesToGroup names, groupId, home = level scope]
    Out --> C2[IOpenSystem.MovePackagesToGroup names, null, home]
  end
  C --> Ch[Changed] --> Re[Level reloads]
  C2 --> Ch
```

A rule error (for example in read-only mode or a refused plan change) is shown with `ShowError`,
and the reload puts the boxes back.
