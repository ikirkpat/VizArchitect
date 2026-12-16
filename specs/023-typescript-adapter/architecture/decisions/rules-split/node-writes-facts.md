# Option: Node writes raw facts

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/src/` | [NEW] walks every file; writes each declaration, export, reference (with what it resolved to) and statement tree |
| Adapter (.NET) | `SymbolReader`, `CallFinder`, `InheritanceFinder`, `FlowReader`, `JsxSteps`, `HelperInliner`, ... | [NEW] the request's rules in C#, over the facts |

## Trade-offs

- ✅ Rules in C#, unit-testable with the existing tools.
- ⚠️ The facts are big: every statement tree and resolved name, for 330 files.
- ⚠️ A rule that needs a question the facts didn't answer means changing both sides.
- ⚠️ We'd re-describe TypeScript's syntax tree in C#.

## Class diagram

```mermaid
classDiagram
  class TypeScriptCodeAdapter { Read() }
  class NodeReader { Run() }
  class FactsJson
  class SymbolReader
  class CallFinder
  class FlowReader
  TypeScriptCodeAdapter --> NodeReader
  NodeReader --> FactsJson
  TypeScriptCodeAdapter --> SymbolReader & CallFinder & FlowReader
  SymbolReader ..> FactsJson
```

## Read flow

```mermaid
flowchart LR
  Node[reader] -->|facts JSON| N[NodeReader] --> R[C# rule classes] -->|CodeReadResult| Core
```
