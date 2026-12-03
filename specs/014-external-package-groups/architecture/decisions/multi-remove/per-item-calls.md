# Option A: One call per item

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop / ViewModels | `MapLevelViewModel.cs` [CHANGED] | `RemoveSelected` with several shown items calls `RemoveWithoutAsking(item)` per item; one item keeps `RemoveSelectedItem` (asks) |
| Desktop / levels | four level view models [CHANGED] | `CanRemove(item)` and `RemoveWithoutAsking(item)` per kind they show; a group calls `RemovePackageGroup` |
| Core / Api | — | no change |

## Trade-offs

- ✅ No new change kind; every existing rule and plan fold applies unchanged.
- ✅ A refused item doesn't stop the rest.
- ⚠️ One `Changed` (and map re-read) per item.
- ⚠️ Removing a build unit then its link gives a "no such link" error for the link; the loop skips
  items already gone.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel {
    RemoveSelected()
    CanRemove(item)*
    RemoveWithoutAsking(item)*
  }
  class IOpenSystem {
    <<interface>>
    RemoveComponent()
    RemoveBuildUnit()
    RemoveIntegration()
    RemoveCodeNode()
    RemoveExternalPackage()
    RemovePackageGroup()
  }
  MapLevelViewModel ..> IOpenSystem
```

## Flow: Delete with several selected

```mermaid
flowchart LR
  subgraph Desktop
    K[Delete key] --> R[Level.RemoveSelected] --> L{each shown item}
    L --> C[IOpenSystem.Remove... per kind]
  end
  subgraph Core
    A[OpenSystem.Apply] --> G[Changed]
  end
  C --> A --> G --> RR[Level reloads]
```
