# Core class diagram (VizArchitect.Core.Api + VizArchitect.Core)

```mermaid
classDiagram
  namespace CoreApi {
    class ISystemSessions {
      <<interface>>
      CheckFolder(folderPath)
      CreateNew(id, name, description)
      Open(systemFilePath, editorId) CHANGED
      StartEditSession(systemFilePath) CHANGED
      EndEditSession(systemFilePath, sessionId) CHANGED
      SystemFileIn(folderPath) NEW
      SystemNameIn(systemFilePath) NEW
    }
    class SystemFileFormat {
      <<NEW static>>
      Extension = ".vas"
    }
  }
  namespace ApiAdapters {
    class SystemSessionsApi {
      Open(systemFilePath, editorId) CHANGED
      StartEditSession(systemFilePath) CHANGED
      EndEditSession(systemFilePath, sessionId) CHANGED
      SystemFileIn(folderPath) NEW
      SystemNameIn(systemFilePath) NEW
    }
  }
  namespace Editing {
    class SystemSessions {
      Open(systemFilePath, sessionId) CHANGED
      StartEditSession(systemFilePath) CHANGED
      EndEditSession(systemFilePath, sessionId) CHANGED
      SystemFileIn(folderPath) NEW
      SystemNameIn(systemFilePath) NEW
      LoadSteady(store, folderPath)
    }
    class OpenSystem {
      FolderPath
      Save(folderPath)
    }
    class EditSystemDetailsChange {
      FilesToWrite: TheSystem
    }
  }
  namespace Storage {
    class ISystemFolderStore {
      <<interface>>
      CheckFolder(folderPath) CHANGED
      FolderOf(systemFilePath) NEW
      SystemFileIn(folderPath) NEW
      SystemNameIn(folderPath) NEW
      StampOf(folderPath)
      Load(folderPath) CHANGED
      Save(system, folderPath, writes, deletes) CHANGED
    }
    class ItemRef {
      TheSystem: the system file, named by the store
    }
  }
  namespace Systems {
    class SoftwareSystem {
      Id
    }
  }

  ISystemSessions <|.. SystemSessionsApi
  SystemSessionsApi --> SystemSessions
  SystemSessions --> ISystemFolderStore
  SystemSessions --> OpenSystem : creates, keyed by folder
  OpenSystem --> ISystemFolderStore
  EditSystemDetailsChange ..> ItemRef
  ISystemFolderStore ..> ItemRef
  ISystemFolderStore ..> SoftwareSystem : names the file by Id
  ISystemFolderStore ..> SystemFileFormat : Extension
```

**Notes**

- `JsonSystemFolderStore` (the only `ISystemFolderStore`) changes behind the port:
  - `SystemFileName` ("system.json") goes; `SystemFileExtension = SystemFileFormat.Extension`.
  - `FilePathOf(folder, system, TheSystem)` → `<folder>/<system.Id>.vas`.
  - `Save`: after writing the system's file, `ClearOtherSystemFiles` deletes every other `*.vas`
    at the folder's top (D2).
  - `SystemFileIn(folder)`: the one `*.vas` at the top; none or several throws
    `SystemFolderException`. `Load` uses it in place of the fixed name.
  - `FolderOf(file)`: not `.vas` (ignoring case), not there, or not the folder's only `.vas` file
    throws `SystemFolderException`; otherwise its folder.
  - `CheckFolder`: any `*.vas` at the top → "already holds a system".
  - The user-facing messages are constants on the store (no magic strings).
- `OpenSystem`, `EditLock`, the watcher, `ItemRef` and every change class are unchanged.
