# Flow: each window keeps its own View choices and per-box view actions (action 11)

```mermaid
flowchart TB
  subgraph Views
    VM1["View menu in window A (Group Code by Folder,\nShow External Packages, Diffs Only, Layout, labels…)"]
    BOX["box menu / keys in window A: Hide, Expand, move a box…"]
    CANV["window A's MapCanvas: box positions per level object"]
  end
  subgraph VM["View models (window A only)"]
    MW["window A's MainWindowViewModel View command"]
    MAP["window A's SystemMapViewModel: choice set;\nGrouping change → FollowGroupingChange\n(drops code levels below build units)"]
    LVL["window A's level objects keep hidden / expanded /\ncollapsed / shownByHand / hidden connections"]
    START["first window: Grouping = SystemDto.StartingGrouping"]
  end
  subgraph Api["Core.Api"]
    READ["CodeMapFor(request with A's Grouping, show options, DiffsOnly)"]
  end

  VM1 --> MW --> MAP --> READ
  BOX --> LVL --> READ
  BOX --> CANV
  START --> MAP
  NOTE["window B: own SystemMapViewModel, own levels,\nown canvas: unaffected"]
```

Group Code by Folder is screen state now: no `SetCodeGrouping`, no unsaved work, no edit lock,
so it stays on while read only. The plan changes panel's hidden state and width are kept per window
in `PlanChangesViewModel`.
