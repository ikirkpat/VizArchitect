# Option: Two plain settings

## Changes

| Layer | Files | What changes |
|---|---|---|
| Domain.Common | `LinkMaker` [NEW] | `Hand`, `Code`, `RollUpOnly`. |
| Systems/Integrations | `IntegrationPattern` | `+ MadeBy: LinkMaker`, `+ NeedsCodeEnd: bool`, `+ RollsUpInto: ItemId?`, `+ CanJoin(fromKind, toKind, catalog)`. |
| Systems/Integrations | `IntegrationCatalog` | Sets them: package reference and calls out to `Hand`; calls, inherits, implements `Code`; references `RollUpOnly` + `NeedsCodeEnd`. `SourcePointsOn` lists only points with a `Hand` pair. |
| Systems | `SoftwareSystem.Integrations.cs` | Hand-made link refused unless its pattern is `Hand`. |
| Systems | `SoftwareSystem.Code.cs` | Found code link refused unless its pattern is `Code`; "source reference" stays `Hand` (found or made). |

## API contract change

`IntegrationPatternDto` gains `MadeBy`, `NeedsCodeEnd`, `RollsUpIntoName`.

## Trade-offs

- ✅ Reads like the request: "references needs a code end", "references is never made".
- ✅ Two small checks, each in one place.
- ⚠️ A future rule about end kinds (other than "needs a code end") needs another setting.

## Shape

```mermaid
classDiagram
  class IntegrationPattern {
    Pairs
    MadeBy: LinkMaker
    NeedsCodeEnd: bool
    RollsUpInto: ItemId?
    CanJoin(fromKind, toKind, catalog) bool
  }
  class LinkMaker { <<enum>> Hand; Code; RollUpOnly }
  IntegrationPattern --> LinkMaker
```

```mermaid
flowchart LR
  C[CanJoin from, to] --> P{a pair whose points sit on from and to?}
  P -- no --> N[false]
  P -- yes --> K{NeedsCodeEnd?}
  K -- no --> Y[true]
  K -- yes --> E{from or to is code-level?}
  E -- yes --> Y
  E -- no --> N
```
