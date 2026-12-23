# Command-line app: class diagram

```mermaid
classDiagram
  direction LR
  class CommandTree {
    <<CHANGED>>
    region group NEW
  }
  class RegionCommands {
    <<NEW>>
    list, show, add, edit
    remove, revert
    place, take-out, arrange
    share-equally
  }
  class LinkCommands {
    <<CHANGED>>
    region ends, through ScopeText
  }
  class MapCommands {
    <<CHANGED>>
    ShowsRegions; world and region scopes
  }
  class MoveReports {
    <<NEW>>
    DroppedBy(check)
  }
  class CodeCommands {
    <<CHANGED>>
    move reports dropped placements
  }
  class BuildUnitCommands {
    <<CHANGED>>
    move reports dropped placements
  }
  class PackageGroupCommands {
    <<CHANGED>>
    join reports dropped placements
  }
  class ScopeText {
    <<CHANGED>>
    world, region
    region plan item NEW
    node-in-region NEW
  }
  class FindCommand {
    <<CHANGED>>
    ShowsRegions
  }
  class SystemCommands {
    <<CHANGED>>
    region items in the changes tree
  }
  class CommentCommands {
    <<CHANGED>>
    region targets, through ScopeText
  }
  class SystemFolderRunner {
    Read()
    Change()
  }
  class OutputMapper {
    <<CHANGED>>
    RegionOf NEW
  }
  class RegionOutput {
    <<NEW>>
  }
  class BoxOutput {
    <<CHANGED>>
    region look NEW
  }
  class IOpenSystem {
    <<interface>>
  }
  CommandTree --> RegionCommands
  CommandTree --> LinkCommands
  CommandTree --> MapCommands
  RegionCommands --> SystemFolderRunner
  RegionCommands ..> ScopeText
  RegionCommands ..> OutputMapper
  RegionCommands ..> MoveReports
  CodeCommands ..> MoveReports
  BuildUnitCommands ..> MoveReports
  PackageGroupCommands ..> MoveReports
  LinkCommands ..> ScopeText
  MapCommands ..> ScopeText
  CommentCommands ..> ScopeText
  SystemCommands ..> ScopeText
  FindCommand ..> OutputMapper
  OutputMapper ..> RegionOutput
  OutputMapper ..> BoxOutput
  SystemFolderRunner ..> IOpenSystem
```

`MoveReports` asks Core's check read inside the change, just before the write, and keeps the answer for
the printed result. Core's rules decide; the app only reports.
