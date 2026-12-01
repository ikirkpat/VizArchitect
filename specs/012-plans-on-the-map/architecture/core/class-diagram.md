# Core class diagram

Covers `VizArchitect.Core`, `VizArchitect.Core.Api`, `VizArchitect.Domain.Common` and
`VizArchitect.CodePort` (with the C# adapter's new class). Ports are shown, not their JSON
implementations.

```mermaid
classDiagram
  direction LR

  namespace DomainCommon {
    class PlanStatus {
      <<enum NEW>>
      New
      Removed
      Modified
      Renamed
      Moved
      Unchanged
    }
  }

  namespace CodePort {
    class ICodePlanningHelp {
      <<interface NEW>>
      AdapterId
      Help CodePlanningInfo
      KeyFor(parent, kind, name, details) CodeKey
    }
    class CodePlanningInfo {
      <<NEW>>
      Kinds CodeKindHelp[]
    }
    class CodeKindHelp {
      <<NEW>>
      Kind CodeNodeKind
      Labels string[]
      Details CodeDetailField[]
    }
    class CodeDetailField {
      <<NEW>>
      Name
      Label
      IsList
    }
  }

  namespace Systems {
    class SoftwareSystem {
      <<CHANGED>>
      Plans
      AddPlan() EditPlan() RemovePlan()
      SetPlanEntry() RemovePlanEntries()
      Copy()
      MarkRemoved() MoveBuildUnit()
      AddPlannedCodeNode() EditPlannedCodeNode()
      MovePlannedCodeNode() RemovePlannedCodeNode()
      AddPlannedPackage() EditPlannedPackage() RemovePlannedPackage()
      AddPlannedCodeLink() RemovePlannedCodeLink()
    }
    class CodeNode {
      <<CHANGED>>
      Description
      Details
    }
    class Component
    class BuildUnit
    class ExternalSystem
    class ExternalPackage
    class Integration
  }

  namespace Planning {
    class Plan {
      <<NEW>>
      Id
      Title
      Description
      Links
      CreatedAt
      UpdatedAt
      Entries PlanEntry[]
    }
    class PlanItemRef {
      <<NEW record>>
      Kind
      ComponentId
      Id
      CodeOwner
      CodeKey
      Link
      ParentOf() IsInside(other)
    }
    class PlanEntry {
      <<NEW abstract record>>
      Item PlanItemRef
      Change Added|Removed|Changed
      Rank
      ApplyTo(shown)
      StatusesAgainst(actual)
    }
    class ComponentEntry
    class BuildUnitEntry
    class ExternalSystemEntry
    class SystemDetailsEntry
    class ExternalPackageEntry
    class CodeNodeEntry
    class LinkEntry
    class PlanEditor {
      <<NEW>>
      Fold(plan, shown, edit) Plan
    }
    class OverlayMerge {
      <<NEW>>
      AlreadyInCodeReason
      Build(actual, plan) PlannedSystem
    }
    class PlannedSystem {
      <<NEW>>
      Shown SoftwareSystem
      StatusOf(item) PlanStatusSet
      Flags PlanFlag[]
      ChangeTree() PlanChangeNode[]
      ItemsInside(item)
    }
    class PlanStatusSet {
      <<NEW>>
      Statuses
      Problem
      Combine(others)
    }
    class PlanFlag {
      <<NEW>>
      Entry
      Reason
    }
    class PlanChangeNode {
      <<NEW>>
      Item
      Name
      KindLabel
      Statuses
      What
      Problem
      Children
    }
    class PlanningHelpFinder {
      <<NEW>>
      HelpFor(buildUnit or package)
      KeyFor(owner, parent, kind, name)
    }
  }

  namespace Editing {
    class OpenSystem {
      <<CHANGED>>
      OpenPlanId
      PlannedView PlannedSystem
      OpenPlan(id)
      ClosePlan()
      DiscardUnsavedChanges()
      Apply(change)
    }
    class ISystemChange {
      <<interface>>
      ApplyTo(system)
      FilesToWrite
      FilesToDelete
    }
    class StartPlanChange {
      <<NEW>>
    }
    class EditPlanChange {
      <<NEW>>
    }
    class DeletePlanChange {
      <<NEW>>
    }
    class SetPlanEntryChange {
      <<NEW>>
    }
    class RevertPlanItemChange {
      <<NEW>>
    }
  }

  namespace CodeMaps {
    class CodeMapBuilder {
      <<CHANGED>>
      Build(scope, shown, statuses)
    }
  }

  namespace Finding {
    class ItemFinder {
      <<CHANGED>>
      Find(shown, statuses, ...)
    }
  }

  namespace Storage {
    class ISystemFolderStore {
      <<interface CHANGED>>
      Load() reads plans/
      Save() writes ItemRef.ForPlan
    }
    class PlanFileDocument {
      <<NEW>>
    }
    class PlanEntryFileDocument {
      <<NEW>>
    }
  }

  namespace ApiAdapters {
    class OpenSystemApi {
      <<CHANGED>>
      ApplyEdit(edit)
      Plans
      PlanChanges
      PlanningHelpFor()
    }
    class SystemMapper {
      <<CHANGED>>
    }
    class CodeMapMapper {
      <<CHANGED>>
    }
    class PlanMapper {
      <<NEW>>
    }
  }

  namespace CoreApi {
    class IOpenSystem {
      <<interface CHANGED>>
    }
    class PlanStatusDto {
      <<NEW>>
    }
    class PlanDto {
      <<NEW>>
    }
    class PlanChangeDto {
      <<NEW>>
    }
    class PlanItemRefDto["PlanItemRef (Api)"] {
      <<NEW>>
    }
    class PlanningHelpDto {
      <<NEW>>
    }
  }

  SoftwareSystem "1" o-- "*" Plan
  SoftwareSystem "1" o-- "*" Component
  Component "1" o-- "*" BuildUnit
  BuildUnit "1" o-- "*" CodeNode
  SoftwareSystem "1" o-- "*" ExternalSystem
  SoftwareSystem "1" o-- "*" ExternalPackage
  SoftwareSystem "1" o-- "*" Integration
  ComponentEntry ..> Component : plans a change to
  BuildUnitEntry ..> BuildUnit : plans a change to
  ExternalSystemEntry ..> ExternalSystem : plans a change to
  ExternalPackageEntry ..> ExternalPackage : plans a change to
  CodeNodeEntry ..> CodeNode : plans a change to
  LinkEntry ..> Integration : plans a change to
  OpenSystem ..> EditLock : takes before every plan change
  class EditLock
  Plan "1" o-- "*" PlanEntry
  PlanEntry --> PlanItemRef
  PlanEntry <|-- ComponentEntry
  PlanEntry <|-- BuildUnitEntry
  PlanEntry <|-- ExternalSystemEntry
  PlanEntry <|-- SystemDetailsEntry
  PlanEntry <|-- ExternalPackageEntry
  PlanEntry <|-- CodeNodeEntry
  PlanEntry <|-- LinkEntry
  OverlayMerge ..> SoftwareSystem : copies, applies entries
  OverlayMerge --> PlannedSystem
  PlannedSystem --> PlanStatusSet
  PlannedSystem --> PlanFlag
  PlannedSystem --> PlanChangeNode
  PlanStatusSet --> PlanStatus
  PlanEditor ..> PlannedSystem
  PlanEditor ..> PlanEntry
  PlanningHelpFinder ..> ICodePlanningHelp
  ICodePlanningHelp --> CodePlanningInfo
  CodePlanningInfo o-- CodeKindHelp
  CodeKindHelp o-- CodeDetailField
  ISystemChange <|.. StartPlanChange
  ISystemChange <|.. EditPlanChange
  ISystemChange <|.. DeletePlanChange
  ISystemChange <|.. SetPlanEntryChange
  ISystemChange <|.. RevertPlanItemChange
  SetPlanEntryChange ..> PlanEditor
  SetPlanEntryChange ..> OverlayMerge : refuses a flagged result
  OpenSystem --> ISystemChange
  OpenSystem ..> OverlayMerge : rebuilds PlannedView on Changed
  OpenSystemApi --> OpenSystem
  OpenSystemApi ..> CodeMapBuilder
  OpenSystemApi ..> ItemFinder
  OpenSystemApi ..> PlanningHelpFinder
  OpenSystemApi ..> PlanMapper
  IOpenSystem <|.. OpenSystemApi
  IOpenSystem ..> PlanStatusDto
  IOpenSystem ..> PlanDto
  IOpenSystem ..> PlanChangeDto
  IOpenSystem ..> PlanningHelpDto
  CodeMapBuilder ..> PlanStatusSet
  ISystemFolderStore ..> PlanFileDocument
  PlanFileDocument o-- PlanEntryFileDocument
```

**Notes**

- `PlanItemRef` names an item the way the actual state names it (or its new place, for an added
  item). Every entry for an item updates that one entry: an edit after an add stays `Added` with the
  new fields; a remove after an add drops the entry; an edit or remove of an existing item becomes
  `Changed` or `Removed`. `PlanEditor` does this folding.
- `Rank` orders the merge: removals, then changes (renames and moves before other edits), then
  additions, each by depth (system, component, build unit, package, namespace or folder, file, type,
  member, link).
- The `Planned…` methods on `SoftwareSystem` are only ever called on a plan's shown copy. In the
  actual state, generated contents still come only from `GenerateCodeChange`. They follow the same
  rules as generated code: the parent exists, the key is unique in its owner, the kind fits the
  parent, and code links pair allowed points.
- `MarkRemoved` keeps a removed item in the shown system with its removal noted, so it's still
  drawn. Its ID and name stay taken, so a plan can't add another item under a removed item's ID or
  name.
- `SoftwareSystem.Restore` gains `plans`, and each plan's entries are checked against the domain
  rules when loading. An entry that no longer applies isn't a load error: it's a flag.
