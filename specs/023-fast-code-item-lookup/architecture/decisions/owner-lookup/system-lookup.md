# D1 option A: Lookup on the system, dropped on change

## Changes

| Layer | File | Change |
|---|---|---|
| Domain (`Systems/`) | `SoftwareSystem.cs` | [NEW] private `ownerCode` field: a lookup from `CodeOwner` to that owner's code, or null until it's needed. [NEW] private `SetComponents…` and `SetPackages…` write helpers that change the list and set `ownerCode` to null. Every `components[...] =`, `Add`, `RemoveAt`, `Clear`, `AddRange` goes through them. |
| Domain | `SoftwareSystem.Code.cs` | [CHANGED] `CodeNodesOf` and `CodeNodeOf` read the owner from `ownerCode`, building it from `components` and `externalPackages` when it's null. [CHANGED] package and build unit writes use the helpers. |
| Domain | `SoftwareSystem.Planning.cs`, `.CodeMoves.cs`, `.Plans.cs` | [CHANGED] list writes use the helpers. `Copy` and `Snapshot` start the copy with no lookup. |
| Domain | `BuildUnitCode.cs`, `ExternalPackage.cs` | [CHANGED] `NodeOf(CodeKey)`: direct lookup by key (built as D2 decides). |

## API contract change

None.

## Trade-offs

- ✅ Both searches are direct: build units and packages.
- ✅ One place drops the lookup, so a new write that uses the helpers can't leave it stale.
- ✅ While a plan is being laid over the system, rebuilding after each change costs about what one search costs today.
- ⚠️ Mutable remembered state on `SoftwareSystem`. A future write that edits the lists directly, without the helpers, would leave the lookup stale. A unit test per write kind guards this.
- ⚠️ Touches about 20 write sites across five partial files.
- ⚠️ Reads of a shared snapshot from several threads need the lookup built safely (`Lazy`, or a one-time build behind `Interlocked`).

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    -components
    -externalPackages
    -ownerCode [NEW]
    +CodeNodeOf(owner, key) [CHANGED]
    +CodeNodesOf(owner) [CHANGED]
    -SetComponent…() [NEW]
    -SetPackage…() [NEW]
  }
  class BuildUnitCode {
    +Nodes
    +NodeOf(key) [NEW]
  }
  class ExternalPackage {
    +Nodes
    +NodeOf(key) [NEW]
  }
  SoftwareSystem --> BuildUnitCode : ownerCode
  SoftwareSystem --> ExternalPackage : ownerCode
```

## Flow chart (any action that looks up a code item)

```mermaid
flowchart LR
  subgraph Caller
    C[plan status / names / moves / flows]
  end
  subgraph Systems
    N[CodeNodeOf] --> L{ownerCode built?}
    L -- no --> B[build from components + packages] --> O
    L -- yes --> O[owner's code by CodeOwner]
    O --> K[NodeOf key]
  end
  C --> N
  K --> C
```
