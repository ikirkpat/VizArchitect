# Option: Port, a "has namespaces" flag

## Changes

| Layer | File | Change |
|---|---|---|
| Port | `ICodeAdapter.cs` | [CHANGED] adds `bool HasNamespaces { get; }` |
| C# adapter | `CSharpCodeAdapter.cs` | [CHANGED] `HasNamespaces => true` |
| TS adapter | `TypeScriptCodeAdapter.cs` | `HasNamespaces => false` |
| Core | `CodeMaps/CodeIndex.cs` | [CHANGED] `GroupingFor`: a build unit whose language has no namespaces, by folder |
| Core | `Systems/NaturalGroupings.cs` (or a sibling) | [CHANGED] answers `HasNamespaces` per owner |
| Tests | `FakeCodeAdapter.cs` | [CHANGED] the new property |

## Trade-offs

- ✅ Says exactly what's true about the language.
- ⚠️ Changes the port and every adapter, the C# one included.
- ⚠️ Two per-language facts Core must keep in step for TypeScript.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter { <<interface>> Id; Name; NaturalGrouping; HasNamespaces [NEW]; Read() }
  class CodeIndex { -GroupingFor() [CHANGED] }
  CodeIndex ..> ICodeAdapter : HasNamespaces
```
