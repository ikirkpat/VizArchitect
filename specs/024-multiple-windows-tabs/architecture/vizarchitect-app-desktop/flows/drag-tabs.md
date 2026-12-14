# Flow: reorder, detach and join tabs (actions 8, 9, 10)

```mermaid
flowchart TB
  subgraph Views
    PR["MapTabBar: press on a tab, capture pointer"]
    MV["pointer moves"]
    DET{"TabDetachRule.IsDetached(offset from bar, scaling)\n≈ 5 mm"}
    SL["TabDropSpot.IndexAt(x) → slide tabs aside (animated)"]
    REL1["release → Tabs.Move(tab, index)"]
    MENU["tab menu: Split to New Window"]
    BAR{"TabDragCoordinator.BarAt(screen point)\nover a bar?"}
    GAP["that bar opens a gap at TabDropSpot.IndexAt"]
    REL2["release over a bar"]
    REL3["release elsewhere: window stays there"]
    FOLLOW["dragged window follows the pointer"]
  end
  subgraph VM["View models"]
    CAN{"Tabs.CanTakeOut(tab)?\n(not the primary's last tab)"}
    ONLY{"secondary window's only tab?"}
    SPLIT["Session.SplitToNewWindow(tab, from, point):\nTabs.TakeOut(tab); new window with copies of\nthe source window's view state; the tab keeps its history"]
    JOIN["target.Tabs.Insert(tab, index);\nsource.Tabs.TakeOut(tab)"]
    EMPTY{"source left with no tabs?"}
    CLOSE["Session.CloseWindow(source)"]
    SHOW["target Map.ShowTab(tab):\nits own levels for the tab's places"]
  end

  PR --> MV --> DET
  DET -- no --> SL --> REL1
  DET -- yes --> CAN
  CAN -- no --> SL
  CAN -- yes --> ONLY
  ONLY -- yes --> FOLLOW
  ONLY -- no --> SPLIT --> FOLLOW
  MENU --> CAN
  FOLLOW --> BAR
  BAR -- yes --> GAP --> REL2 --> JOIN --> EMPTY
  BAR -- no --> REL3
  EMPTY -- yes --> CLOSE
  EMPTY -- no --> SHOW
  JOIN --> SHOW
```
