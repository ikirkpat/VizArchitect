# Flow: a refresh reads method flows (request 2)

```mermaid
flowchart TB
  subgraph Core[VizArchitect.Core]
    Run[GenerationRun] --> Port[ICodeAdapter.Read]
    Map[ReadMapping: nodes, links, flows CHANGED]
  end
  subgraph Net[VizArchitect.CodePort.Net]
    Adapter[CSharpCodeAdapter] --> Reader[ProjectReader]
    Reader --> Sym[SymbolReader: shown nodes]
    Reader --> Calls[CallFinder: calls links]
    Reader --> Flow[FlowReader NEW]
    Flow --> Steps[StatementSteps: walk body in order NEW]
    Steps -->|if / switch / ?: / ?. / ??| Dec[Decision + labeled branches]
    Steps -->|for / foreach / while / do| Loop[Loop + body]
    Steps -->|try| Try[TryBlock: normal, catch..., finally]
    Steps -->|return / throw / break| Exit[Exit]
    Steps -->|lambda / local function / query| Inner[InnerFunction: InnerFunctions.Name + own steps]
    Steps -->|use of shown member| Use[MemberUse: TargetResolver.Locate]
    Steps -->|call to private helper| Help[HelperInliner: helper's steps in line, once per path]
  end
  Code[(User's code, read only)]
  Port --> Adapter
  Reader --> Code
  Reader -->|CodeReadResult + Flows| Map
  Map --> Change[GenerateCodeChange: member CodeNode.Flow, BuildUnitCode.HasFlows = true]
```
