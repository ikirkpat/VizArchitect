# A. Its own read

| Layer | File | Change |
|---|---|---|
| Core.Api | `IOpenSystem.cs` | `[NEW]` `MethodFlowDto MethodFlowFor(MethodFlowRequest request)` |
| Core.Api | `MethodFlowRequest`, `MethodFlowDto`, `FlowNodeDto`, `FlowBranchDto`, `FlowClassBoxDto` | `[NEW]` |
| Core | `Flows/MethodFlowBuilder.cs`, `Flows/ImplementationFinder.cs`, `Flows/ClassBoxRuns.cs` | `[NEW]` |
| Core | `ApiAdapters/OpenSystemApi.cs`, `ApiAdapters/FlowMapper.cs` | `[CHANGED]` / `[NEW]` |
| Desktop | `ViewModels/MethodFlowLevelViewModel.cs` | `[NEW]` reads `MethodFlowFor` |
| CLI | `Commands/FlowCommands.cs` (`flow show`) | `[NEW]` |

**API contract**

```text
MethodFlowFor(MethodFlowRequest) -> MethodFlowDto
MethodFlowRequest: Member CodeBoxRef, Collapsed IReadOnlyCollection<string>, ShowsPlatformLibraries bool
MethodFlowDto: Root FlowNodeDto, ClassBoxes IReadOnlyList<FlowClassBoxDto>, Crumbs IReadOnlyList<CodeCrumbDto>
FlowNodeDto: Path string, CopyKey string, Kind FlowNodeKind, Name string, Text string?, Box CodeBoxRef?,
  ClassBoxId string?, Branches IReadOnlyList<FlowBranchDto>, LoopsBackTo string?, IsCollapsed bool,
  Spot CodeSpotDto?, PlanStatus PlanStatusDto?, StepRef FlowStepRef?
FlowBranchDto: Label string?, Nodes IReadOnlyList<FlowNodeDto>
FlowClassBoxDto: Id string, Label string, Type CodeBoxRef, CopyKey string
errors: DomainRuleException (not a member with a flow; build unit not refreshed)
```

**Trade-offs**

- ✅ `CodeMapDto` and every code level stay as they are.
- ✅ The tree is ready to print in the command-line app and to lay out as a tree in the desktop.
- ⚠️ A second read method and its fakes (`FakeOpenSystem.ScriptMethodFlow`).

```mermaid
classDiagram
  class IOpenSystem { +MethodFlowFor(request) NEW }
  class MethodFlowBuilder { +Build(snapshot, request) NEW }
  class FlowNodeDto { +Path +CopyKey +Kind +Branches +LoopsBackTo NEW }
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> MethodFlowBuilder
  MethodFlowBuilder --> FlowNodeDto
```

```mermaid
flowchart LR
  subgraph App
    Level[MethodFlowLevelViewModel / flow show]
  end
  subgraph Core.Api
    Read[IOpenSystem.MethodFlowFor]
  end
  subgraph Core
    Api[OpenSystemApi] --> Builder[MethodFlowBuilder] --> Snap[ReadSnapshot]
  end
  Level --> Read --> Api
```
