# D2 option A: Core records

## Changes

| Layer | File | Change |
|---|---|---|
| Settings | `Settings/IRecentPlans.cs` [NEW], `Settings/JsonRecentPlans.cs` [NEW] | `For(systemFilePath)`, `Note(systemFilePath, planFilePath)`, `Forget(systemFilePath, planFilePath)`; at most 10 entries, newest first |
| Wiring | `ApiAdapters/VizArchitectCoreOptions.cs`, `ServiceCollectionExtensions.cs` [CHANGED] | `RecentPlansFilePath` (`recent-plans.json` beside `code-editor.json`); register it as a singleton |
| Editing | `Editing/OpenSystemPorts.cs` [CHANGED] | + `IRecentPlans` |
| Editing | `Editing/SystemSessions.cs` [CHANGED] | Loads the recent plan files that still exist and attaches them to the system |
| Editing | `Editing/OpenSystem.cs` [CHANGED] | Notes a file after open, save and Save As; forgets it after delete; rereads the list when the settings folder changes |
| API | `IOpenSystem.Plans` [CHANGED] | Plans folder plans, then recent ones (`PlanDto.IsRecent`) |

## API contract change

```text
PlanDto + IsRecent bool    (set for plans from the recent list)
No new members: the list is read through Plans and written by Core.
```

## Trade-offs

- ✅ One rule, in Core. Both apps get the same list without doing anything.
- ✅ Works like code locations already do.
- ⚠️ `OpenSystem` takes on one more settings store and one more thing to reread.

## Class diagram

```mermaid
classDiagram
  class IRecentPlans { <<interface>> For(systemFile); Note(systemFile, planFile); Forget(systemFile, planFile) }
  class OpenSystem
  class SystemSessions
  SystemSessions ..> IRecentPlans : load recents
  OpenSystem ..> IRecentPlans : note / forget
```

## Flow

```mermaid
flowchart LR
  App[Desktop / CLI] --> Api[OpenPlanFile / Save / SavePlanAs / CopyPlan]
  Api --> OS[OpenSystem / SystemSessions]
  OS -->|outside plans folder| Rec[IRecentPlans.Note]
  Rec --> File[(recent-plans.json)]
```
