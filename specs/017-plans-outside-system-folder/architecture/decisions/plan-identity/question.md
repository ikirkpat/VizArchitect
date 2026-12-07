# D1: How do Core and its API tell one plan from another?

## Decision (2026-12-07)

Decided: A. Key plans by their file place.

## What this decision is solving

Plans can now live anywhere, and a copy keeps the plan's ID (request OQ6). An archived copy of a
plan in the plans folder has the same ID as the original. Both can show in the same list: the
plans folder's plans, then the recent plans (OQ13, OQ21). So, during one session, a system can
hold two plans with the same ID. Today everything finds a plan by its ID alone.

| Today | Where |
|---|---|
| A plan has no file location. Its file is always `plans/<id>.vap` | `src/Core/VizArchitect.Core/Planning/Plan.cs:22`, `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:770-776` |
| The system's plans are a list, unique by ID | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Plans.cs:23`, `:246-258` |
| Changes name their plan by ID (start, edit, delete, set entry, revert) and save it as `ItemRef.ForPlan(id)` | `src/Core/VizArchitect.Core/Editing/Changes/*Plan*Change.cs`, `src/Core/VizArchitect.Core/Storage/ItemRef.cs:64` |
| The open plan is an ID | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:146` |
| The API takes and gives IDs: `OpenPlanId`, `OpenPlan(ItemId)`, `EditPlan(ItemId, …)`, `DeletePlan(ItemId)`. `PlanDto` has no file | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:346-401`, `PlanDto.cs` |
| Both apps use these (about 15 desktop and command-line files) | `MainWindowViewModel.cs`, `SystemMapViewModel.cs`, `PlanEdit.cs`, `SystemFolderRunner.cs:236`, … |

## Fixed whatever is picked

- A plan file holds the same content as today. Its system pointer is always written relative to
  the file (OQ9).
- IDs stay unique among the plans in the plans folder (OQ16). A write that would break that is
  refused (OQ24).
- The edit lock stays the system's. It covers plan writes wherever the plan file is.
- The apps only call Core.Api. Core does all file work.

## The question

> "Does every plan carry its file place, used as its key through Core and Core.Api? Or do plans
> stay keyed by ID, with a plan from outside the plans folder held in its own slot while it's
> open?"

## Why it matters

The VizArchitect.Core.Api module doc says the API speaks in DTOs and refs that name items without
ambiguity. The Code Style doc asks for plain, explicit code with no special cases hidden in
clever tricks. Both options work. They differ in how much changes now, and in how many special
cases are left behind.

## Options

| Option | File | Summary |
|---|---|---|
| A. Key plans by their file place | [by-plan-place.md](by-plan-place.md) | A plan carries a `PlanPlace` (the plans folder plus a file name, or a full file path). `PlanRef` replaces the plan's ID in the API and in changes. Every listed plan, recent ones included, is loaded the same way. |
| B. ID key, plus an open slot | [id-plus-open-slot.md](id-plus-open-slot.md) | Folder plans stay keyed by ID. A plan opened from a file outside the folder goes into one "opened file" slot, and every plan action checks "is it the slot?". Recent plans are listed as file summaries, not loaded. |

## Recommendation

**A.** One way of naming a plan works for every plan: in the folder, archived, recent, or a
copy with the same ID. With B, every plan action has to ask "folder plan or the opened file?",
and a clash between the slot and a folder plan with the same ID has to be special-cased
everywhere. B is cheaper today (the API keeps `ItemId`). It would be the better choice only if
recent plans were rarely opened and same-ID copies never met. Copying for archives makes that
meeting common.
