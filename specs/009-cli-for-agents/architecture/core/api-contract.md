# API contract: VizArchitect.Core.Api

The app has no HTTP endpoints. This is the Core.Api surface both front ends call; everything else
on `IOpenSystem` and `ISystemSessions` is unchanged.

| Member | Takes | Gives | Throws |
|---|---|---|---|
| `ISystemSessions.Open` [CHANGED] | `folderPath: string`, `editorId: string?` (a session token; null = the desktop, or a one-off command) | `IOpenSystem` | unchanged |
| `ISystemSessions.StartEditSession` [NEW] | `folderPath: string` | `string` (the session token) | `EditLockedException`, `SystemFolderException`, `IOException` |
| `ISystemSessions.EndEditSession` [NEW] | `folderPath: string`, `sessionId: string` | — | `EditLockedException` (not this session's lock), `IOException` |
| `IOpenSystem.EditLock` [NEW] | — | `EditLockDto?` (null when nobody holds it) | — |
| `IOpenSystem.CanEdit` [NEW] | — | `bool` (no other live holder) | — |
| `IOpenSystem.FolderChanged` [NEW] | — | `event EventHandler` (after a reload; on a worker thread) | — |
| every write (`Add…`, `Edit…`, `Remove…`, `GenerateCode`, `RefreshAllCode`, `SetCodeGrouping`, `SetSharedCodeLocation`, `Save`) [CHANGED] | unchanged | unchanged | adds `EditLockedException` |
| `IOpenSystem.TakeOverEditLock` [NEW] | — | — (raises `Changed`) | `DomainRuleException` (the holder isn't a session) |
| `IOpenSystem.Close` [NEW] | — | — | — |

| DTO | Fields |
|---|---|
| `EditLockDto` [NEW] | `Holder: EditLockHolder` (Desktop, CliSession, CliCommand), `Since: DateTimeOffset`, `Machine: string`, `IsMine: bool`, `CanTakeOver: bool` |

| Exception (Domain.Common) | Fields | When |
|---|---|---|
| `EditLockedException` [NEW] | `Holder: string`, `Since: DateTimeOffset`; message like "The command-line app is editing this system (since 10:42)." | A write while another live holder has the edit lock |

| Option (`VizArchitectCoreOptions`) | Change |
|---|---|
| `DefaultCodeLocationSettingsFilePath()` [NEW] | `<app-data>/VizArchitect/code-locations.json`, used by both apps |
