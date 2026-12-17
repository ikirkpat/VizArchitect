# Flow: the CLI's limit option and log (breakdown 3.1.3, 7, 7.1–7.4)

```mermaid
flowchart LR
  subgraph Cli["VizArchitect.App.Cli"]
    Cmd["code generate / refresh-all --parallel n"]
    Val{"n ≥ 1?"}
    Usage["usage failure answer\n(nothing read)"]
    Call["SystemFolderRunner.Change →\nGenerateCode / RefreshAllCode(progress, n)"]
    PL["ProgressLog.Report"]
    Fin{"Finished?"}
    Line["stderr: [done/total] Name · Stage · i/N Type.Member"]
    Ans["stdout: one answer, unchanged"]
  end
  subgraph Core["Core"]
    Run["run with limit n"]
  end
  Cmd --> Val
  Val -- no --> Usage
  Val -- yes --> Call --> Run
  Run -. "GenerationProgressDto" .-> PL --> Fin
  Fin -- no --> Line
  Fin -- yes --> Skip["no line"]
  Run --> Ans
```
