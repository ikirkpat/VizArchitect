# CLI: class diagram

```mermaid
classDiagram
  direction LR
  class CommandTree {
    <<CHANGED>>
    registers PackageGroupCommands
  }
  class PackageGroupCommands {
    <<NEW>>
    Build()
    BuildList()
    BuildShow()
    BuildAdd()
    BuildEdit()
    BuildRemove()
    BuildRevert()
    BuildJoin()
    BuildLeave()
  }
  class CommandNames {
    <<CHANGED>>
    Join NEW
    Leave NEW
  }
  class RevertVerb
  class SystemFolderRunner {
    Read(call, read)
    Change(call, change, answer)
  }
  class OutputMapper {
    <<CHANGED>>
    PackageGroupOf(dto) NEW
    PackageOf: + group CHANGED
  }
  class PackageGroupOutput {
    <<NEW>>
    Id
    Name
    Description
    Packages
    PlanStatus
    PlanProblem
  }
  class SinglePackageGroupOutput {
    <<NEW>>
    PackageGroup
  }
  class PackageGroupListOutput {
    <<NEW>>
    PackageGroups
  }
  class PackageOutput {
    <<CHANGED>>
    Group NEW
  }
  class ScopeText {
    <<CHANGED>>
    Format(PlanItemRef): package-group:, package-in-group: NEW
  }
  class CliText {
    <<CHANGED>>
    PackageGroupsGroup and verb texts NEW
  }
  class IOpenSystem {
    <<interface>>
    AddPackageGroup()
    EditPackageGroup()
    RemovePackageGroup()
    MovePackagesToGroup()
    RevertPlanItem()
    Current
  }
  CommandTree ..> PackageGroupCommands
  PackageGroupCommands ..> CommandNames
  PackageGroupCommands ..> RevertVerb
  PackageGroupCommands ..> SystemFolderRunner
  PackageGroupCommands ..> OutputMapper
  PackageGroupCommands ..> CliText
  SystemFolderRunner ..> IOpenSystem
  OutputMapper ..> PackageGroupOutput
  SinglePackageGroupOutput o-- PackageGroupOutput
  PackageGroupListOutput o-- PackageGroupOutput
  OutputMapper ..> ScopeText
```
