# Class diagram: VizArchitect.App.Desktop and VizArchitect.Core

All classes are [NEW]. One diagram for every action. Ports are shown; their JSON implementations
(`JsonSystemFolderStore`, `JsonCodeLocationSettings`) and the Avalonia dialog service are not.

No ER diagram: nothing here uses a database. The files on disk are described at the end.

```mermaid
classDiagram
  direction TB

  namespace Core_Systems {
    class SoftwareSystem {
      Id: ItemId
      Name: string
      Description: string?
      SharedCodeLocation: string?
      LastRefreshedAt: DateTimeOffset?
      Components: IReadOnlyList~Component~
      EditDetails(id, name, description)
      SetSharedCodeLocation(relativePath?)
      AddComponent(id, name, description)
      EditComponent(currentId, id, name, description)
      RemoveComponent(id)
    }
    class Component {
      Id: ItemId
      Name: string
      Description: string?
      SystemId: ItemId
    }
    class ItemId {
      <<value>>
      Value: string
      Parse(text) ItemId
    }
    class ItemName {
      <<static>>
      IsSame(a, b) bool
      RequireValid(name)
    }
    class DomainRuleException
  }

  namespace Core_Editing {
    class OpenSystem {
      System: SoftwareSystem
      FolderPath: string?
      PendingChanges: IReadOnlyList~ISystemChange~
      HasUnsavedChanges: bool
      CodeLocation: string?
      Changed: event
      Apply(change)
      SetMachineCodeLocation(path) Task
      PickCodeLocationSource(source) Task
      Save(folderPath?) Task
    }
    class SystemSessions {
      CreateNew(id, name, description) OpenSystem
      Open(folderPath) Task~OpenSystem~
    }
    class ISystemChange {
      <<interface>>
      FilesToWrite: IReadOnlyList~ItemRef~
      FilesToDelete: IReadOnlyList~ItemRef~
      ApplyTo(system)
    }
    class CreateSystemChange
    class EditSystemDetailsChange
    class SetSharedCodeLocationChange
    class AddComponentChange
    class EditComponentChange
    class RemoveComponentChange
  }

  namespace Core_Storage {
    class ISystemFolderStore {
      <<interface>>
      CheckFolder(path) FolderCheck
      Load(path) Task~LoadedSystem~
      Save(system, path, filesToWrite, filesToDelete) Task
    }
    class FolderCheck {
      IsUsable: bool
      Reason: string?
    }
  }

  namespace Core_Settings {
    class ICodeLocationSettings {
      <<interface>>
      Get(systemFolderPath) MachineCodeLocation?
      SetPath(systemFolderPath, absolutePath) Task
      SetPickedSource(systemFolderPath, source) Task
    }
    class CodeLocationSource {
      <<enum>>
      Machine
      Shared
    }
  }

  namespace App_ViewModels {
    class MainWindowViewModel {
      Title: string
      Map: SystemMapViewModel?
      NewSystemCommand
      OpenSystemCommand
      SaveCommand
      ExitCommand
      ConfirmClose() Task~bool~
    }
    class UnsavedWorkGuard {
      ConfirmLeave(openSystem) Task~bool~
    }
    class SystemMapViewModel {
      Boxes: list of ComponentBoxViewModel
      StatusText: string
      AddComponentCommand
      EditComponentCommand
      RemoveComponentCommand
      EditSystemDetailsCommand
      SetCodeLocationCommand
    }
    class NewSystemDialogViewModel
    class SystemDetailsDialogViewModel
    class ComponentDialogViewModel
    class CodeLocationDialogViewModel
    class IDialogService {
      <<interface>>
      PickFolderToSave() Task~string?~
      PickFolderToOpen() Task~string?~
      PickCodeFolder() Task~string?~
      AskUnsaved() Task~UnsavedChoice~
      ShowError(message) Task
      ShowDialog(viewModel) Task~bool~
    }
  }

  namespace App_Map {
    class MapCanvas
    class BoxLayout {
      Layout(boxes) positions
    }
  }

  SoftwareSystem "1" *-- "many" Component
  SoftwareSystem ..> ItemName
  SoftwareSystem ..> ItemId
  SoftwareSystem ..> DomainRuleException

  OpenSystem --> SoftwareSystem
  OpenSystem --> ISystemChange
  OpenSystem --> ISystemFolderStore
  OpenSystem --> ICodeLocationSettings
  SystemSessions ..> OpenSystem
  SystemSessions --> ISystemFolderStore
  ISystemChange <|.. CreateSystemChange
  ISystemChange <|.. EditSystemDetailsChange
  ISystemChange <|.. SetSharedCodeLocationChange
  ISystemChange <|.. AddComponentChange
  ISystemChange <|.. EditComponentChange
  ISystemChange <|.. RemoveComponentChange
  ISystemFolderStore ..> FolderCheck
  ICodeLocationSettings ..> CodeLocationSource

  MainWindowViewModel --> SystemSessions
  MainWindowViewModel --> UnsavedWorkGuard
  MainWindowViewModel --> SystemMapViewModel
  MainWindowViewModel --> IDialogService
  UnsavedWorkGuard --> IDialogService
  SystemMapViewModel --> OpenSystem
  SystemMapViewModel --> IDialogService
  SystemMapViewModel ..> ComponentDialogViewModel
  SystemMapViewModel ..> SystemDetailsDialogViewModel
  SystemMapViewModel ..> CodeLocationDialogViewModel
  MainWindowViewModel ..> NewSystemDialogViewModel
  MapCanvas --> SystemMapViewModel
  MapCanvas --> BoxLayout
```

## Notes

- **Domain names in code.** The domain's "System" is `SoftwareSystem` in code, because `System` is
  .NET's own root namespace. "Actual State" is the system's `Components` plus `LastRefreshedAt`;
  it gets its own class when build units arrive. "Unsaved Changes" is `OpenSystem.PendingChanges`.
- **Rules live in `SoftwareSystem`.** An ID and a name are required. `ItemId.Parse` only accepts
  `a-z`, `0-9` and `-`, starting with a letter. Component IDs are unique within the system, and
  component names are unique ignoring capital letters (`ItemName.IsSame`). A broken rule throws `DomainRuleException`, which the view
  model shows to the user. `OpenSystem.Apply` applies a change to the system first and only adds it
  to the list if no rule broke.
- **Pending changes (D3).** Each change applies itself and says which item files to write and which
  to delete: a component ID change deletes `<old-id>.json` and writes `<new-id>.json`; a system ID
  change writes `system.json` and every component file (each records its owner's ID). `Save`
  gathers these across the list, drops deletes of files that are written again, passes them to the
  store, and then empties the list.
- **Code location (D4).** `OpenSystem.CodeLocation` is the one in use: the machine's path or the
  shared relative path resolved against the folder, whichever is picked (or whichever exists). The
  machine settings are keyed by the system folder's path (D4). For a never-saved system, a machine
  path waits in `OpenSystem` until the first save gives it a folder and an entry in the settings
  file.
- **Map.** `MapCanvas` is our own Skia-drawn control (design note D5). `BoxLayout` places component
  boxes with MSAGL. There are no lines yet: components have no dependencies until build units exist.

## Files on disk

| File | Fields |
|---|---|
| `<folder>/system.json` | `formatVersion`, `id`, `name`, `description`, `codeLocation` (relative, optional), `lastRefreshedAt` (empty until first refresh) |
| `<folder>/components/<component-id>.json` | `id`, `name`, `description`, `systemId` |
| `<app-data>/VizArchitect/code-locations.json` | per system folder path: `path` (absolute, optional), `pickedSource` (`machine` or `shared`, optional) |
