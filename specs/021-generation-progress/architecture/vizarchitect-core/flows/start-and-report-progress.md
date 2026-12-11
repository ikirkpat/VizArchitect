# Flow: start a run and report progress (actions 1 and 2)

```mermaid
flowchart TB
  subgraph App["App (desktop or CLI)"]
    Start["Generate Code / Refresh All / confirm new build unit\nor code generate / refresh-all"]
    P["app's IProgress&lt;GenerationProgressDto&gt;"]
  end
  subgraph Api["Core.Api"]
    G["IOpenSystem.GenerateCode(units, progress)\nRefreshAllCode(progress)"]
  end
  subgraph Core["Core: Generating/"]
    CG["CodeGeneration.Run / RunAll"] --> RA["GenerationRun.ReadAll"]
    RA --> Q{"next build unit in queue"}
    Q --> BUP["new BuildUnitProgress(name, number,\nread + 1 + queued)"]
    BUP --> RD["adapter.Read(path, buildUnitProgress)"]
    RD --> MAP["map result; may enqueue new build units\n(total rises)"]
    MAP --> Q
    Q -- "queue empty" --> AP["Apply as one change → Changed"]
  end
  subgraph Adapter["CodePort.Net"]
    L["Report LoadingProject (total 0)"] --> LD["ProjectLoader.Load"]
    LD --> S1["ReadingMembers: start (N), then each Type.Member"]
    S1 --> S2["FindingCalls: start (N), then each member"]
    S2 --> S3["FindingInheritance: start only"]
    S3 --> S4["ReadingMethodFlows: start (N), then each member"]
  end
  Code[("user's code (.csproj, .cs)")]

  Start --> G --> CG
  RD --> L
  LD --> Code
  S1 & S2 & S3 & S4 -. "CodeReadProgress" .-> BUP
  L -. "CodeReadProgress" .-> BUP
  BUP -. "GenerationProgressDto" .-> P
```
