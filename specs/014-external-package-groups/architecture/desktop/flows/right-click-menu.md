# Flow: right-click menu for a selection (request 2)

```mermaid
flowchart LR
  User([Architect]) --> P[Right-click]
  subgraph Map
    P --> Q{on a selected box?}
    Q -- no --> R[Selection.Replace with that box or nothing]
    Q -- yes --> K[keep selection]
    R --> O[OpenMenu]
    K --> O
    O --> E{Level.HasMenuItems?}
    E -- no --> X[open nothing]
    E -- yes --> Show[open BoxMenu / LineMenu / MapMenu]
  end
  subgraph ViewModels
    O -.-> B[BoxMenuItems: several shown selected? SelectionMenuItems : per-level items]
    B --> S[SelectionMenuItems: Group Packages if every selected box is a package, Remove if every item CanRemove]
  end
```

A menu with only disabled items still opens; one with no items doesn't, including the empty-space menu.
