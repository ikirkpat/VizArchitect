# Flow: Empty-map hint (request breakdown 1.2, 1.2.1)

```mermaid
flowchart TB
  subgraph Core
    CH[OpenSystem.Changed<br/>or level switch]
  end

  subgraph VM["View models"]
    RL[Level.Reload: rebuild Boxes]
    EM[IsEmpty = Boxes.Count == 0<br/>EmptyHint:<br/>System → MapText.EmptySystemHint<br/>Component → MapText.EmptyComponentHint]
  end

  subgraph View
    HT[SystemMapView TextBlock over canvas<br/>Text = Level.EmptyHint<br/>IsVisible = Level.IsEmpty<br/>IsHitTestVisible = false]
    RC[right-click passes through<br/>to MapCanvas → MapMenu]
  end

  CH --> RL --> EM --> HT
  HT -.-> RC
```

With no system open, `SystemMapView` itself is hidden, so there's no hint.
