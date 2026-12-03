# Class diagram: VizArchitect.CodePort and VizArchitect.CodePort.Net

```mermaid
classDiagram
  direction LR
  namespace CodePort {
    class ICodeAdapter { +Read(projectFilePath) }
    class CodeReadResult { +Nodes +Links +ProjectReferences +Packages +Problem +Flows NEW }
    class CodeFlowInfo { +Member CodeKey +Steps NEW }
    class CodeStepInfo { +Key +Kind FlowNodeKind +Target CodeTargetInfo? +Uses CodeKey? +Text +Name +Line +Branches NEW }
    class CodeBranchInfo { +Label +Steps NEW }
    class CodeTargetInfo
  }
  namespace CodePortNet {
    class CSharpCodeAdapter
    class ProjectReader { +Read() CHANGED }
    class FlowReader { +FlowsOf(members, compilation) NEW }
    class StatementSteps { +StepsOf(block) NEW }
    class HelperInliner { +Inline(call, path) NEW }
    class InnerFunctions { +Name(declaring, kind, index) NEW }
    class FlowStepKeys { +Of(member, position path) NEW }
    class TargetResolver
    class Visibility
  }
  ICodeAdapter <|.. CSharpCodeAdapter
  CSharpCodeAdapter --> ProjectReader
  ProjectReader --> FlowReader
  FlowReader --> StatementSteps
  StatementSteps --> HelperInliner
  StatementSteps --> InnerFunctions
  StatementSteps --> FlowStepKeys
  StatementSteps --> TargetResolver
  StatementSteps --> Visibility
  CodeReadResult --> CodeFlowInfo
  CodeFlowInfo --> CodeStepInfo
  CodeStepInfo --> CodeBranchInfo
  CodeBranchInfo --> CodeStepInfo
  CodeStepInfo --> CodeTargetInfo
```

- `FlowNodeKind` is in `VizArchitect.Domain.Common` (`MemberUse`, `Decision`, `Loop`, `TryBlock`,
  `Exit`, `InnerFunction`; Core adds `Method` for the root and `ArrowBack` only in the read DTOs).
- A step's `Uses` and `Target` are set for member uses; `Text` holds a decision's or loop's
  condition and an exit's keyword; `Name` holds an inner function's name. Every non-leaf step holds
  its steps in `Branches` (a loop, try block or inner function has unlabeled or labeled branches;
  a member use has none).
- A call to an interface or overridable member is an ordinary member use; Core turns it into a
  decision over implementations.
