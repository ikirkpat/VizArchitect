# Flow: commands that show code take --grouping (action 21)

```mermaid
flowchart TB
  subgraph Cmd["Commands"]
    IN["map show / flow show / find / comment list / show\n[--grouping namespace|folder]"]
    G{"--grouping given?"}
    U["that grouping"]
    S["openSystem.Current.StartingGrouping"]
    OLD["code grouping … → unknown command (removed)"]
  end
  subgraph Api["Core.Api"]
    R["CodeMapFor / MethodFlowFor / Find / ThreadsOn / ThreadList (grouping)"]
  end
  subgraph Out["Output"]
    A["answer (system answers no longer have codeGrouping)"]
  end
  IN --> G
  G -- yes --> U --> R
  G -- no --> S --> R
  R --> A
```

Nothing is saved: the option only changes how that one command shows the code.
