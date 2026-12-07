# D3 option B: Drop folder

## Changes

| Layer | File | Change |
|---|---|---|
| Launching | `Launching/IRunningApp.cs` [NEW] | Same interface as option A |
| Launching | `Launching/DropFolderRunningApp.cs` [NEW] | Holds `<AppData>/VizArchitect/running.lock` (process ID plus a heartbeat time). `HandOver` checks the lock is fresh, then writes `handover/<guid>.txt` holding the path. The running app watches `handover/`, reads each file, deletes it, and raises the event |
| Startup | `Program.cs`, `App.axaml.cs` [CHANGED] | As in option A |
| View models | `MainWindowViewModel.cs` [CHANGED] | As in option A |

## Trade-offs

- ✅ Only files and a folder watcher, which the product already uses.
- ⚠️ The launch can't tell whether the running app took the file. It has to trust the heartbeat and hope.
- ⚠️ Stale lock and note files after a crash need rules for cleaning them up.
- ⚠️ A heartbeat timer runs for as long as the app does.

## Class diagram

```mermaid
classDiagram
  class IRunningApp { <<interface>> HandOver(path); Listen(); FileHandedOver }
  class DropFolderRunningApp
  IRunningApp <|.. DropFolderRunningApp
```

## Flow

```mermaid
flowchart LR
  Launch[Second launch x.vap] --> Lock{running.lock fresh?}
  Lock -->|yes| Drop[write handover/guid.txt] --> Exit[exit]
  Lock -->|no| New[start a new app]
  Drop -. watcher .-> Running[running app reads, deletes, raises FileHandedOver]
```
