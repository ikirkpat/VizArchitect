# Class diagram: VizArchitect.App.Desktop (with the VizArchitect.Core module it runs)

```mermaid
classDiagram
  namespace Desktop_Views {
    class MapCanvas {
      [CHANGED] ignores clicks while Level.IsBusy (pan, zoom still work)
    }
    class SystemMapView {
      [CHANGED] loading bar bound to Activity.IsBarShown
    }
  }
  namespace Desktop_ViewModels {
    class IBackgroundRunner {
      <<interface>>
      [NEW]
      Run~T~(work) Task~T~
      Delay(time) Task
    }
    class MapActivity {
      [NEW]
      +BarDelay = 250 ms
      +IsBusy bool
      +IsBarShown bool
      +Run(work) Task
      +Run~T~(work) Task~T~
    }
    class SystemMapViewModel {
      [CHANGED]
      +Activity MapActivity
      +Level (sets IsShown, old and new)
      -CloseLevel(level) calls Close()
    }
    class MapLevelViewModel {
      [CHANGED]
      +IsShown bool
      +IsBusy bool
      +Close()
      #ReloadAsync(idChange) Task
      +StartLinking(box, point)
      +FinishLinkingOn(box) Task
      -isOutOfDate bool
      -pendingIdChanges
      -reloadNumber int
    }
    class ComponentLevelViewModel {
      [CHANGED] ReloadAsync: CodeMapFor via Task.Run
    }
    class CodeLevelViewModel {
      [CHANGED] ReloadAsync: CodeMapFor via Task.Run
    }
    class SystemLevelViewModel {
      [CHANGED] ReloadAsync (cheap, stays on UI thread)
    }
    class WorldLevelViewModel {
      [CHANGED] ReloadAsync (cheap, stays on UI thread)
    }
    class LinkingViewModel {
      [CHANGED]
      +Targets LinkTargetsDto?
      +TargetsReady Task
      +VerdictFor(box) null while pending
    }
  }
  namespace Core_Api {
    class IOpenSystem {
      <<interface>>
      CodeMapFor(request) CodeMapDto  [doc: any thread]
      LinkTargetsFor(source, point) LinkTargetsDto  [doc: any thread]
      Changed
    }
  }
  namespace Core {
    class OpenSystemApi {
      [CHANGED] -snapshot ReadSnapshot, swapped on Changed
    }
    class ReadSnapshot {
      [NEW]
      +Shown SoftwareSystem
      +Planned PlannedSystem?
      +MarkedNew
      +Index Lazy~CodeIndex~
      +Spots Lazy~CodeSpotFinder~
    }
    class SoftwareSystem {
      [NEW] Snapshot() copy with plans
      [CHANGED] PlannedCodeLinkTargetsFor: hash set of existing links
    }
    class Integration {
      [NEW] Identity (IsFromCode = false)
      [CHANGED] IsSameLinkAs uses Identity
    }
    class CodeIndex {
      [CHANGED] LinksTouching from links-by-owner lookup
      [CHANGED] AncestorsOf remembered
    }
    class CodeMapBuilder {
      [CHANGED] DeepestShownBoxOf remembered per build
    }
    class PlannedSystem {
      [CHANGED] StatusOf remembered per item
    }
  }

  SystemMapView --> SystemMapViewModel
  MapCanvas --> MapLevelViewModel
  SystemMapViewModel --> MapActivity
  MapActivity --> IBackgroundRunner
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel --> MapActivity
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel --> LinkingViewModel
  MapLevelViewModel --> IOpenSystem
  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> ReadSnapshot
  ReadSnapshot --> SoftwareSystem
  ReadSnapshot --> PlannedSystem
  ReadSnapshot --> CodeIndex
  OpenSystemApi --> CodeMapBuilder
  CodeMapBuilder --> CodeIndex
  CodeMapBuilder --> PlannedSystem
  SoftwareSystem --> Integration
```

Domain concepts: **Plan / Plan Change** → `PlannedSystem`. **Member, Type, Build Unit, External
Package** → `SoftwareSystem`'s code ends and `CodeIndex`. **Integration, Integration Pattern,
Source Integration Point** → `Integration`, `SoftwareSystem.PlannedCodeLinkTargetsFor`.
**Component** → `ComponentLevelViewModel`, `CodeMapBuilder`'s component level.
