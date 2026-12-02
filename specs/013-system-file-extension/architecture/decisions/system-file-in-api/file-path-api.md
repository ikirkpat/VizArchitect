# D1 option A: The Api takes the system file's path

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `ISystemSessions.cs` | `Open(systemFilePath, editorId)`, `StartEditSession(systemFilePath)`, `EndEditSession(systemFilePath, sessionId)`; new `SystemFileIn(folderPath)` |
| Core.Api | `SystemFileFormat.cs` [NEW] | `public const string Extension = ".vas"`, for the desktop's file picker filter |
| Core | `ApiAdapters/SystemSessionsApi.cs` | Passes the file path through; `SystemFileIn` calls the sessions |
| Core | `Editing/SystemSessions.cs` | `Open`, `StartEditSession`, `EndEditSession` take the file; turn it into its folder with `store.FolderOf`; new `SystemFileIn` |
| Core | `Storage/ISystemFolderStore.cs`, `JsonSystemFolderStore.cs` | New `FolderOf(systemFilePath)` and `SystemFileIn(folderPath)`; `Load` uses `SystemFileIn` |
| CLI | `CliOptions`, `CommandCall`, `SystemFolderRunner`, `LockCommands`, `CliText` | `--system`; `SystemFilePathOf(call)` uses the named file or `sessions.SystemFileIn(workingFolder)` |
| Desktop | `IDialogService`, `AvaloniaDialogService`, `DialogText`, `MainWindowViewModel` | `PickSystemFileToOpen()` (a file picker filtered to `*.vas`); opens with the file path |

## API contract change

```text
ISystemSessions
  [CHANGED] Task<IOpenSystem> Open(string systemFilePath, string? editorId)
            throws SystemFolderException (not a .vas file, no such file, folder has none or several, unreadable), IOException
  [CHANGED] Task<string> StartEditSession(string systemFilePath)
            throws SystemFolderException, EditLockedException, IOException
  [CHANGED] void EndEditSession(string systemFilePath, string sessionId)
            throws SystemFolderException, EditLockedException, IOException
  [NEW]     string SystemFileIn(string folderPath)        -> full path of the folder's one .vas file
            throws SystemFolderException (none, several, folder missing)
SystemFileFormat [NEW]
  const string Extension = ".vas"
```

## Trade-offs

- ✅ Every `.vas` rule and message lives once, in Core's `Storage/`.
- ✅ Every failure is a `SystemFolderException`, so the command-line app says `folder` (request 6).
- ✅ The Api speaks the domain's words: people open a System File.
- ⚠️ Three Api signatures change and one is added, so both apps and their fakes
  (`FakeSystemSessions`) change.
- ⚠️ A constants class is a new kind of type in Core.Api (today it holds interfaces, DTOs and enums).

## Class diagram

```mermaid
classDiagram
  class ISystemSessions {
    <<interface>>
    Open(systemFilePath, editorId) CHANGED
    StartEditSession(systemFilePath) CHANGED
    EndEditSession(systemFilePath, sessionId) CHANGED
    SystemFileIn(folderPath) NEW
  }
  class SystemFileFormat {
    <<NEW>>
    Extension = ".vas"
  }
  class SystemSessions {
    Open(systemFilePath, sessionId) CHANGED
    SystemFileIn(folderPath) NEW
  }
  class ISystemFolderStore {
    <<interface>>
    FolderOf(systemFilePath) NEW
    SystemFileIn(folderPath) NEW
    Load(folderPath)
  }
  ISystemSessions <|.. SystemSessionsApi
  SystemSessionsApi --> SystemSessions
  SystemSessions --> ISystemFolderStore
  MainWindowViewModel --> ISystemSessions
  MainWindowViewModel ..> SystemFileFormat
  SystemFolderRunner --> ISystemSessions
```

## Flow: open a system (5.1, 5.2, 6)

```mermaid
flowchart LR
  subgraph App[App]
    D[Desktop: PickSystemFileToOpen] --> O
    C["CLI: --system file, or SystemFileIn(cwd)"] --> O[ISystemSessions.Open file]
  end
  subgraph Core[Core]
    O --> S[SystemSessions.Open]
    S --> F["store.FolderOf: .vas? exists? only one?"]
    F --> L[LoadSteady folder]
  end
  subgraph Disk[System folder]
    L --> V[(name.vas + item files)]
  end
  F -. SystemFolderException .-> App
```
