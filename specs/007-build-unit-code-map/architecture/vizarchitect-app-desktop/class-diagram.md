# Class diagram: VizArchitect.App.Desktop and the modules it's built on

## App

```mermaid
classDiagram
  direction TB

  namespace Map {
    class MapCanvas {
      OtherOwnedBoxFill [NEW] #CFDDF0
      fill by box.Ownership [CHANGED]
      draws nested children [NEW]
      draws «KindLabel», shape, +/− toggle, badges [NEW]
      draws self-loop and warning-marked lines [NEW]
    }
    class NestedBoxLayout {
      [NEW] lays out expanded boxes inside out
      Layout(boxes, edges) positions
    }
    class BoxLayout { unchanged, used per container }
    class BoxPlacements { keys children by full key [CHANGED] }
    class IntegrationIcons { DrawCall, DrawInherits, DrawImplements [NEW] }
    class LinkGeometry { SelfLoop(box) [NEW] }
  }

  namespace ViewModels {
    class SystemMapViewModel {
      codeLevels: scope → CodeLevelViewModel [NEW]
      OpenCode(scope) [NEW]
      Breadcrumbs [CHANGED] … › build unit › node path
      IsGenerating [NEW]
      ShowsPlatformLibraries [NEW] screen state
      GenerateCode(refs) Task [NEW] runs, then shows problems
      RefreshAllCodeCommand [NEW]
    }
    class MapLevelViewModel {
      ExpandCommand / CollapseCommand [NEW] virtual
      expanded: set of box keys [NEW]
    }
    class CodeLevelViewModel {
      [NEW] Depth 3+
      Scope: CodeScopeRef
      boxes + lines from CodeMapFor
      OpenBox: drill (same unit or other unit)
      Expand / Collapse (menu, toggle, Ctrl+E)
      Generate / Refresh on build unit boxes
      line menu: Refresh other build unit
      no add / rename / remove; no linking
    }
    class ComponentLevelViewModel {
      OpenBox: build unit → code level [CHANGED]
      box menu + Open, Generate/Refresh code, Expand [CHANGED]
      packages + code lines from CodeMapFor [NEW]
      confirm generate after add / code path set [NEW]
    }
    class MapBoxViewModel {
      Key: string [CHANGED] item ID or node key
      Ownership [CHANGED] was IsExternal
      KindLabel, Shape [NEW]
      CanExpand, IsExpanded, Children [NEW]
      StatusText, IsCodeNotFound, IsMarkedNew [NEW]
      Node: CodeBoxRef? [NEW]
    }
    class MapLineViewModel {
      Link: IntegrationRef? [CHANGED] null when rolled up
      Count [NEW]
      Mismatch: MismatchDto? [NEW]
    }
    class BoxOwnership {
      [NEW] enum Owned, OtherOwned, External
    }
    class BoxShape {
      [NEW] enum Item, Type, Member
    }
    class BuildUnitDialogViewModel {
      LanguageAdapters, SelectedAdapter [NEW]
    }
    class MainWindowViewModel {
      GroupByFolderCommand [NEW] View menu, checked = folder
      ShowPlatformLibrariesCommand [NEW] View menu
      RefreshAllCodeCommand [NEW] Edit menu
      disabled while IsGenerating [CHANGED]
    }
  }

  namespace Views {
    class SystemMapView {
      Refresh all code button [NEW]
      mismatch bar for selected line + Refresh [NEW]
      busy overlay while generating [NEW]
      Ctrl+E binding [NEW]
    }
    class MainWindow {
      View: Group Code by Folder, Show Platform Libraries [NEW]
      Edit: Refresh All Code (Ctrl+R) [NEW]
    }
    class BuildUnitDialog { language adapter picker [NEW] }
  }

  namespace Text {
    class MapText { code menu items, badges, mismatch, hints [NEW] }
    class WindowText { new menu items [NEW] }
    class DialogText { adapter label, confirm generate, problems [NEW] }
  }

  SystemMapViewModel --> CodeLevelViewModel
  SystemMapViewModel --> ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> MapLineViewModel
  MapBoxViewModel --> BoxOwnership
  MapBoxViewModel --> BoxShape
  MapCanvas --> NestedBoxLayout
  NestedBoxLayout --> BoxLayout
  MapCanvas --> BoxPlacements
  MapCanvas --> IntegrationIcons
  MapCanvas --> LinkGeometry
  SystemMapView --> SystemMapViewModel
  MainWindow --> MainWindowViewModel
  BuildUnitDialog --> BuildUnitDialogViewModel
```

## Core.Api and Domain.Common

