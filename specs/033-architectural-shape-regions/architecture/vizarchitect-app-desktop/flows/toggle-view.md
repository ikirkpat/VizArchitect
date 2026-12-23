# Flow: turn the Architectural Shape View on or off (breakdown 2.5.1, 3)

```mermaid
flowchart LR
  U([View → Architectural Shape View]) --> T
  Sp([Split to a new window]) --> VS[MapViewState carries IsShowingRegions]
  New([Any other new window]) --> On[Starts on]
  subgraph ViewModels
    T[MainWindowViewModel.ToggleRegions] --> S[SystemMapViewModel.IsShowingRegions]
    S --> Off{turned off?}
    Off -- yes --> Mv[Every tab on a region goes to MapPlace.Above]
    Off -- no --> Re
    Mv --> Re[Shown level reloads; hidden ones when next shown]
  end
  VS --> S
  On --> S
  subgraph Api[Core.Api]
    Re --> C[CodeMapFor: ShowsRegions]
  end
```

- It's window state: never saved, never unsaved work, and it works while read only.
- With the view off, "above" a region is the System level, since outer regions aren't shown either.
- The world and System levels read a code map for their boxes only while the view is on.
