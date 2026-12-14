# D1 option A: a shared session, and every window the same kind

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `ViewModels/AppSessionViewModel.cs` | [NEW] app-wide: `ISystemSessions`, the open system (`OpenSystem?`), File and Edit commands (New, Open, Save, Save As, Exit, Code Location, Refresh All, Plan submenu, Code Editor…, Edit System), `UnsavedWorkGuard`, `Title` (system · plan · `* `), read-only banner text, Take Over, hand-over of plan files, and the list of `MainWindowViewModel`s; raises `WindowOpened` / `CloseAllRequested` |
| View models | `ViewModels/MainWindowViewModel.cs` | [CHANGED] one per window: `IsPrimary`, `Session`, `Map` (its `SystemMapViewModel`), `Tabs`, the View commands (moved out of today's class unchanged apart from Group by Folder), Add New Window, Close Window; File/Edit commands forwarded from `Session` for binding |
| Views | `Views/MainWindow.axaml(.cs)` | [CHANGED] used for every window; File and Edit menus `IsVisible="{Binding IsPrimary}"`; key bindings for File/Edit shortcuts added in every window; the tab bar under the menus; Edit System moves into the Edit menu |
| Views | `Views/SystemMapView.axaml` | [CHANGED] Edit System and Refresh All Code buttons removed |
| Startup | `App.axaml.cs` | [CHANGED] builds `AppSessionViewModel`, and a `MainWindow` per window it opens (`WindowOpened`), each with its own `AvaloniaDialogService(() => thatWindow)`; `ShutdownMode.OnMainWindowClose` |
| Dialogs | `Dialogs/AvaloniaDialogService.cs` | unchanged; one instance per window |

## Trade-offs

- ✅ One view, one tab bar, one set of shortcuts for every window.
- ✅ "Primary" is one flag: two menus hidden, and closing means exit.
- ✅ App-wide rules (title, unsaved guard, plans) sit in one tested class.
- ⚠️ A large move: today's `MainWindowViewModel` tests split between two classes.
- ⚠️ UI tests that find File/Edit items through `MainWindow` keep working only on the primary.

## Class diagram

```mermaid
classDiagram
  class AppSessionViewModel {
    [NEW]
    OpenSystem
    Title
    Windows
    NewSystem() OpenSystem() Save() SavePlanAs()
    plan commands, RefreshAllCode, EditSystem
    ConfirmExit()
    WindowOpened
  }
  class MainWindowViewModel {
    [CHANGED]
    IsPrimary
    Map
    Tabs
    View commands
    AddNewWindow() CloseWindow()
  }
  class SystemMapViewModel
  AppSessionViewModel "1" o-- "1..*" MainWindowViewModel
  MainWindowViewModel --> AppSessionViewModel : File/Edit, title
  MainWindowViewModel *-- SystemMapViewModel
  AppSessionViewModel --> IOpenSystem
  SystemMapViewModel --> IOpenSystem
```

## Flow: close a window

```mermaid
flowchart TB
  subgraph Views
    X["X / Ctrl+Shift+W / last tab closed"]
    W["MainWindow.OnClosing"]
  end
  subgraph VM["View models"]
    P{"IsPrimary?"}
    S["Session.ConfirmExit()\nSave / Discard / Cancel"]
    R["Session.Remove(window)\nmap.Close()"]
    A["Session: close every window,\nclose the open system"]
  end
  X --> W --> P
  P -- no --> R --> Done1["only this window closes"]
  P -- yes --> S
  S -- cancel --> Stay["every window stays open"]
  S -- ok --> A --> Exit["app exits (OnMainWindowClose)"]
```
