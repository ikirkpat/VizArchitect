# Option A: Each command words its toast

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop / Dialogs | `IToastService.cs`, `AvaloniaToastService.cs` [NEW] | `Show(string message)` |
| Desktop / Text | `ToastText.cs` [NEW] | one format per change kind, plus plan and summary forms |
| Desktop / ViewModels | every command that writes (~40, across levels, dialogs, menus, palette, details panel, plan menu) [CHANGED] | after the write returns, build the message from its inputs and the open plan's title, then `Show` it |
| Api | `IOpenSystem.RemoveItems` [CHANGED] | its exception must list refused items in a structured way, so the command can word "4 of 5 removed" |
| Desktop / ViewModels | `MainWindowViewModel` [CHANGED] | `FolderChanged` → reload toast |

## Trade-offs

- ✅ No change to `Changed`.
- ⚠️ ~40 call sites each build a message; a new command that forgets shows nothing.
- ⚠️ Words what was asked, not what happened (generation adding build units along the way, a
  refresh pruning groups).
- ⚠️ Callers must know what their write changed, which the code style convention avoids.

## Class diagram

```mermaid
classDiagram
  class IToastService {
    <<interface>>
    Show(message)
  }
  class ToastText {
    formats
  }
  class LevelCommands["Level and dialog commands"] {
    after write: Show(text)
  }
  LevelCommands ..> IToastService
  LevelCommands ..> ToastText
```

## Flow: drag a package out of its group

```mermaid
flowchart LR
  subgraph Desktop
    D[Level.DropPackages] --> W[IOpenSystem.MovePackagesToGroup] --> T[ToastText.RemovedFromGroup + plan title] --> S[IToastService.Show]
  end
```
