# System architecture: Open a plan from File → Open

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Second([Double-click on a .vap]) -. named pipe, as today .-> Desktop
  Agent([Agent]) --> Cli[VizArchitect.App.Cli: no change]
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    Menu["File → Open… / Ctrl+O CHANGED (was Open system)"]
    Pick["PickSystemOrPlanFileToOpen NEW: .vas and .vap"]
    Route["AppSessionViewModel.OpenFile CHANGED: .vas / .vap / refuse, D2"]
    PlanFlow["OpenPlanFile CHANGED: one flow for Open…, start-up and handover"]
    Ask["PlanSystemDialog CHANGED: + Use the Open System"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    IsOf["IOpenSystem.IsSystemOf(PlanFileDto) NEW, D1"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    OS["OpenSystem.IsSystemOf NEW → PathsAreSame"]
  end
  Menu --> Pick --> Route --> PlanFlow --> Ask
  PlanFlow --> IsOf
  Cli --> Api
  Desktop --> Api
  Api -. implemented by .-> Core
```

No new services, modules, projects or data stores. The command-line app doesn't change.

**Nuances**

- **One plan-file flow.** File → Open… with a `.vap`, the start-up file and a handed-over file
  (double-click while the app runs) all go through `AppSessionViewModel.OpenPlanFile`. With no
  system open, or a system the plan doesn't name, it asks with `PlanSystemDialog`. With the named
  system open (`IOpenSystem.IsSystemOf`, D1) it opens the plan over it without asking.
- **The dialog with a system open** adds **Use the Open System** (the open system's name shown).
  Picking it opens the plan over the open system. Picking the named system or another one closes the
  open system and opens the picked one, then the plan.
- **Unsaved work is asked about after the file (and system) is picked**, because only then do we
  know whether the app is leaving the system (`ConfirmLeave`) or only switching plans
  (`ConfirmSwitchPlan`). This matches Plan → Open Plan… and double-clicking today. For a `.vas`
  file this moves the question from before the picker to after it.
- **Wrong kind of file (D2).** The view model sorts by extension, using `SystemFileFormat` and
  `PlanFileFormat`, and shows `DialogText.NotSystemOrPlanFileFormat` for anything else. Core's
  `.vas` message stays for the command-line app's `--system`.
- **A never-saved open system** has no folder, so `IsSystemOf` is false and the app asks.
- **Plan → Open Plan…** doesn't change (Q1).

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where is "does this plan file name the open system?" decided? | [plan-names-open-system](decisions/plan-names-open-system/question.md) | Decided: A. Ask Core |
| D2 | Where do File → Open…'s file routing and its "wrong kind of file" message live? | [wrong-file-refusal](decisions/wrong-file-refusal/question.md) | Decided: A. View model refuses |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in
  an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: added a flow for action 5 (command-line app, no change) for C1; added the
`authorization.md` and `components.md` text for File → Open system to the doc changes (C4). No
database is touched, so there are no ER diagrams (C2 is met by the class diagrams: System File,
Plan File, Plan, System, Unsaved work).
