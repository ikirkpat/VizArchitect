# Class diagram: VizArchitect.Core (with CodePort and CodePort.Net)

```mermaid
classDiagram
  direction LR

  class OpenSystemPorts {
    <<record CHANGED>>
    +PlanningHelp PlanningHelpFinder? NEW
  }
  class OpenSystem {
    <<CHANGED>>
    +PlannedView PlannedSystem?
    -builds PlannedView with SignatureRule.For(PlanningHelp)
  }
  class OverlayMerge {
    <<CHANGED>>
    +Build(actual, plan, signature = NamesOnly) PlannedSystem
  }
  class PlannedSystem {
    <<CHANGED>>
    +Shown SoftwareSystem
    +StatusOf(place) PlanStatusSet
    +ChangedPlaces
    -WholeStatusOf(place): own entry, source chain, target / used member chain CHANGED
    -FindStatusOf(place): + Modified when marked CHANGED
    -FindPlacesHoldingChanges(): + followers' parents CHANGED
  }
  class ChangeFollowers {
    <<NEW>>
    +IsMarked(place) bool
    +HoldingPlaces() places
    -signatureChanged: members
    -markedLinks, callers, steps
    -removedLinks, removedSteps
  }
  class SignatureRule {
    <<NEW>>
    +For(help?) SignatureRule
    +NamesOnly SignatureRule
    +IsSignatureChange(member, entry, shown) bool
  }
  class PlanningHelpFinder {
    +HelpFor(adapterId) CodePlanningInfo
  }
  class PlanFields {
    +Id, Name, KindLabel, DetailPrefix
  }
  class PlanEntry {
    +Item
    +Change Added|Removed|Changed
    +Fields
  }
  class PlanChangeTree {
    +Build(planned, actual) unchanged: lists causes only
  }
  class PlanItemRef {
    +ParentOf(system)
    +ForEnd(end)
    +ForFlowStep(...)
  }
  class SoftwareSystem {
    +AllLinks()
    +IsRemoved(place)
    +FlowOf(owner, member)
  }
  class Integration {
    +Source LinkEnd
    +Target LinkEnd
  }
  class FlowStep {
    +Uses LinkEnd?
    +Branches
  }
  class CodeDetailField {
    <<CodePort record CHANGED>>
    +Name
    +Label
    +IsList
    +IsSignature NEW
  }
  class ICodePlanningHelp {
    <<CodePort interface>>
    +Help CodePlanningInfo
  }
  class CSharpPlanningHelp {
    <<CodePort.Net CHANGED>>
    parameters, returnType: IsSignature
  }
  class ServiceCollectionExtensions {
    <<ApiAdapters CHANGED>>
    -PortsFrom(): + PlanningHelpFinder
  }

  ServiceCollectionExtensions --> OpenSystemPorts
  OpenSystemPorts --> PlanningHelpFinder
  OpenSystem --> OpenSystemPorts
  OpenSystem --> OverlayMerge
  OverlayMerge --> PlannedSystem
  OverlayMerge --> SignatureRule
  PlannedSystem --> ChangeFollowers : lazy
  PlannedSystem --> PlanEntry
  PlannedSystem --> SoftwareSystem : shown
  ChangeFollowers --> SignatureRule
  ChangeFollowers --> SoftwareSystem
  ChangeFollowers --> Integration
  ChangeFollowers --> FlowStep
  ChangeFollowers --> PlanItemRef
  SignatureRule --> PlanFields
  SignatureRule --> PlanningHelpFinder
  PlanningHelpFinder --> ICodePlanningHelp
  ICodePlanningHelp <|.. CSharpPlanningHelp
  ICodePlanningHelp --> CodeDetailField
  PlanChangeTree --> PlannedSystem
```

Domain concepts: Plan Change = `PlanEntry`; Integration (a connection) = `Integration`; Member and
its signature = the member's code node with `SignatureRule`; Caller = a marked link's `Source`;
Member Use = `FlowStep.Uses`; Method Flow = a member's steps (`SoftwareSystem.FlowOf`); removed
items and the items holding them (component, build unit, external system, package, package group,
namespace, folder, file, type, member) = `PlanItemRef.ParentOf` chains over the shown
`SoftwareSystem`; Actual State = `OverlayMerge.Build`'s `actual`.
