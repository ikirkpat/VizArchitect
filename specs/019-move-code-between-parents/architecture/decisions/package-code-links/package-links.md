# D2 option A: Package links

## Changes

| Layer | File | Change |
|---|---|---|
| Systems | `Systems/ExternalPackage.cs` | New `Links` (code links that start in its nodes), empty by default; `WithCode(nodes, links)` |
| Systems | `Systems/SoftwareSystem.Code.cs` | `AllLinks()` adds every package's links |
| Systems | `Systems/SoftwareSystem.Planning.cs` | `AddPlannedCodeLink` stores a link in its source owner (build unit or package); `RePointCodeEnds` also walks packages; a cross-owner move re-homes links to the new source owner |
| Storage | none | Packages' files are written only from the actual state, which never has package links |

## Trade-offs

- ✅ "A link lives with the code it starts in" holds everywhere, so re-homing is one rule.
- ✅ Moving code out of a package and back needs no special case.
- ⚠️ `ExternalPackage` grows a field that's empty outside plans.

## Class diagram

```mermaid
classDiagram
  class ExternalPackage {
    Nodes
    Links [NEW]
    WithCode(nodes, links) [NEW]
  }
  class SoftwareSystem {
    AllLinks() [CHANGED: + package links]
    AddPlannedCodeLink(link) [CHANGED: package sources]
    MovePlannedCodeNode(owner, key, toOwner, toParent) [CHANGED]
  }
  SoftwareSystem --> ExternalPackage
  SoftwareSystem --> BuildUnitCode
```

## Flow: moving a type into a package

```mermaid
flowchart LR
  subgraph Planning
    E[CodeNodeEntry.Edit] --> S[SoftwareSystem.MovePlannedCodeNode]
  end
  subgraph Systems
    S --> N[move subtree nodes to the package]
    S --> L[re-home links starting in them to ExternalPackage.Links]
    S --> R[re-point link ends and member uses]
  end
```
