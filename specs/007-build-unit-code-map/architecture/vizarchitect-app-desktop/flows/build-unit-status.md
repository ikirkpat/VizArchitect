# Flow: See a build unit's last-generated time, "code not found" and new marks (request 1.3.1, 1.7, 5.6)

```mermaid
flowchart TB
  U((Architect)) -->|any level showing build unit boxes| L

  subgraph View["Map"]
    C[MapCanvas draws under the name:<br/>StatusText, code-not-found badge, new badge]
    T[tooltip on the code-not-found badge: CodeProblem]
  end

  subgraph VM["App view models"]
    L[ComponentLevelViewModel / CodeLevelViewModel Reload]
    B[MapBoxViewModel.StatusText:<br/>MapText.GeneratedFormat time, or MapText.NeverGenerated<br/>IsCodeNotFound, IsMarkedNew]
  end

  subgraph Api["Core.Api"]
    CUR[Current → BuildUnitDto<br/>LastGeneratedAt, CodeProblem, IsMarkedNew]
    CM[CodeMapFor → CodeBoxDto same fields]
  end

  subgraph Core
    M[SystemMapper: BuildUnit.Code + OpenSystem.MarkedNew]
  end

  L --> CUR --> M
  L --> CM --> M
  L --> B --> C --> T
```

`MarkedNew` lives on `OpenSystem` only, so the marks go when the app closes or another system
opens (OQ19). A build unit whose last read failed keeps its old contents (U6).
