# Flow: load a system's plans, recent plans included (request 3.3)

```mermaid
flowchart TB
  App([Desktop / CLI]) --> Open["ISystemSessions.Open(systemFile)"]
  subgraph Editing
    Open --> Steady[SystemSessions.LoadSteady]
    Steady --> Recents[IRecentPlans.For system file]
    Recents --> Each[each recent path that exists]
    Each --> Attach[SoftwareSystem.AttachPlan, place = file]
    Attach --> OS[new OpenSystem]
  end
  subgraph Storage
    Steady --> Load[JsonSystemFolderStore.Load]
    Load --> Folder["LoadPlans: plans/*.vap, any file name; place = plans folder + name"]
    Each --> LoadFile[LoadPlanFile path]
    LoadFile -->|missing or unreadable| Forget[IRecentPlans.Forget]
  end
  subgraph Api[Core.Api adapter]
    OS --> Plans["Plans: plans folder by created date, then recent newest first; PlanDto.IsRecent"]
  end
  Plans --> App
  Folder --> Disk[(system folder)]
  LoadFile --> Disk2[(plan files elsewhere)]
  Recents --> RecentFile[(recent-plans.json)]
```

- A recent plan isn't checked for ID clashes (request OQ16). Two listed plans can share an ID;
  `PlanRef` tells them apart (D1).
- A recent plan that can no longer be read is dropped, like one that's gone (request OQ22).
- `OpenSystem` also watches the settings folder (already does). When `recent-plans.json` changes
  and there's no unsaved work, it reloads, so both apps see the same list.
