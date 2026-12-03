# Flow: select items (request 1.1–1.7)

```mermaid
flowchart LR
  User([Architect]) --> In
  subgraph Map
    In[Pointer press] --> M{modifiers and target}
    M -- plain on box/line --> R1[Replace with it]
    M -- plain on empty, drag --> Pan[Pan, as today]
    M -- plain on empty, click --> Clr[Clear]
    M -- CTRL on box/line --> T[Toggle it]
    M -- CTRL on box, drag --> Mv[Move selected boxes]
    M -- CTRL on empty, drag --> Rect[Draw rectangle] --> Rel[Release] --> In2[BoxPlacements.BoxesInside: fully inside, shown, every open depth, no lines]
  end
  subgraph ViewModels
    R1 --> Sel[MapSelection]
    Clr --> Sel
    T --> Sel
    In2 -- SHIFT held --> Add[Selection.Add] --> Sel
    In2 -- no SHIFT --> Rep[Selection.Replace] --> Sel
    Sel --> N[Level.NotifySelectionChanged: menus, CanExecute]
  end
  N --> D[Canvas redraws: selected border on every shown selected box and line]
```

On reload the selection keeps its keys; boxes no longer shown stay in it and are drawn selected
again when they come back.
