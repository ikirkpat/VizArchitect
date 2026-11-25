# Class diagram: VizArchitect.App.Desktop and its modules

## Core.Api and Domain.Common

```mermaid
classDiagram
  direction TB

  namespace DomainCommon {
    class ItemId {
      [MOVED from Core.Systems]
      Value
      Parse(text)
    }
    class CodePath {
      [MOVED from Core.Systems]
      Value
      Parse(relativePath)
    }
    class CodeLocationSource {
      <<enum>> [MOVED from Core.Settings]
      Machine, Shared
    }
    class DomainRuleException {
      [MOVED from Core.Systems]
    }
    class SystemFolderException {
      [MOVED from Core.Storage]
    }
  }

  namespace CoreApi {
    class ISystemSessions {
      <<interface>> [NEW]
      CheckFolder(folderPath) FolderCheckDto
      CreateNew(idText, name, description) IOpenSystem
      Open(folderPath) Task~IOpenSystem~
    }
    class IOpenSystem {
      <<interface>> [NEW]
      Current: SystemDto
      FolderPath: string?
      HasUnsavedChanges: bool
      CodeLocation: string?
      CodeLocations: CodeLocationsDto
      CodePathFor(text) CodePath
      EditSystemDetails(id, name, description)
      AddComponent(id, name, description)
      EditComponent(currentId, id, name, description)
      RemoveComponent(id)
      AddBuildUnit(componentId, id, name, description, codePath)
      EditBuildUnit(componentId, currentId, id, name, description, codePath)
      RemoveBuildUnit(componentId, id)
      Save(folderPath) Task
      SetMachineCodeLocation(path) Task
      SetSharedCodeLocation(path) Task
      PickCodeLocationSource(source) Task
      Changed: EventHandler~OpenSystemChangedEventArgs~
    }
    class SystemDto {
      <<record>> [NEW]
      Id: ItemId
      Name, Description
      SharedCodeLocation: string?
      LastRefreshedAt: DateTimeOffset?
      Components: IReadOnlyList~ComponentDto~
    }
    class ComponentDto {
      <<record>> [NEW]
      Id: ItemId
      Name, Description
      BuildUnits: IReadOnlyList~BuildUnitDto~
    }
    class BuildUnitDto {
      <<record>> [NEW]
      Id: ItemId
      Name, Description
      CodePath: CodePath?
      ComponentId: ItemId
    }
    class CodeLocationsDto {
      <<record>> [NEW]
      MachinePath: string?
      SharedPath: string?
      PickedSource: CodeLocationSource?
      CannotShareReason: string?
    }
    class FolderCheckDto {
      <<record struct>> [NEW]
      IsUsable: bool
      Reason: string?
    }
    class ItemIdChange {
      <<record struct>> [NEW]
      Kind: ItemKind
      ComponentId: ItemId?
      PreviousId: ItemId
      Id: ItemId
    }
    class ItemKind {
      <<enum>> [NEW]
      Component, BuildUnit
    }
    class OpenSystemChangedEventArgs {
      [NEW]
      IdChange: ItemIdChange?
    }
  }

  ISystemSessions --> IOpenSystem
  ISystemSessions --> FolderCheckDto
  IOpenSystem --> SystemDto
  IOpenSystem --> CodeLocationsDto
  IOpenSystem --> OpenSystemChangedEventArgs
  OpenSystemChangedEventArgs --> ItemIdChange
  ItemIdChange --> ItemKind
  SystemDto --> ComponentDto
  ComponentDto --> BuildUnitDto
  BuildUnitDto --> CodePath
  SystemDto --> ItemId
  CodeLocationsDto --> CodeLocationSource
```

`IOpenSystem`'s write methods throw `DomainRuleException` when a rule breaks; `Open` throws
`SystemFolderException`; `Save` and the code location methods let `IOException` and
`UnauthorizedAccessException` through, as today.

## Core (adapters and registration)

