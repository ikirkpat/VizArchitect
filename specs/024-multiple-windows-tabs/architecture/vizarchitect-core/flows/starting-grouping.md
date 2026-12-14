# Flow: a system's starting grouping (actions 11.1.1–11.1.3)

```mermaid
flowchart TB
  subgraph Store["Storage"]
    F["JsonSystemFolderStore reads <system>.vas\n(any old codeGrouping ignored)"]
  end
  subgraph Core["Core"]
    S["SoftwareSystem (no grouping)"]
    SG["StartingGrouping.Of(system, adapters)"]
    L{"every build unit's adapter has\nthe same NaturalGrouping?"}
    N["that grouping"]
    NS["Namespace (mixed, or no build units)"]
    M["SystemMapper → SystemDto.StartingGrouping"]
  end
  subgraph Port["CodePort"]
    AD["ICodeAdapter.NaturalGrouping (C#: Namespace)"]
  end
  F --> S --> SG --> L
  L --> AD
  L -- yes --> N --> M
  L -- no --> NS --> M
  M --> APPS["desktop: first window's Grouping; CLI: default --grouping"]
```
