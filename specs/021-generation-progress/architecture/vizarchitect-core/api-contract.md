# Core.Api contract changes

No HTTP endpoints. `IOpenSystem` (the in-process API both apps call):

```
GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits, IProgress<GenerationProgressDto> progress) : Task   [CHANGED: + progress]
RefreshAllCode(IProgress<GenerationProgressDto> progress) : Task                                         [CHANGED: + progress]
  exceptions unchanged: DomainRuleException, EditLockedException

GenerationProgressDto                                                                                     [NEW]
  BuildUnitName   : string
  BuildUnitNumber : int
  BuildUnitTotal  : int
  Stage           : GenerationStage
  MemberName      : string?   (null on a stage start)
  MemberNumber    : int       (0 on a stage start)
  MemberTotal     : int       (0 for LoadingProject, FindingInheritance)
```

`progress.Report` is called on the background thread the run reads on, in order. The caller's
`IProgress` decides which thread it ends up on.

CodePort (the port adapters implement):

```
ICodeAdapter.Read(string projectFilePath, IProgress<CodeReadProgress> progress) : Task<CodeReadResult>  [CHANGED: + progress]

CodeReadProgress(GenerationStage Stage, string? MemberName, int MemberNumber, int MemberTotal)        [NEW]
```
