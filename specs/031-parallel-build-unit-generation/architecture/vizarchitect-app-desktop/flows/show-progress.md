# Flow: showing progress on the loading screen (breakdown 6, 6.1–6.5)

```mermaid
flowchart LR
  subgraph Core["Core"]
    BUP["BuildUnitProgress ×N\n(under the run's report lock)"]
  end
  subgraph VM["View models"]
    GPV["GenerationProgressViewModel.Report"]
    Kind{"Stage == Finished?"}
    Up["add / update line for BuildUnit"]
    Rm["remove its line"]
    Post["post one UI update"]
  end
  subgraph View["Loading screen"]
    Txt["Generating code…\nX of Y build units done\nName · Stage · member i of N · Type.Member (per line)"]
  end
  BUP -. "GenerationProgressDto" .-> GPV --> Kind
  Kind -- no --> Up --> Post
  Kind -- yes --> Rm --> Post
  Post --> Txt
```

When the run ends, however it ends, `SystemMapViewModel` calls `Clear()` and hides the screen, as
today (6.4). The map stays covered while the run goes (6.5).
