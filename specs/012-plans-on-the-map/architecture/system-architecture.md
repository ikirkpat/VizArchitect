# System architecture: plans on the map

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DMenu[Plan menu + dialogs NEW]
    DPanels[Change list, palette, details panels NEW]
    DMap[Map colors by plan status CHANGED]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CPlan[--plan / --no-plan / VIZARCHITECT_PLAN NEW]
    CRevert[revert verbs, code + package commands NEW]
    CAnswer[planId on every answer, planStatus on every item NEW]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    IOpen[IOpenSystem: plan mode, plan reads/writes, PlanStatus on DTOs]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Planning[Planning/: Plan, PlanEntry, OverlayMerge, PlannedSystem NEW]
    Editing[Editing/: OpenSystem plan mode, plan changes CHANGED]
    Systems[Systems/: SoftwareSystem.Plans, planned code CHANGED]
    Storage[Storage/: plans/&lt;id&gt;.json CHANGED]
  end
  subgraph Port[VizArchitect.CodePort CHANGED]
    IHelp[ICodePlanningHelp NEW]
  end
  subgraph Net[VizArchitect.CodePort.Net CHANGED]
    CsHelp[CSharpPlanningHelp NEW]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Core --> Port
  Net -. implements .-> Port
  Storage --> Folder[(System folder: plans/&lt;id&gt;.json NEW)]
```

No new services, projects or test projects. Every part of this change goes into a project that
already exists.

**Nuances**

- **A plan is an item overlay (D1).** Each plan is one file holding its details and one entry per
  item it touches: added (with the item's fields), removed, or changed (the fields that differ).
  Entries name the item by where it is in the actual state, or by its new place for an added item.
  `OverlayMerge` builds the **shown system** by copying the actual state and applying the entries
  through `SoftwareSystem`'s own methods. It goes in a fixed order: removals (marked, not deleted,
  so they stay drawn), then renames, moves and edits, then additions, with parents before children.
  An entry whose item is gone, or that a domain rule refuses, is **flagged** with Core's message
  and left out.
- **A plan is a mode of the open system (D2).** `OpenSystem.OpenPlanId` is session state that's
  never saved. While it's set, `OpenSystemApi` turns each edit into a `SetPlanEntryChange`
  (Core's `PlanEditor` folds the edit into the item's entry), and reads come from the shown system.
  Generating code, Refresh All, the grouping and the code location still act on the actual state.
  They read the real code or the system's settings, which a plan can't change. The rebuilt shown
  system then flags anything that no longer lines up.
- **Statuses are fields on the DTOs (D3).** Core works out every status, including ripple-up
  ("modified" on every box holding a change) and rolled-up lines (all new → new, all removed →
  removed, otherwise modified). `PlanStatus` is null with no plan open; under a plan, unchanged items
  say `Unchanged`.
- **Planning help is its own port (D4).** `ICodePlanningHelp` is matched to a build unit by its
  adapter ID. Without one, Core gives plain help (the `CodeNodeKind` names, name and description)
  and makes the key itself.
- **The command line reverts per group (D5).** Each group gets a `revert` verb. Starting, editing
  and deleting a plan are options on `system edit`. Every answer under a plan carries `planId` at
  its root.
- **The desktop docks two panels (D6).** The change list docks on the left and the details panel on
  the right. Both show only while a plan is open, and both collapse. The palette sits above the map.
  The details panel is a recorded exception to the "input happens in modal dialogs" rule.
- **Leaving a plan asks to save (desktop).** Opening, starting or closing a plan first asks Save /
  Discard / Cancel when there's unsaved work, through the existing `UnsavedWorkGuard`. Discard calls
  a new `IOpenSystem.DiscardUnsavedChanges`, which reloads from the folder. So unsaved work always
  belongs to what's on screen. Delete Plan… deletes the open plan and saves right away, without
  asking about its unsaved changes.
- **Generating code under a plan changes only the actual state.** The plan's entries don't change.
  The shown system is rebuilt from the new actual state plus the plan, so the new code appears
  under the plan's changes. An added item the code now has is flagged with "This already exists in
  the code."
- **Saving works as today.** Every plan change is an `ISystemChange` that writes
  `ItemRef.ForPlan(id)`. It goes through `OpenSystem.Apply` (edit lock first), and reaches the
  folder at File → Save in the desktop, or straight away in the command-line app.

## Follow-ups (not in this request)

- **Mark plan changes the code now matches as "built"** (product notes, Contradiction B). Today an
  added item the code now has is flagged "This already exists in the code." A later request should
  show it as built instead, and decide what happens to built changes (kept, hidden, or dropped from
  the plan).

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How is a plan stored, and how does it turn into what the map shows? | [plan-model](decisions/plan-model/question.md) | Decided: B. Item overlay (merged through `SoftwareSystem`'s methods; see the write-up) |
| D2 | How do front ends work under a plan through Core.Api? | [plan-mode-api](decisions/plan-mode-api/question.md) | Decided: A. Plan mode on `IOpenSystem` |
| D3 | How do plan statuses and flags reach the front ends? | [plan-status-dtos](decisions/plan-status-dtos/question.md) | Decided: A. A field on each DTO |
| D4 | Where does a language's planning help come from? | [planning-help](decisions/planning-help/question.md) | Decided: B. Separate `ICodePlanningHelp` port |
| D5 | Where do the plan-level actions go on the command line? | [cli-plan-actions](decisions/cli-plan-actions/question.md) | Decided: B. `revert` per group |
| D6 | Where does the details panel for palette-added and code items go? | [details-panel](decisions/details-panel/question.md) | Decided: A. Docked panel |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred
  decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** added the domain classes plans change (component, build unit, external
system, external package, link, edit lock) to the Core class diagram (C2); added `describe` and
`man` to the CLI reads flow, since the CLI contract changes them (C3); added `system revert` to the
CLI contract and revert flow, so reverting the system's own changes (request 3.5.1) has a command
(C1); added the CLI reference docs (`docs/cli/`) and the request's domain doc changes as a
follow-up in `doc-changes.md`, so they aren't missed (C4).
