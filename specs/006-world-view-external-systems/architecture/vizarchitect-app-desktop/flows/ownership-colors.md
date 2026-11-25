# Flow: Show ownership colors (request breakdown 8, 8.1–8.4)

```mermaid
flowchart TB
  subgraph VM["App view models"]
    W[WorldLevelViewModel: open system's box IsExternal=false;<br/>external boxes IsExternal=true]
    O[SystemLevelViewModel, ComponentLevelViewModel:<br/>IsExternal=false by default]
  end

  subgraph View["Map"]
    C{MapCanvas.DrawBox: box.IsExternal?}
    G[fill ExternalBoxFill: gray]
    B[fill OwnedBoxFill: very light blue]
    L[border from BoxLook:<br/>normal / selected / target / not-allowed]
  end

  W --> C
  O --> C
  C -->|yes| G --> L
  C -->|no| B --> L
```

Color is app-only. Nothing about it is in Core, the API or the system folder.