```mermaid
classDiagram
  direction TB

  class IOpenSystem {
    <<interface>>
    [CHANGED] see api-contract.md
    GenerateCode(buildUnits) Task [NEW]
    RefreshAllCode() Task [NEW]
    IsGenerating [NEW]
    CodeMapFor(request) CodeMapDto [NEW]
    SetCodeGrouping(grouping) [NEW]
    LanguageAdapters [NEW]
  }
  class SystemDto { + CodeGrouping, + ExternalPackages [CHANGED] }
  class BuildUnitDto { + LanguageAdapterId, LastGeneratedAt, CodeProblem, IsMarkedNew, HasCode [CHANGED] }
  class ExternalPackageDto { [NEW] Key, Name, Version, IsPlatform }
  class LanguageAdapterDto { [NEW] Id, Name }
  class CodeMapRequest { [NEW] Scope, Expanded, ShowsPlatformLibraries }
  class CodeScopeRef { [NEW] component | build unit | node }
  class CodeBoxRef { [NEW] Owner + Key? }
  class CodeMapDto { [NEW] Boxes, Lines, Path }
  class CodeBoxDto { [NEW] Ref, Name, KindLabel, Kind, Ownership, CanExpand, IsAtEdge, Children, status }
  class CodeLineDto { [NEW] From, To, PatternName, Count, Mismatch? }
  class MismatchDto { [NEW] BuildUnit, BuildUnitName, LastGeneratedAt? }
  class CodeCrumbDto { [NEW] Name, Scope }
  class LinkEndRef { + ForCode(owner, key) [CHANGED] }

  class CodeKey { [NEW] Parse(text): non-empty opaque string }
  class CodeGrouping { [NEW] Namespace, Folder }
  class CodeNodeKind { [NEW] Namespace, Folder, File, Type, Member }
  class CodeOwnership { [NEW] Viewed, OtherOwned, External }
  class ItemKind { + Type, + Member [CHANGED] }
  class IntegrationIcon { + Call, + Inherits, + Implements [CHANGED] }

  IOpenSystem --> SystemDto
  IOpenSystem --> CodeMapDto
  IOpenSystem --> LanguageAdapterDto
  SystemDto --> BuildUnitDto
  SystemDto --> ExternalPackageDto
  CodeMapRequest --> CodeScopeRef
  CodeMapDto --> CodeBoxDto
  CodeMapDto --> CodeLineDto
  CodeMapDto --> CodeCrumbDto
  CodeBoxDto --> CodeBoxRef
  CodeBoxDto --> CodeNodeKind
  CodeBoxDto --> CodeOwnership
  CodeLineDto --> MismatchDto
  CodeBoxRef --> CodeKey
```

## Core

```mermaid
classDiagram
  direction TB

  namespace Systems {
    class SoftwareSystem {
      CodeGrouping [NEW]
      ExternalPackages [NEW]
      SetCodeGrouping(grouping) [NEW]
      SetBuildUnitCode(componentId, id, code) [NEW] code link rules
      SetBuildUnitCodeProblem(componentId, id, problem) [NEW]
      SetExternalPackages(packages) [NEW]
      ReplaceCodeSourceReferences(from, links) [NEW]
      AllLinks() [NEW] hand-made + code
      BuildUnitWithCodePath(codePath) [NEW]
      AddIntegration [CHANGED] refuses code ends
      FromCodeOnlyReason [NEW]
      ID change / remove re-point or keep code links [CHANGED]
    }
    class BuildUnit {
      LanguageAdapterId: ItemId? [NEW]
      Code: BuildUnitCode? [NEW]
    }
    class BuildUnitCode {
      [NEW]
      LastGeneratedAt
      CodeProblem: string?
      Nodes: CodeNode[]
      Links: Integration[]
    }
    class CodeNode {
      [NEW]
      Key: CodeKey
      Kind: CodeNodeKind
      KindLabel, Name
      NamespaceParent: CodeKey?
      FolderParent: CodeKey?
    }
    class ExternalPackage {
      [NEW]
      Key name@version
      Name, Version, IsPlatform
      Nodes: CodeNode[] touched only
    }
    class Integration { IsFromCode [NEW] }
    class LinkEnd {
      ForCode(owner, key) [NEW]
      CodeOwner?, CodeKey? [NEW]
    }
    class CodeOwner {
      [NEW] ForBuildUnit(componentId, id) | ForPackage(key)
    }
    class IntegrationCatalog {
      Calls: reference → target [NEW] no loop block
      Inherits: derived → base [NEW] blocks loops
      Implements: type → interface [NEW] blocks loops
    }
  }

  namespace Generating {
    class CodeGeneration {
      [NEW]
      Run(openSystem, requested, isRefreshAll) Task
      read queue, at most once per run
      add missing build units, match by code path
    }
    class BuildUnitNaming {
      [NEW] FreeIdAndName(component, projectName)
    }
    class ReadOutcome {
      [NEW] build unit + CodeReadResult or problem
    }
  }

  namespace CodeMaps {
    class CodeMapBuilder {
      [NEW]
      Build(system, request, markedNew) CodeMap
      shown boxes, roll-up, edge boxes,
      touched nodes, mismatches, path
    }
    class CodeIndex {
      [NEW] nodes by owner+key, children by grouping, links by end
    }
  }

  namespace Editing {
    class OpenSystem {
      IsGenerating [NEW]
      MarkedNew [NEW] session only
      MarkNew(refs) [NEW]
    }
    class GenerateCodeChange {
      [NEW] added build units, outcomes, packages, generatedAt
      ApplyTo: add, set code / problem, sync source refs, packages
      writes build unit + code + package files
    }
    class SetCodeGroupingChange { [NEW] writes system.json }
    class AddBuildUnitChange { + languageAdapterId [CHANGED] }
    class EditBuildUnitChange { + languageAdapterId; renames code file [CHANGED] }
    class RemoveBuildUnitChange { deletes code file [CHANGED] }
    class EditComponentChange { renames code files [CHANGED] }
    class RemoveComponentChange { deletes code files [CHANGED] }
  }

  namespace Storage {
    class JsonSystemFolderStore {
      FormatVersion 5 [CHANGED]
      CodeFolderName, ExternalPackagesFolderName [NEW]
    }
    class ItemRef { + ForBuildUnitCode, + ForExternalPackage [CHANGED] }
    class BuildUnitCodeFileDocument { [NEW] }
    class CodeNodeFileDocument { [NEW] }
    class CodeLinkFileDocument { [NEW] }
    class ExternalPackageFileDocument { [NEW] }
    class SystemFileDocument { + CodeGrouping [CHANGED] }
    class BuildUnitFileDocument { + LanguageAdapter [CHANGED] }
    class IntegrationFileDocument { + FromCode, + target outside component [CHANGED] }
  }

  namespace ApiAdapters {
    class OpenSystemApi { new members; caches CodeIndex until Changed [CHANGED] }
    class SystemMapper { code DTOs; parent by grouping [CHANGED] }
    class ServiceCollectionExtensions { takes IEnumerable~ICodeAdapter~ [CHANGED] }
  }

  class ICodeAdapter { <<interface>> CodePort }

  SoftwareSystem --> BuildUnit
  SoftwareSystem --> ExternalPackage
  SoftwareSystem --> Integration
  BuildUnit --> BuildUnitCode
  BuildUnitCode --> CodeNode
  BuildUnitCode --> Integration
  ExternalPackage --> CodeNode
  Integration --> LinkEnd
  LinkEnd --> CodeOwner
  CodeGeneration --> ICodeAdapter
  CodeGeneration --> OpenSystem
  CodeGeneration --> BuildUnitNaming
  CodeGeneration --> GenerateCodeChange
  CodeMapBuilder --> CodeIndex
  CodeMapBuilder --> SoftwareSystem
  OpenSystem --> SoftwareSystem
  OpenSystemApi --> CodeGeneration
  OpenSystemApi --> CodeMapBuilder
  OpenSystemApi --> SystemMapper
  JsonSystemFolderStore --> BuildUnitCodeFileDocument
  JsonSystemFolderStore --> ExternalPackageFileDocument
```

