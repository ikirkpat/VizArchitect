# Flow: hint when this machine has no code artifacts (breakdown 4.1)

```mermaid
flowchart LR
  subgraph Api[Core.Api]
    C["IOpenSystem.Current: CodeArtifacts == Machine and HasNoCodeArtifacts NEW"]
    R["IOpenSystem.RefreshAllCode (unchanged)"]
  end
  subgraph VM[View models]
    M["SystemMapViewModel.ShowsNoCodeArtifactsHint NEW (on Changed)"]
  end
  subgraph Views
    H["Hint above the map: MapText.NoCodeArtifactsHint + Refresh All Code button NEW"]
  end
  C --> M --> H
  H -->|Refresh All Code| R
```

- Shown only while the system is This machine only, has at least one build unit, and none has
  generated code here. Read only systems show it without the button.
