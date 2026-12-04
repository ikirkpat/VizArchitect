# Flow: go back and forward (request 9.1–9.5, 9.7)

```mermaid
flowchart TB
  subgraph View[Views]
    Btn[Back / Forward buttons above the map] --> Cmd
    Keys[MainWindow: Alt+Left / Alt+Right key bindings] --> Cmd
    Mouse[MainWindow: mouse back / forward buttons] --> Cmd
    Canvas[MapCanvas: applies RestoreView; notes view after pan, zoom, fit]
  end
  subgraph VM[SystemMapViewModel]
    Cmd[GoBack / GoForward commands, off when the history can't move]
    Leave[history.Leave: selected key + level.View onto the current place]
    Move[history.Back or Forward: the place to show]
    Show[Level = place.Level, marked as moved by history]
    Restore[level.Select place.SelectedKey; level.RestoreView place.View]
    Visit[any other Level change: history.Visit, clearing forward places]
  end
  Cmd --> Leave --> Move --> Show --> Restore --> Canvas
```

- Each `SystemMapViewModel` has its own `NavigationHistory`, so a history lasts while its system
  is open (OQ35). The world view is a level of the same map, so going up to it keeps the history.
- Showing the level that's already shown adds nothing. Opening or closing a plan doesn't change
  the level, so it adds nothing (OQ33).
- A place's name is the last breadcrumb, set through `NameCurrent` each time the breadcrumbs are
  rebuilt while it's the place shown.
- A code or flow level re-reads when it's shown, as today, so the 1-second limit and the loading
  bar after 250 ms already cover going back to a flow.
