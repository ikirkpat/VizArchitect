# Flow: Work with one level of a folded box (request 4)

```mermaid
flowchart TB
  User([Architect]) --> Press{press on a label line}
  subgraph Map[Map control]
    Hit[BoxAt: innermost spot = that level]
    Tog[HandleTogglePress: the line's +/− toggle]
    Drag[StartDrag: BoxPlacements.Move of the chain top]
    Open[OpenBox on double-click]
    Menu[OpenMenu BoxMenu]
  end
  subgraph VM[View models]
    Sel[Selection.Replace level / SelectForMenu level]
    Items[BoxMenuItems for that level: Collapse, Hide, Show Connections…, Open in Editor, Remove]
    Keys[Ctrl+E, Ctrl+H, Ctrl+G, Delete on the selected level]
    Find[Find / change entry: select level, center on its spot]
    Act[Expand/Collapse, Hide, Open… → boxes change]
  end
  Press --> Hit
  Hit -- right --> Sel --> Menu --> Items --> Act
  Hit -- left on toggle --> Tog --> Act
  Hit -- left --> Sel --> Drag
  Hit -- double --> Open
  Keys --> Act
  Find --> Hit
  Act --> Again[fold-and-lay-out]
```

Find and plan change entries need no change: they select the level by key and center on its spot,
which is its label line, drawn in the selected look.
