# Class diagram: VizArchitect.App.Desktop and the Core changes it needs

## App

```mermaid
classDiagram
  direction TB

  namespace Views {
    class SystemMapView {
      LineMenu ← Level.LineMenuItems [NEW]
    }
  }

  namespace Map {
    class MapCanvas {
      LineMenu [NEW]
      hovered box, icons, tooltip [NEW]
      linking gesture → Level [NEW]
      draws lines, arrow, target / not-allowed looks [NEW]
      Escape, right-click, LostFocus, Deactivated → CancelLinking [NEW]
      click line → Level.SelectedLine [NEW]
    }
    class LinkGeometry {
      [NEW] static
      IconSpots(box, count)
      LineEnds(from, to)
      ArrowHead(end)
      IsNearLine(point, line)
      LabelSpot(line)
    }
    class LinkGesture {
      [NEW]
      Press(onIcon | onBox | onEmpty)
      Move(distance)
      Release()
      Mode: Drag | Click
      → None | Activate | Pan
    }
    class IntegrationIcons {
      [NEW] static
      Draw(context, IntegrationIcon, rect)
    }
  }

  namespace ViewModels {
    class MapLevelViewModel {
      Lines: MapLineViewModel [NEW]
      SelectedLine [NEW] clears SelectedBox
      SelectedBox [CHANGED] clears SelectedLine
      LineMenuItems [NEW]
      Linking: LinkingViewModel? [NEW]
      SourcePointsOf(box) [NEW] virtual, empty
      StartLinking(box, sourcePointId) [NEW] virtual
      FinishLinkingOn(box) [NEW] virtual
      FinishLinkingInEmptySpace() [NEW] virtual
      CancelLinking() [NEW]
      Reload() [CHANGED] also cancels linking
    }
    class ComponentLevelViewModel {
      Reload() [CHANGED] lines from Current.Integrations
      SourcePointsOf(box) [NEW] IOpenSystem.SourcePointsOn(BuildUnit)
      StartLinking / FinishLinkingOn / FinishLinkingInEmptySpace [NEW]
      RemoveSelected [CHANGED] line: no question; build unit: lists links by pattern
      RemoveIntegrationCommand [NEW]
    }
    class LinkingViewModel {
      [NEW]
      Source: MapBoxViewModel
      SourcePoint: SourcePointDto
      Targets: LinkTargetsDto
      VerdictFor(box) LinkTargetDto?
    }
    class MapLineViewModel {
      [NEW]
      Link: IntegrationRef
      SourceKey, TargetKey
      Label (pattern name)
      Key
    }
    class BuildUnitDialogViewModel {
      AddedId [NEW] set by Accept on add
    }
  }

  namespace Text {
    class DialogText {
      RemoveBuildUnitWithLinksQuestionFormat [NEW]
      LinkCountLineFormat [NEW]
    }
    class MapText {
      RemoveIntegration [NEW]
    }
  }

  namespace CoreApi {
    class IOpenSystem {
      SourcePointsOn(ItemKind) [NEW]
      LinkTargetsFor(componentId, buildUnitId, sourcePointId) [NEW]
      AddIntegration(IntegrationRef) [NEW]
      RemoveIntegration(IntegrationRef) [NEW]
    }
    class SystemDto {
      Integrations: IntegrationDto [NEW]
    }
    class IntegrationDto {
      [NEW]
      Link: IntegrationRef
      PatternName
    }
    class IntegrationRef {
      [NEW] record struct
      Source/Target component, build unit, point
      PatternId
    }
    class SourcePointDto {
      [NEW] Id, Name, Icon
    }
    class LinkTargetsDto {
      [NEW]
      Pairs: LinkPairDto
      Targets: build unit ID → LinkTargetDto
    }
    class LinkPairDto {
      [NEW] PatternId, PatternName,
      TargetPointId, TargetPointName, TargetPointIcon
    }
    class LinkTargetDto {
      [NEW] Pair?, RefusedReason?
    }
  }

  namespace DomainCommon {
    class ItemKind {
      [MOVED] from Core.Api
      Component, BuildUnit
    }
    class IntegrationIcon {
      [NEW] Package
    }
  }

  SystemMapView --> MapCanvas
  MapCanvas --> MapLevelViewModel
  MapCanvas --> LinkGeometry
  MapCanvas --> LinkGesture
  MapCanvas --> IntegrationIcons
  ComponentLevelViewModel --|> MapLevelViewModel
  MapLevelViewModel --> LinkingViewModel
  MapLevelViewModel --> MapLineViewModel
  ComponentLevelViewModel --> IOpenSystem
  ComponentLevelViewModel --> BuildUnitDialogViewModel
  LinkingViewModel --> LinkTargetsDto
  IOpenSystem ..> SystemDto
  SystemDto --> IntegrationDto
  IntegrationDto --> IntegrationRef
  LinkTargetsDto --> LinkPairDto
  LinkTargetsDto --> LinkTargetDto
```

