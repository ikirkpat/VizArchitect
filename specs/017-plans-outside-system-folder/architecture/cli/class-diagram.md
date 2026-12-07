# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  direction LR

  class CommandTree { adds PlanCommands  [CHANGED] }
  class PlanCommands { BuildList; BuildShow; BuildStart; BuildEdit; BuildRemove; BuildCopy; BuildRevert  [NEW] }
  class SystemCommands { BuildEdit: system details only; system revert removed  [CHANGED] }
  class PlanOptions { Title; Description; Links; NewId; Path; Read → PlanEdit  [CHANGED: unprefixed] }
  class PlanEdit { Start(…, filePath); Edit(PlanRef); [CHANGED; delete moves to PlanCommands] }
  class PlanArgument { Text; IsFile; FullPath(workingFolder); Id  [NEW] }
  class PlanChoice { From(option, isNoPlan, env) → PlanArgument  [CHANGED] }
  class CommandCall { SystemFilePath; Plan: PlanArgument  [CHANGED from PlanId string] }
  class SystemFolderRunner {
    SystemFilePathOf(call, plan): --system, else plan file's pointer, else working folder  [CHANGED]
    OpenPlanIn(openSystem, PlanArgument): OpenPlanFile or OpenPlan(PlanRef)  [NEW]
    PlanRefOf(openSystem, PlanArgument)  [NEW]
  }
  class OutputMapper { SystemShowOf: no plans/plan/changes [CHANGED]; PlanListOf; PlanShowOf; CopiedPlanOf; RemovedPlanOf [NEW] }
  class PlanListOutput { Id; Title; File; Recent  [NEW, was PlanSummaryOutput] }
  class PlanShowOutput { details; File; Recent; Changes  [NEW] }
  class CopiedPlanOutput { Id; Title; File; SystemFile  [NEW] }
  class ISystemSessions { <<interface>> PlanFileOf; CopyPlan; Open }
  class IOpenSystem { <<interface>> }

  CommandTree ..> PlanCommands
  CommandTree ..> SystemCommands
  PlanCommands ..> SystemFolderRunner
  PlanCommands ..> PlanOptions
  PlanCommands ..> PlanEdit
  PlanCommands ..> OutputMapper
  PlanCommands ..> ISystemSessions
  PlanChoice ..> PlanArgument
  CommandCall --> PlanArgument
  SystemFolderRunner ..> ISystemSessions
  SystemFolderRunner ..> IOpenSystem
  PlanEdit ..> IOpenSystem
  OutputMapper ..> PlanListOutput
  OutputMapper ..> PlanShowOutput
  OutputMapper ..> CopiedPlanOutput
```

- `PlanCommands` follows `SystemCommands`'s shape: constructor `(CliOptions, SystemFolderRunner,
  ISystemSessions)`, `Build()` adds one `CliCommand` per verb. `list`, `show`, `edit`, `remove`
  and `revert` come from `CommandNames`; `start` and `copy` are private consts.
- The group's first argument goes into the `CommandCall` as its `Plan`, replacing `--plan`. One
  runner path opens the plan for every command. Passing `--plan` as well is reported by
  `CliOptions.MisuseOf` as `usage`.
- `plan start` uses `runner.Change` with no plan open first, as `--start-plan` did. `plan copy`
  uses `runner.Run` with a path, or `runner.Read` to find an ID's file. Neither takes the lock.
  `plan revert` calls the revert that `system revert` called.
- `OptionNames` gains `Title`, `NewId`, `Path` and `Overwrite`; the `Plan*` option names go.
  `CliText` and `ResultFields` gain the new command, option and result texts, so `describe` lists
  them.
