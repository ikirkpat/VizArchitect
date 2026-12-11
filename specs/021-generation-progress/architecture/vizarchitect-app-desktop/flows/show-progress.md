# Flow: show progress on the loading screen (action 3)

```mermaid
flowchart TB
  subgraph View["Views"]
    U["Generate Code / Refresh All / confirm"] 
    O["BusyOverlay: Generating code…\nbuild unit · stage · member"]
  end
  subgraph VM["ViewModels"]
    R["SystemMapViewModel.RunGeneration\nIsGenerating = true, GenerationProgress.Clear()"]
    GP["GenerationProgressViewModel.Report(dto)\nkeep latest; post once if none waiting"]
    APL["on UI thread: set BuildUnitText, StageText, MemberText"]
    END["finally: IsGenerating = false, Clear()"]
  end
  subgraph Api["Core.Api"]
    G["IOpenSystem.GenerateCode(units, GenerationProgress)\nRefreshAllCode(GenerationProgress)"]
  end
  Core[["Core run (see core flow)"]]

  U --> R --> G --> Core
  Core -. "GenerationProgressDto (reading thread)" .-> GP
  GP -. "SynchronizationContext.Post" .-> APL --> O
  G -- "Task ends (done or DomainRuleException)" --> END --> O
```
