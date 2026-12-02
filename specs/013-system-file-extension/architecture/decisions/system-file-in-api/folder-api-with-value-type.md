# D1 option B: The Api keeps the folder; the apps turn the file into its folder

## Changes

| Layer | File | Change |
|---|---|---|
| Domain.Common | `SystemFile.cs` [NEW] | `sealed record` with `Parse(path)` (checks the `.vas` extension, throws `DomainRuleException`), `Folder`, and `const Extension` |
| Core.Api | none | `Open`, `StartEditSession`, `EndEditSession` keep taking the folder |
| Core | `Storage/JsonSystemFolderStore.cs` | `Load` finds the one `.vas` file; none or several throws `SystemFolderException` |
| CLI | `CliOptions`, `CommandCall`, `SystemFolderRunner`, `CliText` | `--system`; `SystemFile.Parse(text).Folder`, or the working folder when left out |
| Desktop | `IDialogService`, `AvaloniaDialogService`, `MainWindowViewModel` | File picker filtered to `SystemFile.Extension`; `SystemFile.Parse(picked).Folder` passed to `Open` |

## API contract change

```text
ISystemSessions: no change (still folder paths)
SystemFile [NEW, Domain.Common]
  static SystemFile Parse(string path)   throws DomainRuleException (not a .vas file)
  string Folder
  const string Extension = ".vas"
```

## Trade-offs

- ✅ No Api signature changes; the fakes keep their shape.
- ✅ Follows Domain.Common's "value types check themselves" pattern.
- ⚠️ A wrong extension throws `DomainRuleException`, which the command-line app reports as `rule`,
  not `folder` as request 6 asks — unless `Parse` throws `SystemFolderException`, which breaks
  Domain.Common's convention.
- ⚠️ "Is the named file really there, and is it the folder's only one?" is only half checked: a
  typed `--system other.vas` that doesn't exist opens whatever `.vas` file the folder has, unless
  each app adds its own check (logic in the presentation layer, twice).
- ⚠️ Each app does the file-to-folder step itself.

## Class diagram

```mermaid
classDiagram
  class SystemFile {
    <<NEW>>
    Parse(path)
    Folder
    Extension = ".vas"
  }
  class ISystemSessions {
    <<interface>>
    Open(folderPath, editorId)
  }
  class ISystemFolderStore {
    <<interface>>
    Load(folderPath) CHANGED
  }
  MainWindowViewModel ..> SystemFile
  SystemFolderRunner ..> SystemFile
  MainWindowViewModel --> ISystemSessions
  SystemFolderRunner --> ISystemSessions
  ISystemSessions <|.. SystemSessionsApi
  SystemSessionsApi --> SystemSessions
  SystemSessions --> ISystemFolderStore
```

## Flow: open a system (5.1, 5.2, 6)

```mermaid
flowchart LR
  subgraph App[App]
    P[Picked file / --system] --> SF["SystemFile.Parse(...).Folder"]
    SF --> O[ISystemSessions.Open folder]
  end
  subgraph Core[Core]
    O --> L["store.Load: one .vas?"]
  end
  subgraph Disk[System folder]
    L --> V[(name.vas + item files)]
  end
  SF -. DomainRuleException .-> P
  L -. SystemFolderException .-> App
```