## Core

```mermaid
classDiagram
  direction TB

  namespace ApiAdapters {
    class OpenSystemApi {
      SourcePointsOn() [NEW]
      LinkTargetsFor() [NEW]
      AddIntegration() [NEW] → AddIntegrationChange
      RemoveIntegration() [NEW] → RemoveIntegrationChange
    }
    class SystemMapper {
      ToDto(system) [CHANGED] + Integrations, pattern names
      ToDto(LinkTargets) [NEW]
      ToDomain(IntegrationRef) [NEW]
    }
  }

  namespace Editing_Changes {
    class AddIntegrationChange {
      [NEW] writes source build unit file
    }
    class RemoveIntegrationChange {
      [NEW] writes source build unit file
    }
    class RemoveBuildUnitChange {
      [CHANGED] also writes sources that linked to it
    }
    class EditBuildUnitChange {
      [CHANGED] ID change: also writes sources that linked to it
    }
    class RemoveComponentChange {
      [CHANGED] also writes outside sources that linked in
    }
    class EditComponentChange {
      [CHANGED] ID change: also writes outside sources that linked in
    }
  }

  namespace Systems {
    class SoftwareSystem {
      Integrations [NEW]
      AddIntegration(Integration) [NEW]
      RemoveIntegration(Integration) [NEW]
      LinkTargetsFor(BuildUnitRef, sourcePointId) LinkTargets [NEW]
      SourcesLinkingTo(BuildUnitRef) [NEW]
      RemoveBuildUnit / RemoveComponent [CHANGED] drop links
      EditBuildUnit / EditComponent [CHANGED] re-point links
      Restore(..., integrations) [CHANGED]
    }
    class Integration {
      [NEW]
      Source: BuildUnitRef
      SourcePointId
      Target: BuildUnitRef
      TargetPointId
      PatternId
    }
    class BuildUnitRef {
      [NEW] ComponentId, BuildUnitId
    }
    class LinkTargets {
      [NEW] Pairs, Verdicts per build unit
    }
  }

  namespace Systems_Integrations {
    class IntegrationCatalog {
      [NEW]
      BuiltIn
      SourcePointsOn(ItemKind)
      SourcePoint(id) / TargetPoint(id) / Pattern(id)
      PairsFrom(sourcePointId)
    }
    class SourceIntegrationPoint {
      [NEW] Id, Name, Icon, ItemKinds, IsAutomatic, DoesBlockLoops
    }
    class TargetIntegrationPoint {
      [NEW] Id, Name, Icon, ItemKinds, IsAutomatic
    }
    class IntegrationPattern {
      [NEW] Id, Name, Pairs, DoesBlockLoops
    }
    class IntegrationPair {
      [NEW] SourcePointId, TargetPointId
    }
  }

  namespace Storage {
    class JsonSystemFolderStore {
      FormatVersion = 3 [CHANGED]
      reads / writes build units' integrations [CHANGED]
    }
    class BuildUnitFileDocument {
      Integrations? [NEW]
    }
    class IntegrationFileDocument {
      [NEW] SourcePoint, TargetComponentId,
      TargetBuildUnitId, TargetPoint, Pattern
    }
  }

  OpenSystemApi --> SystemMapper
  OpenSystemApi --> AddIntegrationChange
  OpenSystemApi --> RemoveIntegrationChange
  AddIntegrationChange --> SoftwareSystem
  RemoveIntegrationChange --> SoftwareSystem
  SoftwareSystem "1" *-- "*" Integration
  Integration --> BuildUnitRef
  SoftwareSystem --> IntegrationCatalog
  SoftwareSystem ..> LinkTargets
  IntegrationCatalog --> SourceIntegrationPoint
  IntegrationCatalog --> TargetIntegrationPoint
  IntegrationCatalog --> IntegrationPattern
  IntegrationPattern --> IntegrationPair
  JsonSystemFolderStore --> BuildUnitFileDocument
  BuildUnitFileDocument --> IntegrationFileDocument
  JsonSystemFolderStore --> SoftwareSystem
```

Not drawn: `OpenSystem` (unchanged; every link change goes through `Apply`), `IntegrationIcon` and
`ItemKind` (Domain.Common, shown in the App diagram).
