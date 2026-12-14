# Flow: each tab keeps its own back/forward history (action 12)

```mermaid
flowchart TB
  subgraph Views
    B["Back / Forward / back list / Alt+Left / Alt+Right /\nmouse back and forward buttons"]
  end
  subgraph VM["View models"]
    T["active MapTabViewModel.History (places, not level objects)"]
    LEAVE["Leave(selection, view) on the current place"]
    MOVE["Back() / Forward() / BackTo(place)"]
    SHOW["SystemMapViewModel.ShowPlace:\nLevel = LevelFor(place.Place), RestoreView, RestoreSelection;\na gone place shows the nearest place above"]
  end
  subgraph Api["Core.Api"]
    READ["CodeMapFor / MethodFlowFor"]
  end

  B --> T --> LEAVE --> MOVE --> SHOW --> READ
```

Back/Forward always stay in the active tab. With Ctrl or middle-click they open the place in a
new tab instead (action 1), and with Ctrl+Shift in a new window (action 2).
