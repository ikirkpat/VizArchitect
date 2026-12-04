# API contract: VizArchitect.Core.Api (`IOpenSystem`)

## `MethodFlowFor` [NEW] (read, any thread)

```text
MethodFlowDto MethodFlowFor(MethodFlowRequest request)
MethodFlowRequest: Member CodeBoxRef, Collapsed IReadOnlyCollection<string>,
  Opened IReadOnlyCollection<string> [NEW], OpensUsedMembers bool [NEW], ShowsPlatformLibraries bool
MethodFlowDto: Root FlowNodeDto, ClassBoxes IReadOnlyList<FlowClassBoxDto>, Crumbs IReadOnlyList<CodeCrumbDto>
FlowNodeDto: Path string, CopyKey string, Kind FlowNodeKind, Name string, Text string?, Box CodeBoxRef?,
  ClassBoxId string?, Branches IReadOnlyList<FlowBranchDto>, LoopsBackTo string?, IsCollapsed bool,
  Spot CodeSpotDto?, PlanStatus PlanStatusDto?, Step FlowStepRef?
  IsCollapsed [CHANGED meaning]: also true for a used member whose own flow is closed
FlowBranchDto: Label string?, Nodes IReadOnlyList<FlowNodeDto>
FlowClassBoxDto: Id string, Label string, Type CodeBoxRef, CopyKey string, PlanStatus PlanStatusDto?
throws: DomainRuleException (member has no flow, build unit not refreshed, not offered for the member)
```

## Flow writes [NEW] (plan only)

```text
void AddFlowStep(FlowStepDraft draft)
void EditFlowStep(FlowStepRef step, FlowStepDraft draft)
void MoveFlowStep(FlowStepRef step, FlowPlace place)
void RemoveFlowStep(FlowStepRef step)
FlowStepDraft: Member CodeBoxRef, Kind FlowNodeKind, Uses CodeBoxRef?, Text string?, Name string?, Place FlowPlace
FlowPlace: Parent string?, Branch int, After string?
FlowStepRef: Member CodeBoxRef, Key string
throws: DomainRuleException (no plan open, step or place gone, kind needs Uses or Text), EditLockedException
```

## Changed shapes

```text
CodeBoxDto + HasFlow bool        (scoping in is offered)
PlanItemRef + ForFlowStep(CodeBoxRef member, string key)
(rest unchanged)
```

## Used unchanged

```text
RevertPlanItem(PlanItemRef)      reverts a step entry (re-checking first/last use) or a calls link entry
Find(FindRequest)                picks the member a step uses, in the details panel
Changed                          raised after every flow write; screens re-read MethodFlowFor
```
