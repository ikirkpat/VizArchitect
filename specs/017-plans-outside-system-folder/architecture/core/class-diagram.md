# Class diagram: VizArchitect.Core (and Core.Api)

```mermaid
classDiagram
  direction LR

  namespace CoreApi {
    class IOpenSystem { <<interface>> Plans; OpenPlanRef; OpenPlan(PlanRef); OpenPlanFile(path); StartPlan(…, filePath); EditPlan(PlanRef,…); DeletePlan(PlanRef); SavePlanAs(path, folder) }
    class ISystemSessions { <<interface>> PlanFileOf(path); CopyPlan(source, target, overwrite); Open(systemFile) }
    class PlanRef { PlansFolderFileName; FilePath  [NEW] }
    class PlanDto { Id; Title; Ref; FilePath; IsRecent  [CHANGED] }
    class PlanFileFormat { FileFor(place, id); IsPlanFile(path)  [CHANGED] }
  }

  namespace Planning {
    class PlanPlace { FileName; FilePath; IsInPlansFolder; InPlansFolder(name); AtFile(path)  [NEW] }
    class Plan { Id; Title; Place  [CHANGED]; WithPlace(place) }
  }

  namespace Systems {
    class SoftwareSystem { Plans; PlanAt(place); AddPlan(…, place); AttachPlan(plan); MovePlan(place, newPlace); RemovePlan(place)  [CHANGED] }
  }

  namespace Editing {
    class OpenSystem { OpenPlanPlace; OpenPlan(place); OpenPlanFile(path); SavePlanAs(path, folder); watches open plan file  [CHANGED] }
    class SystemSessions { Open: attach recent plans; PlanFileOf; CopyPlan  [CHANGED] }
    class PlanChanges { StartPlanChange; EditPlanChange; DeletePlanChange; SetPlanEntryChange; RevertPlanItemChange: keyed by PlanPlace  [CHANGED] }
    class MovePlanChange { from place → to place  [NEW] }
  }

  namespace Storage {
    class ISystemFolderStore { <<interface>> Load; Save; PlanFileOf; LoadPlanFile(path) [NEW]; CopyPlanFile(source, target, overwrite) [NEW]; PlanIdsIn(folder) [NEW]; StampOf(folder, planFiles) [CHANGED] }
    class ItemRef { ForPlan(PlanPlace)  [CHANGED] }
    class IFolderWatcher { <<interface>> Watch(folder); WatchFile(path) [NEW] }
  }

  namespace Settings {
    class IRecentPlans { <<interface>> For(systemFile); Note(systemFile, planFile); Forget(systemFile, planFile)  [NEW] }
  }

  IOpenSystem <.. OpenSystem : via OpenSystemApi
  ISystemSessions <.. SystemSessions : via SystemSessionsApi
  OpenSystem --> SoftwareSystem
  SoftwareSystem "1" --> "*" Plan
  Plan --> PlanPlace
  OpenSystem ..> PlanChanges
  OpenSystem ..> MovePlanChange
  OpenSystem ..> ISystemFolderStore
  OpenSystem ..> IFolderWatcher
  OpenSystem ..> IRecentPlans
  SystemSessions ..> ISystemFolderStore
  SystemSessions ..> IRecentPlans
  ISystemFolderStore ..> ItemRef
  IOpenSystem ..> PlanRef
  IOpenSystem ..> PlanDto
```

Notes:

- `PlanPlace` is a domain value: the plans folder plus a file name, or a full file path. A plan
  in the plans folder has no full path until the system has a folder. `PlanRef` is its API twin;
  `PlanMapper` turns one into the other.
- `SoftwareSystem` checks ID uniqueness only among plans whose place is the plans folder (request
  OQ16, OQ24). Recent and outside plans are attached without that check.
- `JsonRecentPlans` (behind `IRecentPlans`) is `recent-plans.json` beside `code-editor.json`,
  keyed by the system file's full path. It keeps 10 entries per system, newest first. Missing
  files are dropped when the list is read.
- The store's `FilePathOf` uses the place. The plan file's system pointer is
  `Path.GetRelativePath(planFileFolder, systemFile)`, worked out on every write (request OQ9,
  OQ10).
