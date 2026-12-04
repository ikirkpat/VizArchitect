# Flow: jump back several places from the list (request 9.8)

```mermaid
flowchart LR
  subgraph View[SystemMapView]
    Split[Back SplitButton: main part runs GoBack] --> Flyout[drop-down part: MenuFlyout of BackPlaces, newest first]
  end
  subgraph VM[SystemMapViewModel]
    Pick[GoBackToCommand place]
    Leave[history.Leave on the current place]
    Jump[history.BackTo place: that place is current; the ones after it become forward places]
    Show[Level = place.Level; restore selection and view]
  end
  Flyout --> Pick --> Leave --> Jump --> Show
```

Back and its list are one `SplitButton`: the main part goes back one place, and the arrow part
opens the list (OQ37). Forward is its own button beside it. A gone place picked from the list is
handled as in [gone-place.md](gone-place.md).
