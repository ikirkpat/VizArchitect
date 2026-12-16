# Flow: 6. Read and show TypeScript method flows

Reading runs inside the read ([flow 3](3-read-code.md)), in the Reading method flows stage.
Showing is Core's, unchanged.

```mermaid
flowchart TB
  subgraph Node[node reader]
    FR[FlowReader: each shown member] --> MC{MemberCode has a body?}
    MC -->|interface / abstract method, constructor, plain property or field, other constant| None[no flow]
    MC -->|method, accessor with code, exported function, const holding a function| SS[StatementSteps, in written order]
    SS --> D[decisions: if / else if / else, switch, ?:, ?., ??, ??=]
    SS --> J[JsxSteps: element → member use; && / || inside JSX → decision]
    SS --> A[ArrayLoops: map, forEach, filter, reduce, some, every, find... with a callback → loop holding its steps]
    SS --> LP[loops: for, for…of, for…in, while, do…while]
    SS --> TB[try / catch / finally]
    SS --> EX[exits: return, throw, break]
    SS --> IN[InnerFunctions: arrow functions, function expressions, nested functions]
    SS --> UM[UsedMembers → member use of a shown or outside member]
    SS --> HI[HelperInliner: hidden helper's steps in line, once per path]
    D & J & A & LP & TB & EX & IN & UM & HI --> K[FlowStepKeys + FlowLabels → CodeFlowInfo]
  end
  subgraph Adapter[.NET]
    RO[ReaderOutput] --> R[CodeReadResult.Flows]
  end
  subgraph Core
    R --> RM[ReadMapping: flow on its member's code node] --> ST[(system folder)]
    UI[scope into a member] --> MFB[MethodFlowBuilder]
    MFB --> IMF[ImplementationFinder: a use of an interface member → decision over implementations, 6.6]
    MFB --> ST
  end
  K --> RO
```

Notes:

- **Interface calls (6.6, B):** no Core change. `ImplementationFinder` works from the "implements"
  and "inherits" links and members with the same name, whatever the language. TypeScript gets this
  once `InheritanceFinder` writes those links and implementing members are named the same.
- `&&` and `||` outside JSX aren't decisions. A callback passed to an array iterating method isn't
  an inner function; its loop holds its steps.
