# D2: Who keeps the recent plans list: Core, or each app?

## Decision (2026-12-07)

Decided: A. Core records.

## What this decision is solving

Each machine remembers, for each system, the 10 plan files outside the plans folder it used most
recently. A file joins when either app opens, starts, saves or copies it there. Both apps share
the list, and both list its plans (request OQ13, OQ21, OQ22).

| Today | Where |
|---|---|
| Per-machine settings are JSON files in `<AppData>/VizArchitect/`: `code-locations.json` and `code-editor.json` | `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs:82-139` |
| Code locations are kept inside Core, keyed by system folder, and read by `OpenSystem`. The apps never see the store | `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs:66-69`, `Editing/OpenSystem.cs:77-80`, `:539` |
| The code editor choice is set by the app through `IMachineSettings` | `src/Core/VizArchitect.Core.Api/IMachineSettings.cs:14-35`, `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeEditorPicker.cs:43` |
| `OpenSystem` already watches the settings folder | `Editing/OpenSystem.cs:77-80` |

## Fixed whatever is picked

- The list is a JSON file in the settings folder, `recent-plans.json`, keyed by the system file's
  full path, written with `SafeFileWriter`. Nothing goes in the system folder.
- It holds at most 10 entries per system, newest first. A file that's gone is dropped when the
  list is read.
- Plans in the plans folder never go on it.

## The question

> "Does Core add a plan file to the recent list itself, on every open, start, save and copy
> outside the plans folder? Or does each app call a method to add it?"

## Why it matters

The VizArchitect.Core module doc puts product rules in Core, behind Core.Api, and both component
conventions say the apps hold no product rules. "When a file joins the list" is a rule both apps
have to follow the same way. Both options keep the store in Core, so either one is allowed.

## Options

| Option | File | Summary |
|---|---|---|
| A. Core records | [core-records.md](core-records.md) | Core notes the file inside `OpenPlanFile`, `StartPlan`, `Save`/`SavePlanAs` and `CopyPlan`. The list reaches the apps only through `Plans`. |
| B. Apps record | [apps-record.md](apps-record.md) | `IMachineSettings` gets `RecentPlans(systemFile)` and `NoteRecentPlan(systemFile, planFile)`. Each app calls `NoteRecentPlan` after each of those actions. |

## Recommendation

**A.** The rule lives in one place, so the two apps can't drift apart. It works like code
locations, which Core already keeps itself. B would be better only if the apps needed to add
entries Core can't see (none do), or to clear the list on their own.
