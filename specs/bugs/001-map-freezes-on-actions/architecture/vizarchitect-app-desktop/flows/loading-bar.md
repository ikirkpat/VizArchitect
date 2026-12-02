# Flow: the loading bar while a map action runs (breakdown 3, 3.1, 3.2)

```mermaid
flowchart TB
  Start([A map action's slow part starts])
  subgraph ViewModels
    Run["MapActivity.Run(work)"]
    Busy["IsBusy = true (count + 1)"]
    D["delay(250 ms)"]
    Q{"still busy, same run?"}
    Bar["IsBarShown = true"]
    Done["work ends: count - 1; at 0, IsBusy = false, IsBarShown = false"]
  end
  subgraph View
    V["SystemMapView: thin bar across the top of the map"]
    In["MapCanvas, menus, palette: ignore actions while IsBusy; pan and zoom work"]
  end
  Start --> Run --> Busy --> D --> Q
  Q -- yes --> Bar --> V
  Q -- no --> Done
  Run --> Done
  Busy --> In
```

- `delay` is `Task.Delay` in the app and a fake in unit tests.
- Code generation keeps its own overlay (`IsGenerating`), unchanged.
