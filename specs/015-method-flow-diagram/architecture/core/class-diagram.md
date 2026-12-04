# Class diagram: VizArchitect.Core, Core.Api and Domain.Common

```mermaid
classDiagram
  direction TB
  namespace DomainCommon {
    class FlowNodeKind { MemberUse Decision Loop TryBlock Exit InnerFunction Method ArrowBack NEW }
    class ItemKind { +FlowStep CHANGED }
  }
  namespace CoreApi {
    class IOpenSystem {
      +MethodFlowFor(request) NEW
      +AddFlowStep(draft) NEW
      +EditFlowStep(step, draft) NEW
      +MoveFlowStep(step, place) NEW
      +RemoveFlowStep(step) NEW
      +RevertPlanItem(item)
      +Find(request)
      +CodeMapFor(request)
    }
    class MethodFlowRequest { +Member +Collapsed +Opened NEW +OpensUsedMembers NEW +ShowsPlatformLibraries CHANGED }
    class MethodFlowDto { +Root +ClassBoxes +Crumbs NEW }
    class FlowNodeDto { +Path +CopyKey +Kind +Name +Text +Box +ClassBoxId +Branches +LoopsBackTo +IsCollapsed +Spot +PlanStatus +Step NEW }
    class FlowClassBoxDto { +Id +Label +Type +CopyKey +PlanStatus NEW }
    class CodeBoxDto { +HasFlow CHANGED }
    class PlanItemRef { +ForFlowStep(member, key) CHANGED }
  }
  namespace Systems {
    class SoftwareSystem {
      +AddPlannedFlowStep() NEW
      +EditPlannedFlowStep() NEW
      +MovePlannedFlowStep() NEW
      +RemovePlannedFlowStep() NEW
      +FlowOf(owner, member) NEW
    }
    class CodeNode { +Flow MethodFlow? CHANGED }
    class BuildUnitCode { +HasFlows CHANGED }
    class MethodFlow { +Steps NEW }
    class FlowStep { +Key +Kind +Uses CodeRef? +Text +Name +Line +Branches NEW }
    class FlowBranch { +Label +Steps NEW }
    class Integration
  }
  namespace Flows {
    class MethodFlowBuilder { +Build(snapshot, request) NEW -IsOwnFlowOpen(path, isUsedMember) NEW }
    class MethodFlowQuery { +Collapsed +Opened NEW +OpensUsedMembers NEW CHANGED }
    class ImplementationFinder { +Of(member) NEW }
    class ClassBoxRuns { +Group(siblings, rootType) NEW }
    class FlowUses { +Count(flow, member) NEW }
    class FlowPlace { +Parent +Branch +After NEW }
  }
  namespace Planning {
    class Plan
    class PlanEditor { +Fold() CHANGED }
    class FlowStepEntry { +Kind +Uses +Text +Parent +Branch +After NEW }
    class LinkEntry
    class OverlayMerge { +Build() CHANGED }
    class PlanChangeTree { CHANGED }
  }
  namespace Storage {
    class CodeNodeFileDocument { +Flow CHANGED }
    class FlowFileDocument NEW
    class FlowStepFileDocument NEW
    class BuildUnitCodeFileDocument { +HasFlows CHANGED }
  }
  namespace ApiAdapters {
    class OpenSystemApi { CHANGED }
    class ReadSnapshot
    class FlowMapper NEW
  }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> ReadSnapshot
  OpenSystemApi --> MethodFlowBuilder
  OpenSystemApi --> FlowMapper
  MethodFlowBuilder --> MethodFlowQuery
  MethodFlowBuilder --> ImplementationFinder
  MethodFlowBuilder --> ClassBoxRuns
  MethodFlowBuilder --> MethodFlow
  FlowMapper --> MethodFlowDto
  MethodFlowDto --> FlowNodeDto
  MethodFlowDto --> FlowClassBoxDto
  SoftwareSystem --> BuildUnitCode
  BuildUnitCode --> CodeNode
  CodeNode --> MethodFlow
  MethodFlow --> FlowStep
  FlowStep --> FlowBranch
  FlowBranch --> FlowStep
  SoftwareSystem --> Integration
  Plan --> FlowStepEntry
  Plan --> LinkEntry
  PlanEditor --> FlowStepEntry
  PlanEditor --> LinkEntry
  PlanEditor --> FlowUses
  OverlayMerge --> FlowStepEntry
  OverlayMerge --> SoftwareSystem
  CodeNodeFileDocument --> FlowFileDocument
  FlowFileDocument --> FlowStepFileDocument
```

- **Domain concepts:** Method Flow (`MethodFlow`), Member Use / Decision / Loop / Try Block /
  Exit / Inner Function (`FlowStep` by `FlowNodeKind`), Member (`CodeNode`), Type and External
  Package (as `Uses` targets and class boxes), Build Unit (`BuildUnitCode.HasFlows`), Plan Change
  (`FlowStepEntry`, `LinkEntry`), Integration (the "calls" links D4 adds or removes), Code Editor
  (`Spot` on each node).
- `FlowStep.Uses` names a member by owner and key, as code links do (a `CodeRef`). A far end
  that isn't found is kept and shows as a leaf with a mismatch, like code links.
- No ER diagram: no database. The file shapes are the `Storage` classes above (D1).
