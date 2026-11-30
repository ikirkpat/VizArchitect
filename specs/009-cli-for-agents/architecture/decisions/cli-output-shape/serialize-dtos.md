# Option: Serialize the DTOs

| Layer | File | Change |
|---|---|---|
| CLI `Output/` | `JsonConverters.cs` [NEW] | Converters for `ItemId`, `CodePath`, `CodeKey`, enums as strings |
| CLI `Output/` | `AnswerWriter.cs` [NEW] | Serializes whatever DTO a command returns |

Trade-offs:
- ✅ Least code.
- ⚠️ The agent's JSON changes whenever a DTO changes for the desktop.
- ⚠️ Screen-only fields leak into the output.

```mermaid
flowchart LR
  D[Core.Api DTO] --> W[AnswerWriter + converters] --> S[stdout]
```
