# Flow: scope into or expand a box (breakdown 2, 2.1)

```mermaid
flowchart TB
  P([Planner opens or expands a box, or goes back to a level])
  subgraph ViewModels
    O["SystemMapViewModel.OpenComponent / OpenCode / breadcrumb"]
    Lv["Level = new or kept level"]
    Hide["old level: IsShown = false"]
    Show["new level: IsShown = true"]
    Q{"first show or isOutOfDate?"}
    Keep["Show as it is"]
    E["CodeLevel / ComponentLevel: Expand (adds to Expanded)"]
    R["MapActivity.Run(ReloadAsync), with kept IdChanges"]
    Apply["Replace boxes and lines, if still current"]
  end
  subgraph CoreApi["Core.Api"]
    CM["Task.Run: CodeMapFor"]
  end
  subgraph Core
    B["CodeMapBuilder.Build on ReadSnapshot"]
  end
  P --> O --> Lv --> Hide
  Lv --> Show --> Q
  Q -- no --> Keep
  Q -- yes --> R
  P --> E --> R
  R --> CM --> B -- CodeMapDto --> Apply
```

Closing a code level (scope gone, or a grouping change) and closing the system call `Close()`,
which stops the level listening for `Changed`.
