# Option: CLI output records

| Layer | File | Change |
|---|---|---|
| CLI `Output/` | `SystemOutput`, `ComponentOutput`, `BuildUnitOutput`, `ExternalSystemOutput`, `LinkOutput`, `CodeMapOutput`, `BoxOutput`, `LineOutput`, `BreakdownOutput`, `FoundItemOutput`, `PatternOutput`, `ErrorOutput` [NEW] | Plain records: strings, numbers, lists |
| CLI `Output/` | `OutputMapper.cs` [NEW] | DTO → output record |
| CLI `Output/` | `AnswerWriter.cs` [NEW] | Prints an answer as JSON, or as text with `--text` |

Trade-offs:
- ✅ The JSON shape is the CLI's own, documented by `describe`, and changes only on purpose.
- ✅ No converters for Domain.Common types; IDs are plain strings.
- ⚠️ A mapping layer to keep in step with Core.Api.

```mermaid
classDiagram
  class OutputMapper { +Map(dto) }
  class AnswerWriter { +Write(answer, isText) }
  class ComponentOutput
  OutputMapper --> ComponentOutput
  AnswerWriter --> ComponentOutput
```

```mermaid
flowchart LR
  D[Core.Api DTO] --> M[OutputMapper] --> R[Output record] --> W[AnswerWriter] --> S[stdout]
```
