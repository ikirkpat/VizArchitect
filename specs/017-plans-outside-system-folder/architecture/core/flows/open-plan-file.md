# Flow: read a plan file, and open it against a system (request 3.1, 3.2, 3.4)

```mermaid
flowchart TB
  App([Desktop / CLI]) --> Of["ISystemSessions.PlanFileOf(path)"]
  App --> OpenFile["IOpenSystem.OpenPlanFile(path)"]
  subgraph Editing
    Of --> Read[store.PlanFileOf]
    OpenFile --> Inside{path in this system's plans folder?}
    Inside -->|yes| ByPlace[OpenPlan plans folder + file name]
    Inside -->|no| Known{already in Plans?}
    Known -->|yes| ByFile[OpenPlan file place]
    Known -->|no| LoadIt[store.LoadPlanFile → SoftwareSystem.AttachPlan]
    LoadIt --> ByFile
    ByFile --> Note[IRecentPlans.Note]
    ByFile --> Watch[IFolderWatcher.WatchFile path]
    ByPlace --> Merge[OverlayMerge with this system's actual state → PlannedView]
    ByFile --> Merge
  end
  subgraph Storage
    Read --> Doc["read .vap; pointer resolved relative to it, or full path"]
    Doc --> Found{system file exists?}
    Found --> Dto["PlanFileDto(SystemFilePath, PlanId, Title, IsSystemFileFound)"]
  end
  Dto --> App
  Merge --> App
```

- Opening a plan changes nothing on disk and takes no edit lock, as today. Changes that don't line
  up with this system's actual state are flagged, never changed (request 3.1.3).
- `PlanFileOf` only reads. The apps use it to show the plan's system before any system is open
  (desktop) or to find the system when `--plan` is a path and `--system` isn't given (CLI).
