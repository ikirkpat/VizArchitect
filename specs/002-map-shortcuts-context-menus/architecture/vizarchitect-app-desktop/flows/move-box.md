# Flow: Move a component's box (request breakdown 2)

```mermaid
flowchart TB
  U((Architect)) -->|press on a box, drag, let go| P

  subgraph View["MapCanvas"]
    P[OnPointerPressed: BoxPlacements.BoxAt<br/>→ SelectedBox = box, focus, start drag]
    M[OnPointerMoved: past a few pixels<br/>→ BoxPlacements.Move key to pointer]
    R[Render]
  end

  subgraph VM["View models"]
    SEL[SystemMapViewModel.SelectedBox]
  end

  subgraph Later["Any later change"]
    CH[OpenSystem.Changed → ReloadBoxes<br/>→ Boxes changed]
    SY[BoxPlacements.Sync once per layout pass:<br/>known keys keep their spot]
  end

  P -->|two-way binding| SEL
  P --> M --> R
  CH --> SY --> R
```

`ReloadBoxes` clears and refills `Boxes`, so the canvas syncs placements once, before its next
measure, not on each collection event. Positions are never saved and never become unsaved work. A
new box list (another system opened or started) clears all placements and runs `BoxLayout` again.
