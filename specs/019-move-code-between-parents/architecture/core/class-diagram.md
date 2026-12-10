# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  direction LR

  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +MoveCodeNode(node, toParent: CodeBoxRef, removesUnusedLinks) [CHANGED]
      +CodeMoveCheckFor(node, toParent) CodeMoveCheckDto [NEW: any thread]
      +CodeMoveTargetsFor(node) CodeMoveTargetsDto [NEW: any thread, D3]
    }
    class CodeMoveTargetsDto {
      <<record>> [NEW, D3]
      RefusedReasons IReadOnlyDictionary~CodeBoxRef, string?~
    }
    class CodeMoveCheckDto {
      <<record>> [NEW]
      RefusedReason string?
      FromOwnerName string
      LinksAdded IReadOnlyList~CodeMoveLinkDto~
      LinksLeftUnused IReadOnlyList~CodeMoveLinkDto~
    }
    class CodeMoveLinkDto {
      <<record>> [NEW]
      Link IntegrationDto
      SourceName string
      TargetName string
    }
  }

  namespace ApiAdapters {
    class OpenSystemApi {
      +MoveCodeNode() [CHANGED: move edit + tagged link edits in one SetPlanEntryChange]
      +MoveCodeNode() [D4: reuses lastMove when it's for this move and the current snapshot]
      +CodeMoveCheckFor() [NEW: moves on a copy of the snapshot's Shown, keeps lastMove]
      +CodeMoveTargetsFor() [NEW: snapshot's Shown.PlannedCodeMoveTargetsFor]
      -lastMove MovePreparation? [NEW, volatile, D4]
      -PrepareMove(read, node, toParent) MovePreparation [NEW: CodeMoveVerdictFor on read.Shown]
      -MoveEditsFor(preparation, removesUnusedLinks) [NEW]
    }
    class MovePreparation {
      <<record>> [NEW, D4]
      Node, ToParent
      Snapshot ReadSnapshot
      Verdict CodeMoveVerdict
    }
    class ReadSnapshot {
      Shown SoftwareSystem
      taken on each Changed
    }
    class PlanMapper {
      moved-from text names the old owner [CHANGED]
      PlanChangeDto.Follows from a tagged link entry [CHANGED]
    }
  }

  namespace Planning {
    class PlanFields {
      OwnerComponentId, OwnerBuildUnitId, OwnerPackage [NEW]
      FollowsKind, FollowsComponentId, FollowsBuildUnitId, FollowsPackage, FollowsKey [NEW]
    }
    class CodeNodeEntry {
      Edit() [CHANGED: owner fields → cross-owner move, returns new place]
      MovedAlong(shown, place, newPlace) [NEW: subtree places]
    }
    class FlowStepEntry {
      uses → ShownPlaces [CHANGED]
    }
    class PlanEntry {
      ApplyTo() [CHANGED: records MovedAlong in ShownPlaces]
    }
    class ShownPlaces {
      Moved(actual, shown)
    }
    class PlanEditor {
      +Fold() [CHANGED: dropping a move drops its tagged links]
      +FollowMoveLinks(entries, moved, added, removed) [NEW]
      +TaggedWith(entry, item) bool [NEW]
    }
    class PlannedSystem {
      StatusOf() [CHANGED: owner fields → Moved; followed link → Moved; old owner Modified]
    }
    class PlanChangeTree {
      Build() [CHANGED: followed links under their new source]
    }
  }

  namespace Editing {
    class RevertPlanItemChange {
      ApplyTo() [CHANGED: drops link entries tagged with the item or inside it]
    }
    class SetPlanEntryChange {
      edits: move + link edits
    }
  }

  namespace Systems {
    class SoftwareSystem {
      +MovePlannedCodeNode(owner, key, toOwner, toParent) [CHANGED: any owner; asks CodeMoveVerdictFor first, D5]
      +CodeMoveVerdictFor(owner, key, toOwner, toParent, deps, moved) CodeMoveVerdict [NEW, D5: the one rule]
      +CodeMoveRefusalOf(owner, key, toOwner, toParent) string? [NEW: kind, inside itself, same name/key]
      +PlannedCodeMoveTargetsFor(owner, key) CodeMoveTargets [NEW, D3]
      +AddPlannedCodeLink(link) [CHANGED: package sources]
      +AllLinks() [CHANGED: + package links]
      -RePointCodeEnds() [CHANGED: packages too]
      -RePointMemberUses(newEndOf) [NEW]
      -Reaches() [CHANGED: LinkPaths.Find, D5]
      +BuildUnitLoopReasonFormat [NEW]
    }
    class BuildUnitDependencies {
      <<value>> [NEW, D5]
      +Of(system)$ counts per pair of build units
      +WithMove(moved, fromOwner, toOwner) BuildUnitDependencies
      +Loop() IReadOnlyList~BuildUnit~?
      +LinksNeeded() IReadOnlyList~Integration~
      +LinksUnused(owners) IReadOnlyList~Integration~
    }
    class CodeMoveLinks {
      <<record>> [NEW, D5]
      +Of(system, owner, key)$ code links into or out of the subtree
    }
    class CodeMoveVerdict {
      <<record>> [NEW, D5]
      RefusedReason string?
      LinksAdded, LinksUnused IReadOnlyList~Integration~
    }
    class LinkPaths {
      <<static>> [NEW, D5]
      +Find(from, to, next) path?
    }
    class CodeMoveTargets {
      <<record>> [NEW, D3]
      RefusedReasons by target
    }
    class ExternalPackage {
      Links IReadOnlyList~Integration~ [NEW, D2]
      WithCode(nodes, links) [NEW]
    }
    class BuildUnitCode {
      Nodes, Links
    }
    class CodeNode {
      Key, Kind, NamespaceParent, FolderParent, Flow
    }
    class BuildUnit
    class Component
    class Integration {
      Source LinkEnd, Target LinkEnd, PatternId
    }
    class MethodFlow
    class FlowStep {
      Uses LinkEnd? [re-pointed on a move]
    }
    class IntegrationCatalog {
      package reference, calls, inherits, implements
    }
  }

  namespace Flows {
    class MethodFlowBuilder {
      Build() [CHANGED: a member carrying its own flow shows it, even in a build unit not read since flows]
    }
  }

  namespace EditingLock {
    class OpenSystem {
      Apply(change) takes the EditLock
    }
  }

  IOpenSystem <|.. OpenSystemApi
  IOpenSystem --> CodeMoveCheckDto
  CodeMoveCheckDto --> CodeMoveLinkDto
  IOpenSystem --> CodeMoveTargetsDto
  OpenSystemApi --> MovePreparation
  OpenSystemApi --> ReadSnapshot
  MovePreparation --> ReadSnapshot
  ReadSnapshot --> SoftwareSystem
  SoftwareSystem --> CodeMoveTargets
  SoftwareSystem --> CodeMoveVerdict
  SoftwareSystem --> CodeMoveLinks
  SoftwareSystem --> LinkPaths
  BuildUnitDependencies --> LinkPaths
  MovePreparation --> CodeMoveVerdict
  OpenSystemApi --> SetPlanEntryChange
  OpenSystemApi --> PlanMapper
  SetPlanEntryChange --> PlanEditor
  RevertPlanItemChange --> PlanEditor
  PlanEditor --> PlannedSystem
  PlanEntry <|-- CodeNodeEntry
  PlanEntry <|-- FlowStepEntry
  PlanEntry --> ShownPlaces
  CodeNodeEntry --> SoftwareSystem
  CodeNodeEntry --> PlanFields
  PlanEditor --> PlanFields
  SoftwareSystem --> BuildUnitDependencies
  SoftwareSystem --> ExternalPackage
  SoftwareSystem --> BuildUnitCode
  PlannedSystem --> ShownPlaces
  PlanChangeTree --> PlannedSystem
  Component --> BuildUnit
  BuildUnit --> BuildUnitCode
  BuildUnitCode --> CodeNode
  BuildUnitCode --> Integration
  ExternalPackage --> CodeNode
  ExternalPackage --> Integration
  CodeNode --> MethodFlow
  MethodFlowBuilder --> CodeNode
  MethodFlow --> FlowStep
  Integration --> IntegrationCatalog
  BuildUnitDependencies --> Integration
  OpenSystem --> SetPlanEntryChange
  OpenSystem --> RevertPlanItemChange
```

**Notes**

- Domain concepts: Namespace, Code Folder, Code File, Type and Member are `CodeNode`s by `Kind`;
  Plan Change is a `PlanEntry`; Integration and Integration Pattern are `Integration` and the
  catalog; Method Flow and Member Use are `MethodFlow` and a `FlowStep` with `Uses`; Actual State is
  the `SoftwareSystem` before the merge; the Edit Lock is taken by `OpenSystem.Apply`.

- `BuildUnitDependencies` lives in `Systems/` beside `SoftwareSystem`'s link rules. A build unit
  depends on another through a saved "package reference" link between them, or a code link whose
  source is in one and target in the other. Packages and components don't count (request OQ4).
- **One rule for every caller (D5).** `CodeMoveVerdictFor` is the only place a move is judged:
  `CodeMoveRefusalOf` (kind, inside itself, same name or key), then the build-unit graph after the
  move (`dependencies.WithMove(movedLinks, owner, toOwner)`): `Loop()` refuses with
  `BuildUnitLoopReasonFormat` naming the loop ("This would make a loop: Web → Domain → Web."), and
  `LinksNeeded()` / `LinksUnused()` give the links. A move inside one owner skips the graph.
  `MovePlannedCodeNode` asks it before moving and throws on a reason; since it runs inside the
  merge, a saved move that now makes a loop is flagged. `PlannedCodeMoveTargetsFor` and
  `OpenSystemApi.PrepareMove` ask the same function, so the checks can't disagree with the move.
- `BuildUnitDependencies` counts links per pair of build units (not just "depends or not"), so
  `WithMove` removes only the dependencies the moved links made. `CodeMoveLinks` finds the moved
  subtree's links once per item. Neither copies the system.
- `LinkPaths.Find` is the one breadth-first path finder: the saved-link loop check (`Reaches`) uses
  it, and so does `BuildUnitDependencies.Loop()`, which needs the path to name the loop.
- `CodeKey`s don't change on a move; only the owner does. A same-kind same-name item at the new
  place, or a node with the same key in the new owner, is refused.
- **Checks off the UI thread (D3).** `CodeMoveTargetsFor` and `CodeMoveCheckFor` read the
  `ReadSnapshot` taken on the last `Changed`, like `LinkTargetsFor`, so they're safe from any
  thread. `CodeMoveTargetsFor` calls `PlannedCodeMoveTargetsFor` on the snapshot's shown system
  (like `PlannedCodeLinkTargetsFor`): it builds the dependency graph and the moved links once, then
  asks `CodeMoveVerdictFor` per target. `CodeMoveCheckFor` asks `CodeMoveVerdictFor` for one
  target on the snapshot's shown system. No system copies (D5).
- **The write reuses the check (D4).** `CodeMoveCheckFor` keeps its answer as `lastMove` (a
  `MovePreparation`, written with a volatile write since it's set off the owner thread).
  `MoveCodeNode`, on the owner thread, uses it when its node and target match and its snapshot is
  the current one (reference equality); otherwise it calls `PrepareMove` on the current snapshot
  itself. Either way it applies one `SetPlanEntryChange` through `OpenSystem.Apply`, which still
  merges before and after and refuses a new flag, so it stays the final word.
- **A moved member's flow still shows (request 4.4).** `MethodFlowBuilder.Build` refuses a member
  whose build unit was last read before flows were (`NotRefreshedReason`). A member moved into a
  build unit the plan adds, or one never generated, would hit that, though it carries its flow on its
  node. So the check only applies when the member has no flow of its own: a node with a `Flow` is
  built from it. Nothing else about the flow read changes.
- **Comments need no change.** A comment is found under the name it was saved with, and one the
  plan moved isn't found (`docs/domain/planning/feedback/comment.md`). So after a move to another
  owner, a thread on the item, on something inside it, or on a link that followed it is out of
  date, as for a move inside one owner today. `ThreadResolver` is untouched.
- **Performance.** A build unit can hold about 100,000 code links. `BuildUnitDependencies.Of` and
  `CodeMoveLinks.Of` each walk every code link once per cross-owner move entry in a merge, so they
  must stay one pass with dictionary lookups, never a list search per link. Two new performance tests
  guard it (see `doc-changes.md`).
- The app's test fake (`FakeOpenSystem`) gets `CodeMoveCheckFor` (scripted with `ScriptMoveCheck`) and `CodeMoveTargetsFor` (scripted with
  `ScriptMoveTargets`)
  and records `MoveCodeNode` with its new arguments in `PlanWrites`.
