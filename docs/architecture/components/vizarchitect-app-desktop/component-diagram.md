# Component Diagram

Two views: the static component/dependency diagram first, then one concrete request traced
through every layer it touches. See [Components](components.md) for detail behind each box.

## Static View — Components & Dependencies

```mermaid
flowchart TB
    subgraph STARTUP["Startup  (Program.cs, App.axaml.cs)"]
        Composition["Composition root\nApp.CreateMainWindow builds\nstore, settings, sessions, dialogs, toasts,\nthe app session and the primary window"]
    end

    subgraph VIEWS["Views  (Views/, Map/)"]
        Windows["Windows & dialogs\nMainWindow, SystemMapView,\nItemDetailsDialog, CodeLocationDialog, RenameDialog,\nBuildUnitDialog, CodePathDialog, CodePathField,\nMessageDialog, UnsavedChangesDialog"]
        Text["UI text\nWindowText, MapText, DialogText, ToastText"]
        Canvas["Map drawing\nMapCanvas, LevelScreenState, MapViewport,\nBoxPlacements, GroupLayout, PackageDrop,\nCommentMarkerLayout, CommentLayer, OpenGesture,\nRegionSpots, RegionLayout, OnionLayout, RegionSlicer,\nRegionOutline, RegionHandles, RegionDrop, RegionTones"]
        TabBar["MapTabBar\none per window: draws its tabs, reorders them,\nTabStripLayout, TabDropSpot, TabSlide"]
        TabDrag["TabDragCoordinator\none for the app, made by the primary window:\ncarries a tab between windows, TabDetachRule"]
    end

    subgraph VMS["View Models  (ViewModels/)"]
        Session["App session\nAppSessionViewModel: open system, File and Edit,\ntitle, windows; SharedCodeCut"]
        TabsVm["Tabs\nMapTabsViewModel, MapTabViewModel,\nNavigationHistory, MapPlace"]
        Navigator["MapNavigator\nopens a place the OpenWay asks:\nin place, new tab, new window"]
        MainVm["Each window & its map (GenerateCode, CodeMapFor)\nMainWindowViewModel, SystemMapViewModel,\nMapLevelViewModel (System / Component),\nMapBoxViewModel, UnsavedWorkGuard,\nPackageGroupMenu, ToastWording,\nRegionLevelViewModel, RegionMenu, RegionMoves, NodeMenus"]
        Selection["MapSelection\none per level: selected boxes and lines"]
        CommentVms["Comments\nCommentMenu, CommentThreadsViewModel, ThreadMatch,\nCommentThreadViewModel, NoteViewModel,\nCommentDialogViewModel"]
        PlanVms["Plan panels\nPlanChangesViewModel, PaletteViewModel,\nPlanItemDetailsViewModel,\nPlanCommentsViewModel, PlanCommentRowViewModel"]
        DialogVms["Dialog view models\nRuleCheckedDialogViewModel, ItemDetailsDialogViewModel,\nNewSystem/SystemDetails/Component/\nCodeLocation/CodeArtifacts/Rename (Component, BuildUnit)/\nBuildUnit/CodePath, CodePathField,\nPackageGroup, RenamePackageGroup,\nRegion, RegionColor, RenameRegion, MoveToRegion,\nRegionColorField"]
    end

    subgraph DIALOGS["Dialog service  (Dialogs/)"]
        DialogPort["IDialogService\n+ UnsavedChoice"]
        DialogImpl["AvaloniaDialogService\nOS folder pickers, app dialogs"]
        ToastPort["IToastService"]
        ToastImpl["AvaloniaToastService\nstacked toasts that fade"]
    end

    subgraph LAUNCH["Launching  (Launching/)"]
        Launcher["ICodeEditorLauncher\nProcessCodeEditorLauncher, KnownCodeEditors"]
        AuthorFinder["GitNoteAuthorFinder\nIGitConfig, ProcessGitConfig\n(the app's INoteAuthorFinder)"]
    end

    subgraph API["VizArchitect.Core.Api  (src/Core/VizArchitect.Core.Api)"]
        ApiPorts["ISystemSessions, IOpenSystem, IMachineSettings\nSystemDto, ComponentDto, BuildUnitDto, ..."]
    end

    subgraph COMMON["VizArchitect.Domain.Common  (src/Core/VizArchitect.Domain.Common)"]
        Common["ItemId, CodePath, CodeLocationSource,\nDomainRuleException, SystemFolderException"]
    end

    subgraph PORT["VizArchitect.CodePort  (src/Core/VizArchitect.CodePort)"]
        CodePort["ICodeAdapter\nCodeReadResult, CodeNodeInfo, ..."]
    end

    subgraph NET["VizArchitect.CodePort.Net  (src/Adapters/VizArchitect.CodePort.Net)"]
        CSharp["CSharpCodeAdapter\nProjectLoader, SymbolReader, CallFinder"]
    end

    subgraph CORE["VizArchitect.Core  (src/Core/VizArchitect.Core)"]
        Adapters["ApiAdapters/\nSystemSessionsApi, OpenSystemApi,\nSystemMapper, AddVizArchitectCore"]
        Generating["Generating\nCodeGeneration"]
        CodeMaps["CodeMaps\nCodeMapBuilder"]
        Sessions["Editing\nSystemSessions, OpenSystem,\nEditing/Changes/*"]
        Domain["Systems\nSoftwareSystem, Component, BuildUnit"]
        Store["Storage\nJsonSystemFolderStore, SafeFileWriter"]
        Settings["Settings\nJsonCodeLocationSettings"]
    end

    subgraph EXT["External packages"]
        Avalonia["Avalonia 12 + Fluent theme\n(external)"]
        Toolkit["CommunityToolkit.Mvvm\n(external)"]
        Markdown["Markdown.Avalonia.Tight\n(external)"]
        ColorPicker["Avalonia.Controls.ColorPicker\n(external)"]
    end

    SystemFolder[("System folder\n<system-id>.vas, components/*.json,\nbuild-units/*.json, code/*.json,\nexternal-packages/*.json, package-groups/*.json,\nregions/*.json, plans/*.vap")]
    UserCode[("The user's code\n.csproj + .cs, read only")]
    MachineSettings[("Machine settings\napp-data/VizArchitect/code-locations.json")]
    CodeEditor[["Architect's code editor\n(separate process)"]]
    Git[["git\n(optional; author's email)"]]

    Composition -->|"creates"| Session
    Session -->|"one per window (1..*)"| MainVm
    MainVm -->|"each window's map holds"| TabsVm
    MainVm -->|"each window's map holds"| Navigator
    Navigator -->|"opens tabs in"| TabsVm
    Navigator -.->|"new window via"| Session
    Composition -->|"creates the primary"| Windows
    Windows -->|"one per window"| TabBar
    TabBar -->|"binds to"| TabsVm
    TabBar -->|"drag off the bar"| TabDrag
    TabDrag -->|"SplitToNewWindow, JoinTab"| Session
    Windows -->|"primary creates"| TabDrag
    Composition -->|"creates"| DialogImpl
    Composition -->|"AddVizArchitectCore"| Adapters
    Composition -->|"AddCSharpCodeAdapter"| CSharp
    Adapters --> Generating
    Adapters --> CodeMaps
    Generating -->|"via ICodeAdapter"| CodePort
    CSharp -.->|"implements"| CodePort
    CSharp -->|"read on Generate / Refresh"| UserCode
    Windows -->|"binds to"| MainVm
    Windows -->|"binds to"| DialogVms
    Windows --> Text
    Windows --> Canvas
    MainVm -->|"shows dialogs via"| DialogPort
    MainVm -->|"creates"| DialogVms
    DialogVms -->|"pickers, questions (CodePathField,\nSystemDetails, CodeArtifacts)"| DialogPort
    DialogPort -.->|"implemented by"| DialogImpl
    MainVm -->|"holds one per level"| Selection
    Canvas -->|"click, CTRL+click, CTRL+drag"| Selection
    ToastPort -.->|"implemented by"| ToastImpl
    Composition -->|"creates the primary's"| ToastImpl
    Session -->|"a dialog and toast service per window"| DialogImpl
    DialogImpl -->|"opens"| Windows
    Session -->|"CreateNew, Open, Save"| ApiPorts
    Session -->|"confirms each change via"| ToastPort
    MainVm -->|"edits, map reads"| ApiPorts
    DialogVms -->|"CreateNew, edits"| ApiPorts
    DialogVms -->|"CodeArtifactsDialogViewModel: folders\nand deletes via IMachineSettings"| ApiPorts
    MainVm -.->|"listens to IOpenSystem.Changed"| ApiPorts
    MainVm -->|"code editor pick via IMachineSettings"| ApiPorts
    MainVm -->|"Open in Editor"| Launcher
    MainVm -->|"creates"| PlanVms
    PlanVms -->|"PlanChanges, RevertPlanItem,\nPlanningHelpFor, plan edits"| ApiPorts
    Launcher -.->|"starts a process with file + line"| CodeEditor
    MainVm -->|"each level holds"| CommentVms
    PlanVms -->|"ThreadList, NotesChanged"| ApiPorts
    CommentVms -->|"ThreadsOn, StartThread, Reply,\nEditNote, RemoveNote"| ApiPorts
    CommentVms -.->|"listens to IOpenSystem.NotesChanged"| ApiPorts
    CommentVms -->|"AskComment, Confirm"| DialogPort
    Canvas -->|"markers toggle threads"| CommentVms
    Composition -->|"creates, passes as NoteAuthorFinder"| AuthorFinder
    Adapters -->|"via INoteAuthorFinder"| AuthorFinder
    AuthorFinder -.->|"starts git config user.email"| Git
    Composition -->|"creates"| Launcher
    Adapters -.->|"implements"| ApiPorts
    Adapters --> Sessions
    ApiPorts --> Common
    Domain --> Common
    Sessions --> Domain
    Sessions -->|"via ISystemFolderStore"| Store
    Sessions -->|"via ICodeLocationSettings"| Settings
    Store -->|"read on open, write on Save"| SystemFolder
    Settings -->|"read on open, write right away"| MachineSettings
    Windows -.-> Avalonia
    Windows -.-> Markdown
    Windows -.-> ColorPicker
    MainVm -.-> Toolkit
    DialogVms -.-> Toolkit
```

