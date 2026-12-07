# System architecture: Keep plans outside the system folder

```mermaid
flowchart LR
  Planner([Planner / Reviewer]) --> Desktop
  Agent([Agent]) --> Cli
  Second([Second launch with x.vap]) -. named pipe, D3 .-> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu["File → Save As… (Cmd+Alt+S) NEW; New Plan… Save to… CHANGED; Open Plan… Browse… + recent CHANGED"]
    DAsk[PlanSystemDialog: which system? NEW]
    DPipe[Launching/PipeRunningApp NEW]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CPlan["--plan id or .vap CHANGED"]
    CGroup["plan list / show / start / edit / remove / copy / revert NEW, D4"]
    CSys["system edit, system show: plan parts REMOVED; system revert REMOVED"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Ref[PlanRef NEW; PlanDto + Ref, FilePath, IsRecent]
    Members["IOpenSystem: OpenPlan(PlanRef), OpenPlanFile, StartPlan(…, filePath), SavePlanAs NEW/CHANGED; ISystemSessions: CopyPlan NEW, PlanFileOf CHANGED"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Place[Planning/PlanPlace NEW; Plan.Place]
    Store[JsonSystemFolderStore: place-based paths, LoadPlanFile, CopyPlanFile CHANGED]
    Recent[Settings/JsonRecentPlans NEW, D2]
    Watch[FileSystemFolderWatcher.WatchFile NEW]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Store --> Folder[(system folder: .vas, plans/*.vap)]
  Store --> Outside[(plan files anywhere)]
  Recent --> Settings[(AppData/VizArchitect/recent-plans.json)]
```

No new services or data stores. Plan files can now be anywhere on disk. One new per-machine
settings file, `recent-plans.json`, sits beside the existing ones. A new test project,
`VizArchitect.App.Desktop.IntegrationTests`, joins the integration test suite to cover the named
pipe.

**Nuances**

- **A plan's key is its place (D1).** `PlanPlace` / `PlanRef` is either "the plans folder plus a
  file name" or "a full file path". Every plan action and change names its plan this way, so an
  archived copy with the same ID never gets mixed up with its original. `OpenPlanId` stays for
  titles and answers.
- **IDs are unique only in the plans folder** (request OQ16). `SoftwareSystem` checks this when a
  plan is started, renamed, saved as, or copied into the plans folder. A clash is refused as a
  `DomainRuleException` naming the other plan (OQ24).
- **File names.** A new plan's file is `<id>.vap` unless the planner names it. On an ID change,
  only a file named `<old id>.vap` is renamed (OQ15). Plans in the plans folder may now have any
  file name, so loading no longer refuses a name that doesn't match the ID.
- **The system pointer** is always written relative to the plan file, worked out from where the
  file is and the system that's saving it (OQ9, OQ10). Reading still accepts full paths.
  Renaming the system rewrites every loaded plan's pointer: folder plans, plus recent plans on
  this machine.
- **Recent plans (D2).** Core notes a plan file outside a plans folder in `recent-plans.json`
  when it's opened, started, saved, saved as or copied, and drops it on delete. `Open` loads the
  10 newest that still exist and attaches them. `Plans` lists folder plans, then recent ones.
  Both apps read only `Plans`.
- **Save As** moves the open plan's place, then saves everything, as Save does (OQ4). It never
  deletes the old file. A steady reload afterwards brings the old plan back into the list as last
  saved (OQ3).
- **Opening a plan file.** The desktop app asks which system only when none is open; the CLI
  uses the pointer when `--system` isn't given. `PlanFileOf` now reports a missing system instead
  of throwing, so the desktop can offer only Choose Another System… (OQ11).
- **A `plan` command group (D4, request OQ26).** Plan management leaves `system`: `plan list`,
  `plan show`, `plan start` (`--path`), `plan edit`, `plan remove`, `plan copy` and `plan revert`.
  Each takes the plan as its first argument, through the same runner path as `--plan`. `system
  edit` keeps only the system's own details, `system show` stops listing plans, and `system revert`
  goes. Nothing has shipped, so no aliases are kept.
- **Copy (CLI)** needs no edit lock or open system when the source is a path (OQ8). An ID source
  opens the system read-only to find the file. The copy's pointer is rewritten, and its ID kept
  (OQ6).
- **Reload (OQ18).** `OpenSystem` watches the open plan's file, if it's outside the folder, with
  `IFolderWatcher.WatchFile`. The stamp includes it, so a change by another app reloads under the
  usual rule (no unsaved work).
- **Handover (D3).** `Program.Main` hands a `.vap` argument to a running app over a per-user
  named pipe, with a 1 s wait. If no app takes it, the launch starts normally. The running app
  guards unsaved work and then opens the plan.
- **Starting over an existing file** is refused (CLI, as `rule`). In the desktop app, the save
  picker asks before replacing a file, as save pickers do.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How do Core and its API tell one plan from another? | [plan-identity](decisions/plan-identity/question.md) | Decided: A. Key plans by their file place |
| D2 | Who keeps the recent plans list: Core, or each app? | [recent-plans-owner](decisions/recent-plans-owner/question.md) | Decided: A. Core records |
| D3 | How does a second launch hand a plan file to the running desktop app? | [single-instance](decisions/single-instance/question.md) | Decided: A. Named pipe |
| D4 | Where do the command-line app's plan management commands live? | [cli-plan-group](decisions/cli-plan-group/question.md) | Decided: A. A `plan` command group |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking:

- Added `PlanFileDto.Title` and `IsSystemFileFound` to the Core.Api contract. The desktop's
  which-system dialog shows both (C3).
- Added `planFile` to the CLI answer, and the `describe` result fields (C3, C5).
- Added the new desktop integration test project to the doc changes (C4).
- Request OQ26 moved plan management into a `plan` group, which breaks the CLI convention
  "plan-level actions are options and verbs on what's there". Wrote it up as D4 (decided by the
  user), and added the convention's replacement to the doc changes (C5, C4).
- Redid the CLI contract, class diagram and flows for the `plan` group. Added flows for
  `plan list` / `show` and `plan edit` / `remove` / `revert`, so every command in the contract has
  one (C1, C3).
