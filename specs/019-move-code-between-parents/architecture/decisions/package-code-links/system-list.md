# D2 option C: System list

## Changes

| Layer | File | Change |
|---|---|---|
| Systems | `Systems/SoftwareSystem.Code.cs` | New private `packageCodeLinks` list, empty in the actual state; `AllLinks()` adds it |
| Systems | `Systems/SoftwareSystem.Planning.cs` | Cross-owner moves and `AddPlannedCodeLink` use it for links starting in package code; `RePointCodeEnds` walks it; `Copy` copies it |

## Trade-offs

- ✅ `ExternalPackage` stays as it is.
- ⚠️ A second place for code links, beside the build units', with its own copying and re-pointing.
- ⚠️ Moving code out of a package means taking its links out of the system list and into a build unit.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    -packageCodeLinks [NEW]
    AllLinks() [CHANGED]
    MovePlannedCodeNode(owner, key, toOwner, toParent) [CHANGED]
  }
```

## Flow: moving a type into a package

```mermaid
flowchart LR
  subgraph Systems
    S[MovePlannedCodeNode] --> N[move subtree nodes to the package]
    S --> L[move links starting in them to packageCodeLinks]
    S --> R[re-point link ends and member uses]
  end
```