```mermaid
classDiagram
  direction TB
  class ServiceCollectionExtensions {
    [NEW] static
    AddVizArchitectCore(services, configure)
  }
  class VizArchitectCoreOptions {
    [NEW]
    CodeLocationSettingsFilePath: string
  }
  class SystemSessionsApi {
    [NEW] ISystemSessions
    -sessions: SystemSessions
  }
  class OpenSystemApi {
    [NEW] IOpenSystem
    -openSystem: OpenSystem
    write methods build change classes → Apply
    OnCoreChanged → ItemIdChange
  }
  class SystemMapper {
    [NEW] static
    ToDto(SoftwareSystem) SystemDto
    ToDto(MachineCodeLocation, shared, canShare) CodeLocationsDto
    IdChangeOf(ISystemChange) ItemIdChange?
  }
  class SystemSessions
  class OpenSystem
  class ISystemFolderStore {
    <<interface>>
  }
  class ICodeLocationSettings {
    <<interface>>
  }
  ServiceCollectionExtensions --> VizArchitectCoreOptions
  ServiceCollectionExtensions ..> SystemSessionsApi : registers ISystemSessions
  ServiceCollectionExtensions ..> ISystemFolderStore : registers JsonSystemFolderStore
  ServiceCollectionExtensions ..> ICodeLocationSettings : registers JsonCodeLocationSettings
  SystemSessionsApi --> SystemSessions
  SystemSessionsApi ..> OpenSystemApi : creates
  OpenSystemApi --> OpenSystem
  OpenSystemApi --> SystemMapper
  SystemSessions --> ISystemFolderStore
  SystemSessions --> ICodeLocationSettings
```

Everything else in Core (`Systems/`, `Editing/`, `Storage/`, `Settings/`) is unchanged apart from
`using VizArchitect.Domain.Common;` for the moved types.

## App

```mermaid
classDiagram
  direction TB
  class App {
    CreateMainWindow() [CHANGED]
    ServiceCollection + AddVizArchitectCore
    GetRequiredService~ISystemSessions~
  }
  class MainWindowViewModel {
    -sessions: ISystemSessions [CHANGED]
    SaveOpenSystem() [CHANGED] IOpenSystem
  }
  class NewSystemDialogViewModel {
    CreatedSystem: IOpenSystem? [CHANGED]
  }
  class UnsavedWorkGuard {
    ConfirmLeave(IOpenSystem?) [CHANGED]
  }
  class SystemMapViewModel {
    OpenSystem: IOpenSystem [CHANGED]
    FollowComponentIdChange(ItemIdChange?) [CHANGED]
  }
  class MapLevelViewModel {
    OpenSystem: IOpenSystem [CHANGED]
    Reload(ItemIdChange?) [CHANGED]
  }
  class SystemLevelViewModel {
    reads Current.Components [CHANGED]
    calls Add/Edit/RemoveComponent [CHANGED]
  }
  class ComponentLevelViewModel {
    reads ComponentDto.BuildUnits [CHANGED]
    calls Add/Edit/RemoveBuildUnit [CHANGED]
  }
  class DialogViewModels {
    ComponentDialog, RenameComponent, SystemDetails,
    BuildUnitDialog, RenameBuildUnit, CodePathDialog,
    CodeLocationDialog, CodePathField [CHANGED]
    take IOpenSystem and DTOs
  }
  class IOpenSystem {
    <<interface>>
  }
  class ISystemSessions {
    <<interface>>
  }
  App --> MainWindowViewModel
  MainWindowViewModel --> ISystemSessions
  MainWindowViewModel --> UnsavedWorkGuard
  MainWindowViewModel --> SystemMapViewModel
  SystemMapViewModel --> IOpenSystem
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel --> IOpenSystem
  DialogViewModels --> IOpenSystem
```

## App test doubles

```mermaid
classDiagram
  class FakeSystemSessions {
    [NEW] ISystemSessions
    AnswerFolderCheck(FolderCheckDto)
    AnswerOpen(FakeOpenSystem)
    FailOpenWith(Exception)
    Created: FakeOpenSystem[]
  }
  class FakeOpenSystem {
    [NEW] IOpenSystem
    Current: SystemDto (edited in memory, no rules)
    Calls: string[]
    FailNextWith(message)
    FailSaveWith(Exception)
    SavedTo: string?
    SetCodeLocations(CodeLocationsDto)
  }
  FakeSystemSessions --> FakeOpenSystem
```

`ScriptedDialogService` is unchanged. Core's `FakeSystemFolderStore` and `FakeCodeLocationSettings`
stay in `VizArchitect.Core.Tests`, used by Core's own tests only.

No entity relationship diagram: nothing here touches a database. No API contract file: the app has
no HTTP API; the C# contract is in the diagram above and in
[D1's write-up](../decisions/api-shape/method-per-action.md).
