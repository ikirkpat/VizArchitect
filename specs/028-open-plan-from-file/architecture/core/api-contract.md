# API contract: VizArchitect.Core.Api

In-process interface, no HTTP.

## `IOpenSystem.IsSystemOf` [NEW]

| | |
|---|---|
| Call | `bool IsSystemOf(PlanFileDto planFile)` |
| In | `planFile: PlanFileDto` (from `ISystemSessions.PlanFileOf`) |
| Out | `true`: the open system has a folder, and `planFile.SystemFilePath` is in it; else `false` |
| Throws | none |

No other member changes.
