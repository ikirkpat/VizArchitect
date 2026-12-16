# D1 option B: Work them out from the member's key

## Changes

| Layer | File | Change |
|---|---|---|
| Port | `CodePort/ICodePlanningHelp.cs` | `[CHANGED]` `DetailsOf(kind, kindLabel, key)` |
| Adapter | `CodePort.Net/CSharpPlanningHelp.cs` | `[CHANGED]` parses a doc-comment key's parameter list (`System.String` → `string`, generics `{}`, arrays, `@` by reference) into `parameters` lines |
| Core | `CodeMaps/CodeMapBuilder.cs` | `[CHANGED]` a read member's box gets the worked-out details |
| Core | `ApiAdapters/OpenSystemApi.cs` | `[CHANGED]` `EditCodeNode` and the plan's compare treat worked-out details as the member's own |

## API contract change

None.

## Trade-offs

- ✅ Nothing new saved; works without a refresh, so no D2 needed.
- ⚠️ Shows types only (`string`), never parameter names, defaults or return type.
- ⚠️ Typing `string text` back doesn't match the worked-out `string`, so bug 006 stays unless the compare learns to ignore names.
- ⚠️ A second parser of keys, kept in step with `CodeKeys` by hand.

## Class diagram

```mermaid
classDiagram
  class ICodePlanningHelp { <<CodePort CHANGED>> +DetailsOf(kind, label, key) }
  class CSharpPlanningHelp { <<CHANGED>> key → parameters }
  class CodeMapBuilder { <<CHANGED>> }
  class OpenSystemApi { <<CHANGED>> }
  ICodePlanningHelp <|.. CSharpPlanningHelp
  CodeMapBuilder --> ICodePlanningHelp
  OpenSystemApi --> ICodePlanningHelp
```

## Flow (show and edit)

```mermaid
flowchart LR
  B[map box / edit] --> H[PlanningHelp.DetailsOf key]
  H --> P[parameters: types only]
  P --> E[EditCodeNode compares with worked-out details]
```
