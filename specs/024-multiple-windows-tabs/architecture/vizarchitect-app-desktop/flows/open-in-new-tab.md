# Flow: open a node in a new tab, or a new tab with nothing selected (actions 1, 3)

```mermaid
flowchart TB
  subgraph Views
    MAP["Map: middle-click / Ctrl+double-click / menu Open in New Tab"]
    LST["Find, change list, comments list, back/forward:\nmiddle-click / Ctrl+opening click / row menu"]
    CR["Breadcrumb menu: Open in New Tab"]
    KEY["Ctrl+T (window key binding)"]
    PLUS["Tab bar + button"]
    OG["OpenGesture.WayOf → NewTabBehind | NewTabInFront"]
  end
  subgraph VM["View models"]
    LV["Level.OpenBox(BoxOpenRequest) → MapPlace of the box"]
    SM["SystemMapViewModel.JumpTo / ShowThread / GoTo (place, way, arrival)"]
    SEL{"MapNavigator.OpenSelectedOrCurrent:\nexactly one box selected?"}
    NAV["MapNavigator.Open(place, way, arrival)"]
    DUP{"MapTabsViewModel.FindOpen(place)?\n(not for breadcrumbs, back/forward,\nCtrl+T / + with nothing selected)"}
    SW["Activate(existing tab)"]
    NEW["OpenTab(place, copy of active tab's history,\nisInFront = way is NewTabInFront)\nright after the active tab"]
    SAME{"same place as the origin tab?"}
    SPOT["new tab's place carries the origin's MapViewSpot"]
    START["level's usual starting view"]
    SHOW["SystemMapViewModel.ShowTab(active)\nLevel = LevelFor(place); RestoreView;\narrival: select + center (Find), open thread (comments)"]
    NAME["tab Name = last breadcrumb\n(World, node name, member name)"]
  end
  subgraph Api["Core.Api"]
    READ["CodeMapFor / MethodFlowFor (window grouping)"]
  end

  MAP --> OG --> LV --> NAV
  LST --> SM --> NAV
  CR --> NAV
  KEY --> SEL
  PLUS --> NAV
  SEL -- yes --> NAV
  SEL -- "no: current place" --> NAV
  NAV --> DUP
  DUP -- yes --> SW --> SHOW
  DUP -- no --> NEW --> SAME
  SAME -- yes --> SPOT --> SHOW
  SAME -- no --> START --> SHOW
  NEW -. "NewTabBehind: stays inactive until clicked" .-> NAME
  SHOW --> READ
  SHOW --> NAME
```

A breadcrumb's plain click is unchanged: `InPlace`, never the "switch to the tab" rule.
