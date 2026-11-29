# Flow: Generate or refresh a build unit's code (request 1, 1.1.1, 1.3–1.6, 3.3, 3.4, 5.1–5.5, 6.1, 6.4, 6.6)

```mermaid
flowchart TB
  U((Architect)) -->|build unit box menu: Generate code / Refresh code| CMD

  subgraph VM["App view models"]
    CMD[ComponentLevelViewModel or CodeLevelViewModel<br/>GenerateCodeCommand]
    RUN[SystemMapViewModel.GenerateCode refs:<br/>IsGenerating from IOpenSystem.IsGenerating, busy overlay]
    DONE[re-read Current; problems of the requested<br/>build units → dialogs.ShowError]
  end

  subgraph Api["Core.Api"]
    GC[IOpenSystem.GenerateCode refs]
  end

  subgraph Gen["Core: Generating"]
    Q[CodeGeneration.Run: OpenSystem.IsGenerating = true,<br/>queue = requested]
    CHK{adapter, code location,<br/>code path set?}
    RD[ICodeAdapter.Read full path]
    PRB[outcome: problem<br/>keep old contents, set CodeProblem]
    REF[for each referenced project:<br/>CodePathFor → BuildUnitWithCodePath]
    MISS[BuildUnitNaming.FreeIdAndName<br/>→ planned add in user's component]
    NEVER{never generated<br/>and not yet in this run?}
    ENQ[enqueue it]
    PK[merge touched package nodes<br/>by name@version]
    CH[GenerateCodeChange: added units, outcomes,<br/>packages, generatedAt, run's new marks]
  end

  subgraph Adapter["CodePort.Net"]
    LD[ProjectLoader: MSBuildWorkspace → Compilation]
    SR[SymbolReader: public types + members, both parents]
    CF[CallFinder + InheritanceFinder → TargetResolver]
  end

  subgraph Edit["Core: Editing + Systems"]
    AP[OpenSystem.Apply → ApplyTo:<br/>AddBuildUnit for each added<br/>SetBuildUnitCode / SetBuildUnitCodeProblem<br/>ReplaceCodeSourceReferences<br/>SetExternalPackages drop unused]
    MK[OpenSystem.MarkNew added + chained]
    PD[(pending: build unit files of added units,<br/>code/c.b.json per read, external-packages/*.json,<br/>deletes for unused packages)]
    EV[Changed once]
  end

  CODE[(user's .csproj + .cs)]

  CMD --> RUN --> GC --> Q --> CHK
  CHK -->|no| PRB
  CHK -->|yes| RD --> LD --> CODE
  LD --> SR --> CF --> RD
  RD -->|Problem: not C#, not found, no SDK, not restored| PRB
  RD -->|nodes, links, refs, packages| REF
  REF -->|none found| MISS --> ENQ
  REF -->|found| NEVER
  NEVER -->|yes| ENQ --> Q
  NEVER -->|no: links resolve on read| PK
  RD --> PK
  PRB --> CH
  PK --> CH
  Q -->|queue empty| CH --> AP --> MK --> PD
  AP --> EV --> DONE
  AP -->|DomainRuleException| DONE
```

- A build unit whose code isn't C# gets the adapter's problem ("… isn't a C# project file") and
  stays empty (1.4).
- `SetBuildUnitCode` replaces nodes and links as a whole, so items gone from the code are removed
  (1.6). A package whose nodes are no longer touched by any build unit is removed (6.6).
- A chained build unit that can't be generated is saved with its problem and the run carries on
  (OQ16); links into it show the mismatch warning (see `mismatch-refresh.md`).
- A referenced project outside the code location can't be a build unit, so it's kept as an
  external package named after the project.
- Generating is unsaved work until File → Save (OQ3).
