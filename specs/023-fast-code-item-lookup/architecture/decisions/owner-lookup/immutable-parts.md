# D1 option B: Lookups only in parts that never change

## Changes

| Layer | File | Change |
|---|---|---|
| Domain (`Systems/`) | `Component.cs` | [NEW] `BuildUnitOf(ItemId)`: a direct lookup of its build units by id, built the first time it's needed. |
| Domain | `SoftwareSystem.Code.cs` | [CHANGED] `CodeNodesOf` finds the component by going through the list (3 on MiRead), then the build unit through `Component.BuildUnitOf`. Packages are still found by going through the list (119 on MiRead). `CodeNodeOf` uses the owner's `NodeOf`. |
| Domain | `BuildUnitCode.cs`, `ExternalPackage.cs` | [CHANGED] `NodeOf(CodeKey)`: direct lookup by key (built as D2 decides). |

## API contract change

None.

## Trade-offs

- ✅ No remembered state on the mutable `SoftwareSystem`, so it can't go stale.
- ✅ Small change: three classes, no write sites touched.
- ⚠️ Only part of what the request asked for. Finding a package is still a search through every package (119 on MiRead), and finding a component is still a short search.
- ⚠️ Most of the speed-up still comes, because the code item search (up to 4,922) was the big one.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    +CodeNodeOf(owner, key) [CHANGED]
    +CodeNodesOf(owner) [CHANGED]
  }
  class Component {
    +BuildUnits
    +BuildUnitOf(id) [NEW]
  }
  class BuildUnitCode {
    +NodeOf(key) [NEW]
  }
  class ExternalPackage {
    +NodeOf(key) [NEW]
  }
  SoftwareSystem --> Component
  SoftwareSystem --> ExternalPackage
  Component --> BuildUnitCode
```

## Flow chart (any action that looks up a code item)

```mermaid
flowchart LR
  subgraph Caller
    C[plan status / names / moves / flows]
  end
  subgraph Systems
    N[CodeNodeOf] --> W{package?}
    W -- yes --> P[go through packages] --> K
    W -- no --> CO[go through components] --> BU[Component.BuildUnitOf id] --> K[NodeOf key]
  end
  C --> N
  K --> C
```
