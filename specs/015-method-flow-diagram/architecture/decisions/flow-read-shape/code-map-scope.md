# B. A scope of `CodeMapFor`

| Layer | File | Change |
|---|---|---|
| Core.Api | `CodeScopeRef.cs` | `[CHANGED]` `ForFlow(CodeBoxRef member)` |
| Core.Api | `CodeBoxDto`, `CodeLineDto`, `CodeMapDto` | `[CHANGED]` flow kinds, copy key, class box ID, branch label, arrow-back flag |
| Core | `CodeMaps/CodeMapBuilder.cs` | `[CHANGED]` hands a flow scope to `Flows/MethodFlowBuilder` and flattens it |
| Desktop | `ViewModels/CodeLevelViewModel.cs` | `[CHANGED]` flow scope: tree layout, editing |
| CLI | `map show` | `[CHANGED]` flow scope |

**API contract**

```text
CodeMapFor(CodeMapRequest { Scope = CodeScopeRef.ForFlow(member) }) -> CodeMapDto
CodeBoxDto + FlowKind FlowNodeKind?, CopyKey string?, ClassBoxId string?, Path string?
CodeLineDto + BranchLabel string?, IsArrowBack bool
(rest unchanged)
```

**Trade-offs**

- ✅ No new read method; `map show` covers flows too.
- ⚠️ Every code map DTO carries flow-only fields that are null on normal levels.
- ⚠️ The tree must be flattened into boxes and lines, then rebuilt by the desktop for tree layout.
- ⚠️ `CodeLevelViewModel` takes on a second job (flow editing), against "a new level is a new class".

```mermaid
classDiagram
  class CodeScopeRef { +ForFlow() CHANGED }
  class CodeBoxDto { +FlowKind +CopyKey +ClassBoxId CHANGED }
  class CodeMapBuilder { +Build() CHANGED }
  CodeMapBuilder --> MethodFlowBuilder
```

```mermaid
flowchart LR
  Level[CodeLevelViewModel] --> Read[IOpenSystem.CodeMapFor] --> Builder[CodeMapBuilder] --> Flow[MethodFlowBuilder]
```
