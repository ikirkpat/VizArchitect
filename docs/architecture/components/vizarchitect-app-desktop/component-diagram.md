# Component Diagram

Two views: the static component/dependency diagram first, then one concrete request traced
through every layer it touches. See [Components](components.md) for detail behind each box.

## Static View — Components & Dependencies

```mermaid
flowchart TB
    subgraph STARTUP["Startup  (Program.cs, App.axaml.cs)"]
        Composition["Composition root\nApp.CreateMainWindow builds\nstore, settings, sessions, dialogs"]
    end

    subgraph VIEWS["Views  (Views/, Map/)"]
        Windows["Windows & dialogs\nMainWindow, SystemMapView,\nItemDetailsDialog, CodeLocationDialog, RenameDialog,\nBuildUnitDialog, CodePathDialog, CodePathField,\nMessageDialog, UnsavedChangesDialog"]
        Text["UI text\nWindowText, MapText, DialogText"]
        Canvas["Map drawing\nMapCanvas, LevelScreenState, MapViewport,\nBoxPlacements, BoxLayout"]
    end

    subgraph VMS["View Models  (ViewModels/)"]
        MainVm["Main window & map\nMainWindowViewModel, SystemMapViewModel,\nMapLevelViewModel (System / Component),\nMapBoxViewModel, UnsavedWorkGuard"]
        DialogVms["Dialog view models\nRuleCheckedDialogViewModel, ItemDetailsDialogViewModel,\nNewSystem/SystemDetails/Component/\nCodeLocation/Rename (Component, BuildUnit)/\nBuildUnit/CodePath, CodePathField"]
    end

    subgraph DIALOGS["Dialog service  (Dialogs/)"]
        DialogPort["IDialogService\n+ UnsavedChoice"]
        DialogImpl["AvaloniaDialogService\nOS folder pickers, app dialogs"]
    end

    subgraph CORE["VizArchitect.Core  (src/Core/VizArchitect.Core)"]
        Sessions["Editing\nSystemSessions, OpenSystem,\nEditing/Changes/*"]
        Domain["Systems\nSoftwareSystem, Component, BuildUnit,\nCodePath, ItemId"]
        Store["Storage\nJsonSystemFolderStore, SafeFileWriter"]
        Settings["Settings\nJsonCodeLocationSettings"]
    end

    subgraph EXT["External packages"]
        Avalonia["Avalonia 12 + Fluent theme\n(external)"]
        Toolkit["CommunityToolkit.Mvvm\n(external)"]
        Msagl["MSAGL layout\n(external)"]
    end

    SystemFolder[("System folder\nsystem.json, components/*.json,\nbuild-units/*.json")]
    MachineSettings[("Machine settings\napp-data/VizArchitect/code-locations.json")]

    Composition -->|"creates"| MainVm
    Composition -->|"creates"| Windows
    Composition -->|"creates"| DialogImpl
    Composition -->|"creates"| Sessions
    Windows -->|"binds to"| MainVm
    Windows -->|"binds to"| DialogVms
    Windows --> Text
    Windows --> Canvas
    Canvas --> Msagl
    MainVm -->|"shows dialogs via"| DialogPort
    MainVm -->|"creates"| DialogVms
    DialogVms --> DialogPort
    DialogPort -.->|"implemented by"| DialogImpl
    DialogImpl -->|"opens"| Windows
    MainVm -->|"Open, Save, Apply"| Sessions
    DialogVms -->|"CreateNew, Apply"| Sessions
    MainVm -.->|"listens to OpenSystem.Changed"| Sessions
    Sessions --> Domain
    Sessions -->|"via ISystemFolderStore"| Store
    Sessions -->|"via ICodeLocationSettings"| Settings
    Store -->|"read on open, write on Save"| SystemFolder
    Settings -->|"read on open, write right away"| MachineSettings
    Windows -.-> Avalonia
    MainVm -.-> Toolkit
    DialogVms -.-> Toolkit
```

**Caveats baked into this diagram:**
- Views and view models both read the static text classes in `Text/` (`WindowText`, `MapText`, `DialogText`), and the map view model reads Core's `Systems` types directly. Those arrows are left out to keep the diagram readable.
- There is no dependency injection container. `App.CreateMainWindow` (`App.axaml.cs`) builds everything with `new`; tests build the same pieces with fakes instead.
- Nothing in the app writes files itself. Every read and write of the system folder and the settings file goes through `VizArchitect.Core`.
- The system folder isn't written until File → Save. The machine settings file is written as soon as the user sets this machine's code location.
- MSAGL only places the boxes; `MapCanvas` draws them itself. Box positions are not saved.

