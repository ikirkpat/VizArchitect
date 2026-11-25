# Class diagram: VizArchitect.App.Desktop and the Core changes it needs

## App

```mermaid
classDiagram
  direction TB

  namespace Map {
    class MapCanvas {
      OwnedBoxFill [CHANGED] was BoxFill, very light blue
      ExternalBoxFill [NEW] gray
      fill by box.IsExternal [CHANGED]
    }
    class IntegrationIcons {
      Draw(context, icon, rect)
      DrawArrow [NEW]
    }
  }

  namespace ViewModels {
    class SystemMapViewModel {
      worldLevel: WorldLevelViewModel [NEW]
      Level starts at systemLevel
      Breadcrumbs [CHANGED] World › system › component
      GoToWorldCommand [NEW]
    }
    class MapLevelViewModel {
      StartLinking(box, point) [CHANGED] shared
      FinishLinkingOn(box) [CHANGED] shared
      FinishLinkingInEmptySpace() [CHANGED] shared
      RemoveIntegrationCommand [MOVED] from component level
      LinkCountLines(links) [MOVED] for remove questions
      LinkEndOf(box) LinkEndRef [NEW] virtual
      AddItemForLink() ItemId? [NEW] virtual
    }
    class WorldLevelViewModel {
      [NEW] Depth 0
      boxes: open system + external systems
      lines: links between systems
      BoxMenuItems by selected box
      Add / Edit / Rename / Remove external system
      OpenBox: open system only → System level
      SourcePointsOf: System | ExternalSystem
    }
    class SystemLevelViewModel {
      Depth 1 [CHANGED]
    }
    class ComponentLevelViewModel {
      Depth 2 [CHANGED]
      LinkEndOf(box) [NEW] ForBuildUnit
      AddItemForLink() [NEW] build unit dialog
      linking + remove link [MOVED] to base
    }
    class MapBoxViewModel {
      IsExternal [NEW] default false
    }
    class MapLineViewModel {
      Link: IntegrationRef [CHANGED shape]
    }
    class LinkingViewModel {
      unchanged
    }
    class ExternalSystemDialogViewModel {
      [NEW] ItemDetailsDialogViewModel
      ForAdd / ForEdit
      AddedId
    }
    class RenameExternalSystemDialogViewModel {
      [NEW] RenameDialogViewModel
    }
  }

  namespace Text {
    class MapText {
      World, AddExternalSystem, EditExternalSystem,
      RenameExternalSystem, RemoveExternalSystem, EmptyWorldHint [NEW]
    }
    class DialogText {
      external system titles, remove question [NEW]
    }
  }

  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  SystemMapViewModel --> WorldLevelViewModel
  SystemMapViewModel --> SystemLevelViewModel
  SystemMapViewModel --> ComponentLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapLineViewModel
  MapLevelViewModel --> LinkingViewModel
  WorldLevelViewModel ..> ExternalSystemDialogViewModel
  WorldLevelViewModel ..> RenameExternalSystemDialogViewModel
  MapCanvas ..> MapBoxViewModel
  MapCanvas ..> IntegrationIcons
```

`ExternalSystemDialogViewModel` is shown in the existing `ItemDetailsDialog`, and
`RenameExternalSystemDialogViewModel` in `RenameDialog`. `AvaloniaDialogService` already maps both
base types, so no new window is needed.

## Core.Api and Domain.Common

```mermaid
classDiagram
  direction TB
  class IOpenSystem {
    Current: SystemDto
    SourcePointsOn(ItemKind)
    LinkTargetsFor(LinkEndRef, pointId) [CHANGED]
    AddIntegration(IntegrationRef)
    RemoveIntegration(IntegrationRef)
    AddExternalSystem(id, name, description) [NEW]
    EditExternalSystem(currentId, id, name, description) [NEW]
    RemoveExternalSystem(id) [NEW]
    EditSystemDetails(id, name, description)
  }
  class SystemDto {
    ExternalSystems [NEW]
    Integrations
  }
  class ExternalSystemDto {
    [NEW]
    Id, Name, Description
  }
  class IntegrationRef {
    Source: LinkEndRef [CHANGED]
    SourcePointId
    Target: LinkEndRef [CHANGED]
    TargetPointId
    PatternId
  }
  class LinkEndRef {
    [NEW]
    Kind, ComponentId?, Id
    ForBuildUnit / ForSystem / ForExternalSystem
  }
  class ItemIdChange {
    Kind may be System or ExternalSystem [CHANGED]
  }
  class ItemKind {
    Component, BuildUnit
    System [NEW]
    ExternalSystem [NEW]
  }
  class IntegrationIcon {
    Package
    Arrow [NEW]
  }
  IOpenSystem --> SystemDto
  SystemDto --> ExternalSystemDto
  SystemDto --> IntegrationRef
  IntegrationRef --> LinkEndRef
  LinkEndRef --> ItemKind
```

## Core

```mermaid
classDiagram
  direction TB
  namespace Systems {
    class SoftwareSystem {
      ExternalSystems [NEW]
      AddExternalSystem / EditExternalSystem / RemoveExternalSystem [NEW]
      EditDetails [CHANGED] checks external IDs and names, re-points system link ends
      Integrations
      AddIntegration [CHANGED] rules by end kind
      LinkTargetsFor(LinkEnd, pointId) [CHANGED]
      SourcesLinkingTo(LinkEnd) [CHANGED]
      Restore(…, externalSystems) [CHANGED]
    }
    class ExternalSystem {
      [NEW]
      Id, Name, Description, SystemId
    }
    class Integration {
      Source: LinkEnd [CHANGED]
      Target: LinkEnd [CHANGED]
    }
    class LinkEnd {
      [NEW] replaces BuildUnitRef
      Kind, ComponentId?, Id
    }
    class IntegrationCatalog {
      + system-dependency, system-dependency-target [NEW]
      + calls-out-to [NEW]
    }
  }
  namespace Editing {
    class AddExternalSystemChange { [NEW] }
    class EditExternalSystemChange { [NEW] }
    class RemoveExternalSystemChange { [NEW] }
    class EditSystemDetailsChange { [CHANGED] writes external system files on ID change }
    class LinkFiles { Of(LinkEnd…) [CHANGED] }
  }
  namespace Storage {
    class ItemRef { ForExternalSystem [NEW] }
    class ExternalSystemFileDocument { [NEW] Id, Name, Description, SystemId, Integrations }
    class SystemFileDocument { Integrations [NEW] }
    class SystemLinkFileDocument { [NEW] SourcePoint, TargetSystem, TargetPoint, Pattern }
    class ISystemFolderStore { unchanged }
  }
  SoftwareSystem "1" *-- "*" ExternalSystem
  SoftwareSystem "1" *-- "*" Integration
  Integration --> LinkEnd
  ISystemFolderStore ..> ExternalSystemFileDocument
  ISystemFolderStore ..> SystemFileDocument
```
