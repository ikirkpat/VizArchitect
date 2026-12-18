# Flow: a run that goes wrong partway (breakdown 8.1, 8.3)

8.2 (a read throws) is in [read-one-build-unit.md](read-one-build-unit.md): `TaskCodeReads` turns the
exception into `CodeReadResult.WithProblem`, which then follows 8.1.

```mermaid
flowchart TB
  subgraph CoreGen["Core: Generating"]
    Res{"read result has Problem?"}
    Failed["ReadOutcome.Failed (keeps old contents)\nBuildUnitProgress.Finished"]
    Ok["mapped ReadOutcome\nBuildUnitProgress.Finished"]
    Carry["replay carries on"]
    Apply["Apply → one change"]
    Rule{"DomainRuleException /\nEditLockedException / unexpected"}
    Stop["ReadPool.CancelAll → adapters stop early\nawait WhenIdle; nothing applied"]
  end
  subgraph Apps["Apps"]
    DeskProb["Desktop: 'Some code couldn't be read:' dialog"]
    CliProb["CLI: answer lists codeProblem per build unit"]
    DeskRule["Desktop: rule message"]
    CliRule["CLI: rule / locked failure answer"]
  end

  Res -- yes --> Failed --> Carry
  Res -- no --> Ok --> Carry
  Carry --> Apply --> DeskProb
  Apply --> CliProb
  Rule --> Stop --> DeskRule
  Stop --> CliRule
```