## Request Flow Example — Add a component from the right-click menu, then File → Save

One concrete action traced through every layer above, from a right-click on the map's empty space
to the component's JSON file in the system folder.

```mermaid
sequenceDiagram
    actor User
    participant View as SystemMapView
    participant MapVm as SystemLevelViewModel
    participant DlgSvc as AvaloniaDialogService
    participant Dlg as ItemDetailsDialog
    participant DlgVm as ComponentDialogViewModel
    participant Open as OpenSystem
    participant Sys as SoftwareSystem
    participant MainVm as MainWindowViewModel
    participant Canvas as MapCanvas
    participant Store as JsonSystemFolderStore
    participant Disk as System folder

    User->>Canvas: right-click empty space
    Canvas->>Canvas: SelectedBox = null, BoxPlacements.PlaceNextNewAt(map point), open MapMenu
    User->>View: pick Add component
    View->>MapVm: AddComponentCommand
    MapVm->>DlgVm: ComponentDialogViewModel.ForAdd(openSystem)
    MapVm->>DlgSvc: ShowDialog(dialog view model)
    DlgSvc->>Dlg: new ItemDetailsDialog(vm).ShowDialog(owner)
    User->>Dlg: type ID, name, description, then click OK
    Dlg->>DlgVm: Confirm() -> Accept()
    DlgVm->>Open: Apply(new AddComponentChange(...))
    Open->>Sys: AddComponent(id, name, description)
    alt a domain rule breaks
        Sys-->>DlgVm: throws DomainRuleException
        Note over Dlg,DlgVm: dialog stays open and shows ErrorMessage
    else rule checks pass
        Open-->>MapVm: Changed event (Change = AddComponentChange)
        MapVm->>MapVm: Reload(change)
        MapVm-->>Canvas: Boxes collection changed
        Canvas->>Canvas: BoxPlacements.Sync() once: new box at the right-click spot, others stay; redraw
        Open-->>MainVm: Changed event
        MainVm->>MainVm: Title gets "* ", Save enabled
        Dlg-->>DlgSvc: Close(true)
    end

    User->>MainVm: File → Save (SaveCommand)
    MainVm->>MainVm: SaveOpenSystem()
    Note over MainVm: never-saved system: PickFolderToSave + SystemSessions.CheckFolder first
    MainVm->>Open: Save(folder or null)
    Open->>Store: Save(system, folder, filesToWrite, filesToDelete)
    Store->>Disk: SafeFileWriter.Write components/{id}.json
    Store-->>Open: done
    Open-->>MainVm: Changed event (pending list empty)
    MainVm->>MainVm: Title loses "* ", Save disabled
```

Real files behind each hop:
- Map view, its buttons, menus and key bindings: `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`
- The System level's view model: `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs`, with `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`
- Dialog service: `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`
- Dialog window and its OK handling: `src/Apps/VizArchitect.App.Desktop/Views/ItemDetailsDialog.axaml`, `src/Apps/VizArchitect.App.Desktop/Views/RuleCheckedDialog.cs`
- Dialog view model: `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentDialogViewModel.cs`, with `Confirm()` in `src/Apps/VizArchitect.App.Desktop/ViewModels/RuleCheckedDialogViewModel.cs`
- The change: `src/Core/VizArchitect.Core/Editing/Changes/AddComponentChange.cs`
- Open system and save: `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`
- Domain rules: `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`
- Map drawing: `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`, `src/Apps/VizArchitect.App.Desktop/Map/MapViewport.cs`, `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs`, `src/Apps/VizArchitect.App.Desktop/Map/BoxLayout.cs`
- Main window, title and Save: `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`
- Folder store and safe writes: `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, `src/Core/VizArchitect.Core/Storage/SafeFileWriter.cs`

This example doesn't touch the machine settings file. Setting this machine's code location
(`SystemMapViewModel.SetCodeLocation` → `OpenSystem.SetMachineCodeLocation` →
`JsonCodeLocationSettings`) is the path that writes it, right away and without a save.