**Caveats baked into this diagram:**
- Views and view models both read the static text classes in `Text/` (`WindowText`, `MapText`, `DialogText`, `ToastText`), and view models use `VizArchitect.Domain.Common` types directly. Those arrows are left out to keep the diagram readable.
- Only Core and the C# adapter are in the dependency injection container (`AddVizArchitectCore`, `AddCSharpCodeAdapter`). `App.CreateMainWindow` (`App.axaml.cs`) builds the app's own pieces with `new`; tests build the same pieces with fakes of `VizArchitect.Core.Api` instead.
- The app references `VizArchitect.Core` only for `AddVizArchitectCore`; the boundary is a convention, not enforced by visibility.
- The app references `VizArchitect.CodePort.Net` only for `AddCSharpCodeAdapter`; all work with the adapter goes through Core.
- `Launching/` is the only place the app starts another program: the code editor, which it never talks to after starting it, and `git`, which `GitNoteAuthorFinder` asks for the user's email (Core calls it through `INoteAuthorFinder`, the one port the app implements for Core). Core's `CodeSpotFinder` and the code editor settings file (`code-editor.json`) sit behind `IOpenSystem.CodeMapFor` and `IMachineSettings` and are left out of the Core box to keep the diagram readable.
- Nothing in the app writes files itself. Every read and write of the system folder and the settings file goes through `VizArchitect.Core.Api` to `VizArchitect.Core`.
- The system folder isn't written until File → Save, except a plan file's comment threads, which Core writes right away, without the edit lock. The machine settings file is written as soon as the user sets this machine's code location.
- Every window is a `MainWindow` with its own `MainWindowViewModel`, `SystemMapViewModel`, tabs, dialog service and toast service; only the primary shows File and Edit.
- `GroupLayout` only places the boxes; `MapCanvas` draws them itself. Only regions' positions are saved.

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
    participant Api as OpenSystemApi
    participant Open as OpenSystem
    participant Sys as SoftwareSystem
    participant MainVm as AppSessionViewModel
    participant Canvas as MapCanvas
    participant Store as JsonSystemFolderStore
    participant Disk as System folder

    User->>Canvas: right-click empty space
    Canvas->>Canvas: SelectedBox = null, BoxPlacements.PlaceNextNewAt(map point), open MapMenu
    User->>View: pick Add component
    View->>MapVm: AddComponentCommand
    MapVm->>DlgVm: ComponentDialogViewModel.ForAdd(IOpenSystem)
    MapVm->>DlgSvc: ShowDialog(dialog view model)
    DlgSvc->>Dlg: new ItemDetailsDialog(vm).ShowDialog(owner)
    User->>Dlg: type ID, name, description, then click OK
    Dlg->>DlgVm: Confirm() -> Accept()
    DlgVm->>Api: IOpenSystem.AddComponent(id, name, description)
    Api->>Open: Apply(new AddComponentChange(...))
    Open->>Sys: AddComponent(id, name, description)
    alt a domain rule breaks
        Sys-->>DlgVm: throws DomainRuleException
        Note over Dlg,DlgVm: dialog stays open and shows ErrorMessage
    else rule checks pass
        Open-->>Api: Changed event (Change = AddComponentChange)
        Api-->>MapVm: IOpenSystem.Changed (IdChange = null)
        MapVm->>MapVm: Reload(idChange), boxes from Current
        MapVm-->>Canvas: Boxes collection changed
        Canvas->>Canvas: BoxPlacements.Sync() once: new box at the right-click spot, others stay; redraw
        Api-->>MainVm: IOpenSystem.Changed
        MainVm->>MainVm: Title gets "* ", Save enabled
        Dlg-->>DlgSvc: Close(true)
    end

    User->>MainVm: File → Save (SaveCommand)
    MainVm->>MainVm: SaveOpenSystem()
    Note over MainVm: never-saved system: PickFolderToSave + ISystemSessions.CheckFolder first
    MainVm->>Api: IOpenSystem.Save(folder or null)
    Api->>Open: Save(folder or null)
    Open->>Store: Save(system, folder, filesToWrite, filesToDelete)
    Store->>Disk: SafeFileWriter.Write components/{id}.json
    Store-->>Open: done
    Open-->>Api: Changed event (pending list empty)
    Api-->>MainVm: IOpenSystem.Changed
    MainVm->>MainVm: Title loses "* ", Save disabled
