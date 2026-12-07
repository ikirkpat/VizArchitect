# D2 option B: Stay where they were

## Changes

| Layer | File | Change |
|---|---|---|
| Systems | `Systems/SoftwareSystem.Planning.cs` | A cross-owner move re-points link ends but leaves each link in the list it was in; `AddPlannedCodeLink` from package code stores it in some build unit (the one the item came from, found from the actual state) |
| Docs | Core module doc | `BuildUnitCode` no longer holds only "the code links that start in it" in a plan's shown copy |

## Trade-offs

- ✅ No change to `ExternalPackage`.
- ⚠️ Breaks the documented rule that a build unit's links start in its own code.
- ⚠️ A planned link from code that was always in a package has no build unit to live in.
- ⚠️ Moving code a second time has to find links wherever they were left.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    MovePlannedCodeNode(owner, key, toOwner, toParent) [CHANGED: no re-homing]
    AddPlannedCodeLink(link) [CHANGED: picks a build unit for package sources]
  }
  SoftwareSystem --> BuildUnitCode
```

## Flow: moving a type into a package

```mermaid
flowchart LR
  subgraph Systems
    S[MovePlannedCodeNode] --> N[move subtree nodes to the package]
    S --> R[re-point link ends in place]
  end
```
