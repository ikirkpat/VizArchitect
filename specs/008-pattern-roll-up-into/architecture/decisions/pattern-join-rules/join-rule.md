# Option: General join rule

## Changes

| Layer | Files | What changes |
|---|---|---|
| Domain.Common | `LinkMaker` [NEW], `KindGroup` [NEW] | `Hand`, `Code`, `RollUpOnly`; `Code`, `BuildUnitLevel`, `System`, `Any`. |
| Systems/Integrations | `JoinRule` [NEW] | `(From: KindGroup, To: KindGroup)`. |
| Systems/Integrations | `IntegrationPattern` | `+ MadeBy`, `+ Joins: IReadOnlyList<JoinRule>`, `+ RollsUpInto`, `+ CanJoin(...)`. |
| Systems/Integrations | `IntegrationCatalog` | References: `Joins = [Code → Any, Any → Code]`; others `[Any → Any]`. `SourcePointsOn` as in the other option. |
| Systems | `SoftwareSystem.Integrations.cs`, `.Code.cs` | As in the other option. |

## API contract change

`IntegrationPatternDto` gains `MadeBy`, `Joins`, `RollsUpIntoName`.

## Trade-offs

- ✅ Any end-kind rule a future pattern needs fits without a new setting.
- ⚠️ Two new types and a list to check, for one rule needed today.
- ⚠️ Overlaps the points, which already say which kinds a pattern can join: two places to look.

## Shape

```mermaid
classDiagram
  class IntegrationPattern { Pairs; MadeBy; Joins; RollsUpInto; CanJoin() }
  class JoinRule { From: KindGroup; To: KindGroup }
  IntegrationPattern --> "*" JoinRule
```

```mermaid
flowchart LR
  C[CanJoin from, to] --> P{a pair whose points sit on from and to?}
  P -- no --> N[false]
  P -- yes --> J{any JoinRule matches from, to?}
  J -- yes --> Y[true]
  J -- no --> N
```
