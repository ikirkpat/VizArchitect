# Class diagram: VizArchitect.Core, Core.Api and Domain.Common (shared by both apps)

```mermaid
classDiagram
  direction LR
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +Changed
      +FolderChanged [NEW]
      +EditLock EditLockDto? [NEW]
      +CanEdit [NEW]
      +every write [CHANGED: throws EditLockedException]
      +TakeOverEditLock() [NEW]
      +Close() [NEW]
      +CodeMapFor() Find() Current ...
    }
    class ISystemSessions {
      <<interface>>
      +Open(folder, editorId?) [CHANGED]
      +StartEditSession(folder) string [NEW]
      +EndEditSession(folder, id) [NEW]
      +CreateNew() CheckFolder()
    }
    class EditLockDto { [NEW] Holder; Since; Machine; IsMine; CanTakeOver }
  }
  namespace Editing {
    class OpenSystem {
      +Apply(change) [CHANGED: take lock first]
      +Save() [CHANGED: let go after]
      +Close() [NEW]
      +ReloadIfChanged() [NEW]
      +FolderChanged [NEW]
    }
    class SystemSessions { +Open() [CHANGED: stamp; editor] +StartEditSession() +EndEditSession() }
    class EditLock { [NEW] +Take() +Refresh() +Release() +TakeOver() +IsHeldByOther }
    class EditLockRecord { [NEW] Holder; HolderId; Machine; Since; LastActivity; +IsStale(now) }
  }
  namespace Storage {
    class ISystemFolderStore { <<interface>> +Load() +Save() +CheckFolder() +StampOf() [NEW] }
    class IEditLockStore { <<interface>> [NEW] +Read() +TryTake() +Touch() +Release() +Break() }
    class IFolderWatcher { <<interface>> [NEW] +Watch(path) +Touched }
    class FolderStamp { [NEW] each file: name, size, last write }
  }
  namespace Common {
    class IClock { <<interface>> [NEW] +Now }
  }
  namespace Settings {
    class ICodeLocationSettings { <<interface>> }
  }
  namespace ApiAdapters {
    class OpenSystemApi
    class SystemSessionsApi
    class VizArchitectCoreOptions { +DefaultCodeLocationSettingsFilePath() [NEW] }
  }
  namespace DomainCommon {
    class EditLockedException { [NEW] Holder; Since }
  }

  OpenSystemApi ..|> IOpenSystem
  SystemSessionsApi ..|> ISystemSessions
  OpenSystemApi --> OpenSystem
  SystemSessionsApi --> SystemSessions
  SystemSessions --> OpenSystem
  SystemSessions --> EditLock
  OpenSystem --> EditLock
  OpenSystem --> ISystemFolderStore
  OpenSystem --> IFolderWatcher
  OpenSystem --> ICodeLocationSettings
  OpenSystem --> FolderStamp
  EditLock --> IEditLockStore
  EditLock --> IClock
  IEditLockStore --> EditLockRecord
  EditLock ..> EditLockedException
  IOpenSystem --> EditLockDto
```

**Domain concepts covered:** Edit Lock (`EditLock`, `EditLockRecord`, `IEditLockStore`, the
session as a `cli-session` holder), System (`SoftwareSystem`, unchanged), System Folder
(`ISystemFolderStore`, `FolderStamp`, `IFolderWatcher`), Code Location (`ICodeLocationSettings`),
and the items reached through the existing reads and writes (Component, Build Unit, External
System, Integration, External Package, the code nodes, Integration Pattern and the points).

**How the lock is used:**
- `OpenSystem` is opened as an **editor**: the desktop's own ID, a session's token, or a one-off
  command's ID. `Apply` (and `GenerateCode`, `SetSharedCodeLocation`, `SetCodeGrouping`) first asks
  `EditLock.Take`. If another live holder has it, `EditLockedException` is thrown and nothing
  changes. If the folder's stamp differs from the one loaded, the system is re-read before the
  change is applied.
- The desktop's `EditLock` refreshes `lastActivity` every 30 seconds while held (D7). A session's
  is refreshed by each command; a one-off command's lives only for the command.
- `Save` writes, then lets go if the holder is the desktop or a one-off command; a session keeps it.
  `Close` lets go and stops the watcher.
- `IFolderWatcher.Touched` → `OpenSystem` re-reads the lock (raising `Changed` if the holder
  changed, so the banner updates) and, with no unsaved work and a new stamp, reloads the system
  and raises `FolderChanged`.
- This machine's code location is not part of the system and isn't locked: setting it writes the
  settings file right away, as today.