## CodePort and CodePort.Net

```mermaid
classDiagram
  direction TB

  namespace VizArchitect_CodePort {
    class ICodeAdapter {
      <<interface>>
      [NEW]
      Id: ItemId
      Name: string
      Read(projectFilePath) Task~CodeReadResult~
    }
    class CodeReadResult {
      [NEW]
      Nodes: CodeNodeInfo[]
      Links: CodeLinkInfo[]
      ProjectReferences: string[] full paths
      Packages: CodePackageInfo[]
      Problem: string?
    }
    class CodeNodeInfo { [NEW] Key, Kind, KindLabel, Name, NamespaceParent?, FolderParent? }
    class CodeLinkInfo { [NEW] Kind, SourceKey, Target: CodeTargetInfo }
    class CodeTargetInfo { [NEW] Key, in: this | project path | package key }
    class CodePackageInfo { [NEW] Key, Name, Version, IsPlatform, Nodes: touched only }
    class CodeLinkKind { [NEW] Calls, Inherits, Implements }
  }

  namespace VizArchitect_CodePort_Net {
    class CSharpCodeAdapter { [NEW] Id csharp, Name "C#" }
    class ProjectLoader { [NEW] MSBuildLocator + MSBuildWorkspace }
    class SymbolReader { [NEW] public types and members, both parents }
    class CallFinder { [NEW] calls through hidden members credited to public caller }
    class InheritanceFinder { [NEW] base class, interfaces }
    class TargetResolver { [NEW] symbol → this project, other project or package }
    class CSharpKindLabels { [NEW] «class», «record», … }
    class AdapterServiceCollectionExtensions { [NEW] AddCSharpCodeAdapter() }
  }

  ICodeAdapter <|.. CSharpCodeAdapter
  ICodeAdapter --> CodeReadResult
  CodeReadResult --> CodeNodeInfo
  CodeReadResult --> CodeLinkInfo
  CodeReadResult --> CodePackageInfo
  CodeLinkInfo --> CodeTargetInfo
  CodeLinkInfo --> CodeLinkKind
  CSharpCodeAdapter --> ProjectLoader
  CSharpCodeAdapter --> SymbolReader
  CSharpCodeAdapter --> CallFinder
  CSharpCodeAdapter --> InheritanceFinder
  CallFinder --> TargetResolver
  InheritanceFinder --> TargetResolver
  SymbolReader --> CSharpKindLabels
```
