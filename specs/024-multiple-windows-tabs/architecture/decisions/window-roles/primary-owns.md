# D1 option B: the primary window owns lighter secondary windows

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `ViewModels/MainWindowViewModel.cs` | [CHANGED] keeps everything it has; gains `Tabs`, `SecondaryWindows`, Add New Window |
| View models | `ViewModels/SecondaryWindowViewModel.cs` | [NEW] its own `SystemMapViewModel`, `Tabs`, View commands (a copy of the primary's), title read from the primary; Save and other shortcuts call the primary's commands |
| Views | `Views/SecondaryWindow.axaml(.cs)` | [NEW] View menu (copied from `MainWindow.axaml`), tab bar, map, key bindings for Ctrl+S etc. |
| Views | `Views/MainWindow.axaml(.cs)` | [CHANGED] tab bar; Edit System into Edit; buttons removed |
| Startup | `App.axaml.cs` | [CHANGED] opens a `SecondaryWindow` when the primary asks |

## Trade-offs

- ✅ Fewer changes to today's main window and its tests.
- ⚠️ The View menu, the tab bar wiring and the shortcuts exist twice, so they can drift (DRY).
- ⚠️ A tab dragged into the primary and one dragged into a secondary go through two code paths.
- ⚠️ View commands are written twice, or pulled into a shared helper anyway.

## Class diagram

```mermaid
classDiagram
  class MainWindowViewModel {
    [CHANGED]
    File, Edit, View commands
    Tabs
    SecondaryWindows
  }
  class SecondaryWindowViewModel {
    [NEW]
    View commands (copy)
    Tabs
  }
  MainWindowViewModel "1" o-- "*" SecondaryWindowViewModel
  SecondaryWindowViewModel --> MainWindowViewModel : Save, title
  MainWindowViewModel *-- SystemMapViewModel
  SecondaryWindowViewModel *-- SystemMapViewModel
```

## Flow: close a window

```mermaid
flowchart TB
  X["X / Ctrl+Shift+W / last tab"] --> K{"which window?"}
  K -- SecondaryWindow --> R["primary.Remove(secondary)"] --> D1["only it closes"]
  K -- MainWindow --> S["ConfirmClose()"] --> C{"ok?"}
  C -- no --> Stay["stays open"]
  C -- yes --> A["close each secondary, close system"] --> Exit["app exits"]
```
