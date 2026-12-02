# CLI class diagram (VizArchitect.App.Cli)

```mermaid
classDiagram
  class CliOptions {
    SystemName = "--system" CHANGED (was FolderName "--folder")
    System: Option~string?~ CHANGED (was Folder)
    Text
    Session
    CallFrom(parseResult) CHANGED
  }
  class CommandCall {
    <<record>>
    SystemFilePath CHANGED (was FolderPath)
    IsText
    Output
    SessionId
  }
  class SystemFolderRunner {
    SystemFilePathOf(call) CHANGED (was FolderPathOf)
    FullPathOf(path)
    Read(call, answer)
    Change(call, change, answer)
    Run(call, work)
  }
  class LockCommands {
    BuildLock() CHANGED
    BuildUnlock() CHANGED
  }
  class SystemCommands {
    Create(call, folderText, ...) 
  }
  class CliText {
    SystemOption CHANGED (was FolderOption)
    FolderFailureWhen CHANGED
    NewSystemFolderArgument CHANGED
  }
  class ISystemSessions {
    <<interface>>
    Open(systemFilePath, editorId)
    StartEditSession(systemFilePath)
    EndEditSession(systemFilePath, sessionId)
    SystemFileIn(folderPath)
    CheckFolder(folderPath)
  }
  CliOptions ..> CommandCall : makes
  CliOptions ..> CliText
  SystemFolderRunner --> ISystemSessions
  LockCommands --> SystemFolderRunner
  LockCommands --> ISystemSessions
  SystemCommands --> SystemFolderRunner
  SystemCommands --> ISystemSessions
```

**Notes**

- `SystemFilePathOf(call)`: `--system` given → `FullPathOf(it)`; left out →
  `sessions.SystemFileIn(workingFolder)`. It can throw `SystemFolderException`, so every caller
  calls it inside `runner.Run` (today `LockCommands` reads the folder before `Run`; that moves in).
- `system create <folder>` is unchanged in code: Core names the file.
- `docs/cli/` (man page, `commands.md`, `answers-and-failures.md`, guides) changes in the same
  change: `--folder` → `--system`, the `folder` failure's meaning, examples (see the
  [contract](api-contract.md)).