```

Real files behind each hop:
- Map view, its buttons, menus and key bindings: `src/Apps/VizArchitect.App.Desktop/Views/SystemMapView.axaml`
- The System level's view model: `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemLevelViewModel.cs`, with `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs`
- Dialog service: `src/Apps/VizArchitect.App.Desktop/Dialogs/AvaloniaDialogService.cs`
- Dialog window and its OK handling: `src/Apps/VizArchitect.App.Desktop/Views/ItemDetailsDialog.axaml`, `src/Apps/VizArchitect.App.Desktop/Views/RuleCheckedDialog.cs`
- Dialog view model: `src/Apps/VizArchitect.App.Desktop/ViewModels/ComponentDialogViewModel.cs`, with `Confirm()` in `src/Apps/VizArchitect.App.Desktop/ViewModels/RuleCheckedDialogViewModel.cs`
- The Api the app calls: `src/Core/VizArchitect.Core.Api/IOpenSystem.cs`, implemented by `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`
- The change: `src/Core/VizArchitect.Core/Editing/Changes/AddComponentChange.cs`
- Open system and save: `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`
- Domain rules: `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`
- Map drawing: `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs`, `src/Apps/VizArchitect.App.Desktop/Map/MapViewport.cs`, `src/Apps/VizArchitect.App.Desktop/Map/BoxPlacements.cs`, `src/Apps/VizArchitect.App.Desktop/Map/GroupLayout.cs`
- App session, title and Save: `src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs`
- Folder store and safe writes: `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`, `src/Core/VizArchitect.Core/Storage/SafeFileWriter.cs`

This example doesn't touch the machine settings file. Setting this machine's code location
(`SystemMapViewModel.SetCodeLocation` → `OpenSystem.SetMachineCodeLocation` →
`JsonCodeLocationSettings`) is the path that writes it, right away and without a save.
