# Flow: package-group reads (request 3.8.2, 6, 7)

```mermaid
flowchart LR
  Agent([Agent]) --> C
  Agent --> P
  subgraph Commands
    C[package-group list / show, map show, system show] --> Run[SystemFolderRunner.Read]
    P[package add / edit] --> Run2[SystemFolderRunner.Change]
  end
  subgraph Core[Core.Api]
    Run --> Cur[Current.PackageGroups, under a plan the planned view]
    Run --> Map[CodeMapFor: group boxes, lines rolled up to closed groups]
    Run --> Ch[PlanChanges: package-group and package-in-group items]
    Run2 --> Pk[ExternalPackageDto.GroupId]
  end
  subgraph Output
    Cur --> G[PackageGroupOf + PlanStatusText]
    Map --> B[BoxOf: package-group ref]
    Ch --> T[ScopeText.Format]
    Pk --> PO[PackageOf: + group]
    G --> Ans[AnswerWriter]
    T --> Ans
    PO --> Ans
    B --> Ans
  end
  Ans --> Agent
```
