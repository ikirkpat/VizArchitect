# VizArchitect.Core.Api: contract changes

No HTTP endpoints. Changes to the in-process contract front ends call.

```text
IOpenSystem.GenerateCode [CHANGED]
  in:  buildUnits: BuildUnitRef[], progress: IProgress<GenerationProgressDto>,
       buildUnitsAtOnce: int? = null            [NEW]  null → this machine's setting
  out: Task
  errors: DomainRuleException, EditLockedException (unchanged)
         ArgumentOutOfRangeException            [NEW]  buildUnitsAtOnce < 1

IOpenSystem.RefreshAllCode [CHANGED]
  in:  progress: IProgress<GenerationProgressDto>,
       buildUnitsAtOnce: int? = null            [NEW]
  (rest unchanged)

GenerationProgressDto [CHANGED]
  BuildUnit: BuildUnitRef                       [NEW]
  BuildUnitName: string
  BuildUnitsDone: int                           [NEW, replaces BuildUnitNumber]
  BuildUnitTotal: int
  Stage: GenerationStage                        (+ Finished [NEW])
  MemberName: string?
  MemberNumber: int
  MemberTotal: int
```

## CodePort (adapter contract)

```text
ICodeAdapter.Read [CHANGED]
  in:  projectFilePath: string, progress: IProgress<CodeReadProgress>,
       cancel: CancellationToken                [NEW]  set when the run fails; stop early
  out: Task<CodeReadResult>
  errors: OperationCanceledException            [NEW]  only when cancel is set
  (may now be called for several projects at once)

CodeReadProgress [CHANGED]
  ProjectPaths: string[]?                       [NEW]  set only on a projects-found report
  static ProjectsFound(paths: string[])         [NEW]  reported once, at most, after the project opens
```

## Machine settings file

```text
<app-data>/VizArchitect/generation.json         [NEW]
  { "buildUnitsAtOnce": int }                   missing file / missing, non-integer or < 1 → 5
```
