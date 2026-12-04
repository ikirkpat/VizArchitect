# C. Own file per build unit, read on first scope-in

As B, plus:

| Layer | File | Change |
|---|---|---|
| Storage | `ISystemFolderStore` | `[CHANGED]` `LoadFlows(component, buildUnit)` |
| ApiAdapters | `ReadSnapshot` | `[CHANGED]` loads and caches flows per build unit on first use |
| Editing | `OpenSystem` | `[CHANGED]` flows not in `SoftwareSystem` until asked for; a refresh and a plan merge must load them first |

No API change.

**Trade-offs**

- ✅ Opening is as fast as today.
- ⚠️ `MethodFlowFor` reads the disk, against the module rule that reads work from the snapshot,
  and eats into its 1-second limit (a recursive flow can touch many build units).
- ⚠️ Plan merging and calls sync need flows that may not be loaded yet.

```mermaid
classDiagram
  class ISystemFolderStore { +LoadFlows() CHANGED }
  class ReadSnapshot { +FlowsOf(buildUnit) CHANGED }
  ReadSnapshot --> ISystemFolderStore
```

```mermaid
flowchart LR
  Api[OpenSystemApi.MethodFlowFor] --> Snap[ReadSnapshot]
  Snap -->|first use| Store[JsonSystemFolderStore.LoadFlows] --> Flows[(flows/c.bu.json)]
```
