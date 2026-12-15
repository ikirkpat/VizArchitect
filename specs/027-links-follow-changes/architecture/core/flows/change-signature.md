# Flow: Change a member's signature under a plan (request 5, 6, 7)

The edit itself doesn't change: Edit on a member's box or the CLI's code edit folds a `Changed`
entry as today (and drops it, or its fields, when edited back to the code). The next read marks
the followers.

```mermaid
flowchart LR
  subgraph Apps[Desktop / CLI unchanged]
    U[Edit member, CLI code edit]
  end
  subgraph Api[Core.Api / ApiAdapters]
    A[OpenSystemApi.EditCodeNode unchanged]
    DI[ServiceCollectionExtensions.PortsFrom: PlanningHelp into ports CHANGED]
  end
  subgraph Editing[Core Editing]
    SE[SetPlanEntryChange: PlanEditor.Fold keeps only differing fields unchanged]
    OS[OpenSystem: PlannedView = OverlayMerge.Build with SignatureRule.For PlanningHelp CHANGED]
  end
  subgraph Planning[Core Planning]
    PS[PlannedSystem.StatusOf CHANGED]
    CF[ChangeFollowers NEW, built once]
    SR{SignatureRule NEW: id, name, kindLabel, or a detail with IsSignature?}
    L[links whose target is the member]
    C[their sources: callers]
    S[flow steps whose used member is the member]
    MK[Modified, unless own status is New or Removed]
    H[ripple Modified up from each follower]
  end
  subgraph Adapter[CodePort.Net]
    CS[CSharpPlanningHelp: parameters, returnType IsSignature CHANGED]
  end
  subgraph Store[(plan file)]
    F[member's Changed entry only]
  end

  U --> A --> SE --> F
  SE --> OS --> PS --> CF
  DI -.-> OS
  CF --> SR
  SR -.help.-> CS
  SR -- yes --> L --> C
  SR -- yes --> S
  L --> MK
  C --> MK
  S --> MK
  MK --> H
```

- Description-only or move-only changes find no signature field: nothing is marked (6.1).
- Edited back to the code, or reverted: the entry (or its signature fields) is gone, so
  `ChangeFollowers` finds nothing to mark (6.3).
