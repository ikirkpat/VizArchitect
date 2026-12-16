# D1 option A: Read them from the code and save them

## Changes

| Layer | File | Change |
|---|---|---|
| Port | `CodePort/CodeNodeInfo.cs` | `[CHANGED]` optional `Details` |
| Adapter | `CodePort.Net/MemberDetails.cs` | `[NEW]` a member symbol's `parameters` and `returnType` lines, in the planning help's format |
| Adapter | `CodePort.Net/SymbolReader.cs` | `[CHANGED]` `MemberNode` adds the details |
| Core read | `Generating/ReadMapping.cs` | `[CHANGED]` keeps a read node's details |
| Core store | `Storage/CodeNodeFileDocument.cs`, `CodeFiles.cs` | `[CHANGED]` optional `details`, left out when empty (compact code files); older files load without them |

## API contract change

None. `CodeBoxDto.Details` already exists (filled by the fixed part).

## Trade-offs

- ✅ The panel and `code edit` start from the member as written: names, modifiers, defaults, return type.
- ✅ Typing the code's parameters back matches the actual member, so the plan drops the change (bug 006).
- ✅ The plan's field-by-field compare needs no change.
- ⚠️ Code files grow by one short field per member with parameters or a return type.
- ⚠️ Members read before the fix have none until their build unit is refreshed (D2).

## Class diagram

```mermaid
classDiagram
  class CodeNodeInfo { <<CodePort CHANGED>> +Details? }
  class MemberDetails { <<CodePort.Net NEW>> +Of(member) details }
  class SymbolReader { <<CHANGED>> +MemberNode() }
  class ReadMapping { <<CHANGED>> }
  class CodeNode { +Details }
  class CodeFiles { <<CHANGED>> details in, out }
  SymbolReader --> MemberDetails
  SymbolReader --> CodeNodeInfo
  ReadMapping --> CodeNodeInfo
  ReadMapping --> CodeNode
  CodeFiles --> CodeNode
```

## Flow (read)

```mermaid
flowchart LR
  G[Generate / Refresh] --> R[SymbolReader.MemberNode + MemberDetails]
  R --> I[CodeNodeInfo with Details]
  I --> M[ReadMapping: CodeNode with Details]
  M --> S[(code file: node details)]
```
