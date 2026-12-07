# D2 option B: Apps record

## Changes

| Layer | File | Change |
|---|---|---|
| API | `IMachineSettings.cs` [CHANGED] | + `RecentPlans(systemFile)`, `NoteRecentPlan(systemFile, planFile)`, `ForgetRecentPlan(…)` |
| Core | `ApiAdapters/MachineSettingsApi.cs` [CHANGED], `Settings/JsonRecentPlans.cs` [NEW] | Pass the calls through to the store |
| Editing | `Editing/SystemSessions.cs` [CHANGED] | `Open` takes the recent paths from the app and loads them |
| Desktop | `MainWindowViewModel.cs` [CHANGED] | Calls `NoteRecentPlan` after open, start, save and Save As, and `Forget…` after delete |
| CLI | `SystemFolderRunner.cs`, plan copy command [CHANGED] | Calls `NoteRecentPlan` after a path `--plan`, start and copy |

## API contract change

```text
IMachineSettings + Task<IReadOnlyList<string>> RecentPlans(string systemFilePath)
                 + Task NoteRecentPlan(string systemFilePath, string planFilePath)
                 + Task ForgetRecentPlan(string systemFilePath, string planFilePath)
ISystemSessions.Open(systemFilePath, editorId, IReadOnlyList<string> recentPlanFiles) [CHANGED]
```

## Trade-offs

- ✅ The apps can see and control the list directly.
- ⚠️ The "when does a file join" rule is copied into both apps, and each new action has to remember it.
- ⚠️ `Open` gains a parameter that every caller has to fill in.

## Class diagram

```mermaid
classDiagram
  class IMachineSettings { <<interface>> RecentPlans; NoteRecentPlan; ForgetRecentPlan }
  class MainWindowViewModel
  class SystemFolderRunner
  MainWindowViewModel ..> IMachineSettings
  SystemFolderRunner ..> IMachineSettings
```

## Flow

```mermaid
flowchart LR
  App[Desktop / CLI] --> Act[open / start / save / copy]
  Act --> App2[App: outside plans folder?]
  App2 -->|yes| MS[IMachineSettings.NoteRecentPlan]
  MS --> File[(recent-plans.json)]
```
