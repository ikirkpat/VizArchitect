# Core.Api contract changes

There's no HTTP API; this is the in-process contract front ends call.

## `IOpenSystem.CodeMapFor(CodeMapRequest)` [CHANGED]

Request: unchanged. Response: `CodeMapDto`, unchanged except each `CodeBoxDto` (and its children):

| Field | Type |
|---|---|
| `Spot` [NEW] | `CodeSpotDto?` (defaulted, last positional parameter) |

`CodeSpotDto` [NEW]

| Field | Type |
|---|---|
| `FilePath` | `string?` (full path on this machine) |
| `Path` | `CodePath?` (inside the code location) |
| `Line` | `int?` (1-based) |
| `Problem` | `string?` |

Errors: unchanged (`DomainRuleException` for a scope that's gone). A missing file or code
location is a `Problem`, never an exception.

## `IMachineSettings` [NEW]

| Member | Request | Response | Errors |
|---|---|---|---|
| `CodeEditor()` | – | `Task<CodeEditorDto?>` | `IOException` |
| `SetCodeEditor(CodeEditorDto editor)` | `EditorId: string`, `Command: string?` | `Task` | `IOException`, `UnauthorizedAccessException` |
| `HasShownEditorHint()` | – | `Task<bool>` | `IOException` |
| `MarkEditorHintShown()` | – | `Task` | `IOException`, `UnauthorizedAccessException` |

`CodeEditorDto` [NEW]: `EditorId: string`, `Command: string?`.

Registered by `AddVizArchitectCore`. The file is
`VizArchitectCoreOptions.CodeEditorSettingsFilePath`, defaulting to
`<app-data>/VizArchitect/code-editor.json`.

## `VizArchitect.CodePort` [CHANGED]

| Record | Change |
|---|---|
| `CodeNodeInfo` | `Spot: CodeSpotInfo?` [NEW], defaulted last parameter |
| `CodeSpotInfo` [NEW] | `FilePath: string` (full), `Line: int` (1-based) |

## System folder file shape [CHANGED]

`code/<component-id>.<build-unit-id>.json`, each node: `file: string?` (path inside the code
location), `line: int?`. Both are left out when null. The format version stays 5; older nodes load
with no place.
