# Core API contract (VizArchitect.Core.Api)

`ISystemSessions`: `CheckFolder(folderPath)` and `CreateNew(id, name, description)` unchanged.
`IOpenSystem` unchanged (`FolderPath` is still the system folder; `Save(folderPath)` still takes a
folder for the first save).

## [CHANGED] `ISystemSessions.Open`

| | |
|---|---|
| Call | `Task<IOpenSystem> Open(string systemFilePath, string? editorId)` (was `folderPath`) |
| Returns | `IOpenSystem` (unchanged) |
| Throws | `SystemFolderException`: not a `.vas` file · no such file · folder has none or several `.vas` files · unreadable · `IOException` |

## [CHANGED] `ISystemSessions.StartEditSession`

| | |
|---|---|
| Call | `Task<string> StartEditSession(string systemFilePath)` (was `folderPath`) |
| Returns | `string` session token (unchanged) |
| Throws | `SystemFolderException` (as `Open`) · `EditLockedException` · `IOException` |

## [CHANGED] `ISystemSessions.EndEditSession`

| | |
|---|---|
| Call | `void EndEditSession(string systemFilePath, string sessionId)` (was `folderPath`) |
| Returns | nothing |
| Throws | `SystemFolderException` (as `Open`) · `EditLockedException` · `IOException` |

## [NEW] `ISystemSessions.SystemFileIn`

| | |
|---|---|
| Call | `string SystemFileIn(string folderPath)` |
| Returns | `string`: full path of the folder's one `.vas` file |
| Throws | `SystemFolderException`: folder has no `.vas` file · has several · isn't there |

## [NEW] `ISystemSessions.SystemNameIn` (request 5.6)

| | |
|---|---|
| Call | `Task<string> SystemNameIn(string systemFilePath)` |
| Returns | `string`: the system's name, read from its system file alone |
| Throws | `SystemFolderException` (as `Open`, and a file that can't be parsed) · `IOException` |

## [NEW] `SystemFileFormat`

| | |
|---|---|
| Member | `public const string Extension = ".vas"` |
