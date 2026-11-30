# Class diagram: VizArchitect.App.Desktop [CHANGED]

```mermaid
classDiagram
  direction LR
  class MainWindowViewModel {
    [CHANGED]
    +IsReadOnly
    +LockBannerText
    +TakeOverCommand
    CanEditOpenSystem() : also !IsReadOnly
    -ReplaceOpenSystem() : Close() the old one
  }
  class SystemMapViewModel {
    [CHANGED]
    +IsReadOnly
    -OnFolderChanged() : reload levels, keep place
  }
  class MapLevelViewModel {
    [CHANGED]
    +IsReadOnly : editing menu items, linking, remove disabled
  }
  class UnsavedWorkGuard { ConfirmLeave() }
  class IDialogService { <<interface>> +Confirm() }
  class IOpenSystem { <<interface>> +EditLock +CanEdit +FolderChanged +TakeOverEditLock() +Close() }

  MainWindowViewModel --> SystemMapViewModel
  MainWindowViewModel --> UnsavedWorkGuard
  MainWindowViewModel --> IDialogService
  MainWindowViewModel --> IOpenSystem
  SystemMapViewModel --> MapLevelViewModel
  SystemMapViewModel --> IOpenSystem
```

- **Read-only** is `!IOpenSystem.CanEdit`, re-read on every `Changed`. It disables every command
  that changes the system: the File menu's Save stays as it is (nothing to save), Edit's code
  location and Refresh All Code, every Add / Edit / Rename / Remove / Generate menu item, Edit Code,
  linking (no hover icons, no drawing), and Delete. Reading stays: opening levels, expanding, Find,
  hiding, layout, the View menu.
- **The banner** is a bar across the top of the window, above the map, shown while read-only:
  `LockBannerText` ("Read only: the command-line app is editing this system (since 10:42).") and,
  when `EditLock.CanTakeOver`, a Take Over button. Text is in `WindowText`.
- **Take Over** confirms first (`IDialogService.Confirm`), then calls `TakeOverEditLock()`.
- **Reload:** on `FolderChanged`, `SystemMapViewModel` reloads every level from `Current`, keeping
  each level's positions; if the level shown is for an item that's gone, it goes up to the nearest
  level that still exists.
- **Close:** when the open system is replaced (New, Open) or the window closes, the old
  `IOpenSystem.Close()` is called, letting go of the lock, after `UnsavedWorkGuard`'s Discard.
