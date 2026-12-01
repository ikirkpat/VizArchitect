# Architecture doc changes

No new service, module or test suite, so there are no init skills to run. Each change below goes
into an existing file in `docs/architecture/`.

## `services.md`

- **VizArchitect.App.Cli** (Purpose): add "; runs any command under a plan (`--plan`, or
  `VIZARCHITECT_PLAN`; `--no-plan` to skip it), naming the plan as `planId` at the root of every
  answer and giving every item a `planStatus`; starts, edits and deletes plans with `system edit`,
  shows them with `system show`, reverts a plan's changes with each group's `revert`, and plans code
  items and packages with `code add/edit/move/remove` and `package add/edit/remove`".
- **VizArchitect.App.Desktop** (Purpose): add "; starts, opens, edits and deletes plans (Plan menu),
  showing the system as planned with each change colored green, red or yellow, a collapsible change
  list to jump from, a palette to add items, and a details panel for planned code items".
- **`VizArchitect.CodePort`** (Purpose): add "`ICodePlanningHelp`, a language's planning help (kinds,
  their labels and detail fields, and planned code keys), with `CodePlanningInfo`, `CodeKindHelp`,
  `CodeDetailField`".
- **`VizArchitect.CodePort.Net`** (Purpose): add "and `CSharpPlanningHelp` (C# kinds and details,
  and doc-comment-ID keys for planned items), registered by the same `AddCSharpCodeAdapter`".
- **`VizArchitect.Core`** (Purpose): add "plans, kept as item overlays on the actual state
  (`Planning/`: `Plan`, `PlanEntry`, `PlanEditor`, `OverlayMerge`, `PlannedSystem`) and saved as
  `plans/<id>.json`, with the open plan as a mode of the open system, plan statuses and flags, and
  language planning help through `ICodePlanningHelp`".
- **`VizArchitect.Core.Api`** (Purpose): unchanged ("…and their DTOs" covers the plan DTOs).
- **`VizArchitect.Domain.Common`** (Purpose): add `PlanStatus` to the list.

## `service-level-diagram.md`

- Node `SystemFolder`: label becomes
  `"System folder\nsystem.json + components/ + build-units/ + code/ + external-packages/ + external-systems/ + plans/ + .vizarchitect.lock"`.
- Notes: add "- A system folder may hold plans (`plans/<id>.json`), each a difference from the
  actual state. Either app can show the system as a plan would leave it; changing a plan takes the
  edit lock like any change."

## `external-dependencies.md`

- **System folder**: add "and one `plans/<plan-id>.json` per plan: its ID, title, description,
  links, created and updated times, and its entries (one per item the plan adds, removes or
  changes, naming the item as the actual state does). Format version 6; folders without `plans/`
  still open."

## `modules/VizArchitect.Core.md`

- **Project layout**: add
  - **`Planning/`**: plans. `Plan` (ID, title, description, links, created and updated times,
    entries) is held in `SoftwareSystem.Plans` (partial file `SoftwareSystem.Plans.cs`). `PlanEntry`
    (one record per item kind: `ComponentEntry`, `BuildUnitEntry`, `ExternalSystemEntry`,
    `SystemDetailsEntry`, `ExternalPackageEntry`, `CodeNodeEntry`, `LinkEntry`) is `Added`,
    `Removed` or `Changed` for one `PlanItemRef`, the item as the actual state names it.
    `PlanEditor.Fold` turns an edit made under a plan into that item's entry. `OverlayMerge.Build`
    copies the actual state and applies the entries through `SoftwareSystem`'s methods by `Rank`
    (removals marked, not deleted; then renames and moves; then edits; then additions; parents
    first), flagging any entry whose item is gone or that a rule refuses. The result is a
    `PlannedSystem`: the shown system, `StatusOf` (a `PlanStatusSet`, with ripple-up), `Flags` and
    `ChangeTree`. `PlanningHelpFinder` picks a build unit's `ICodePlanningHelp` by adapter ID, or
    plain help. Depends on `Systems/` and `VizArchitect.CodePort`.
  - **`Editing/`**: `OpenSystem` adds `OpenPlanId` (session state, never saved), `OpenPlan`,
    `ClosePlan`, `DiscardUnsavedChanges` (clears pending changes, reloads, lets go of the lock) and
    `PlannedView`, rebuilt on every `Changed` and reload.
  - **`Editing/Changes/`**: add `StartPlanChange`, `EditPlanChange`, `DeletePlanChange`,
    `SetPlanEntryChange`, `RevertPlanItemChange`; each writes `ItemRef.ForPlan(id)`.
  - **`Systems/`**: `CodeNode` gains `Description` and `Details`; `SoftwareSystem` gains `Plans`,
    `Copy`, `MarkRemoved`, `MoveBuildUnit` and the `Planned…` code, package and code-link methods.
  - **`Storage/`**: `PlanFileDocument`, `PlanEntryFileDocument`; `ItemRef.ForPlan`;
    `JsonSystemFolderStore.PlansFolderName`.
  - **`ApiAdapters/`**: `OpenSystemApi.ApplyEdit` sends an edit to the plan when one is open;
    `PlanMapper` maps plans and the change tree; `SystemMapper` and `CodeMapMapper` fill
    `PlanStatus`.
- **Every change goes through `OpenSystem.Apply`**: add "While a plan is open, `OpenSystemApi`
  wraps today's edits in a `SetPlanEntryChange`, whose `ApplyTo` folds the edit into the plan and
  refuses it (with the flag's reason) if the merged plan would flag it. Generating, Refresh All, the
  grouping and the code location always change the actual state."
- **Domain rules**: add
  - "A plan's ID follows `ItemId`'s rules and is unique among the system's plans; its title can't
    be blank."
  - "A plan's entries are checked by merging them through `SoftwareSystem`'s own methods; there's no
    second copy of the rules."
  - "Generated contents still come only from `GenerateCodeChange` in the actual state; the
    `Planned…` methods are only ever called on a plan's shown copy, with the same rules (parent
    exists, key unique in its owner, kind fits the parent, code links pair allowed points)."
  - "Hand-made links can touch code nodes, and links found in code can be removed, only in a plan
    (`FromCodeOnlyReason` and `FoundInCodeReason` apply to the actual state)."
  - "A removed item stays in the shown system, so a plan can't add another item with its ID or
    name."
- **The system folder**: add `plans/<plan-id>.json` per plan; `FormatVersion` is now `6`.
- **Testing**: add "`Planning/` is unit tested in `tests/Core/VizArchitect.Core.Tests/Planning/`
  (`OverlayMergeTests`, `PlanEditorTests`, `PlannedSystemTests`), plan changes in
  `Editing/Changes/PlanChangeTests.cs`, and plan files in
  `tests/Core/VizArchitect.Core.IntegrationTests/Storage/`. `FakeCodePlanningHelp` stands in for a
  language's help."

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add `PlanDto`, `PlanChangeDto`, `PlanItemRef`, `PlanStatusDto`,
  `PlanningHelpDto`, `PlanningKindDto`, `PlanningDetailDto`.
- **One method per user action**: add "A plan is a mode of `IOpenSystem`: `OpenPlan` / `ClosePlan`
  set `OpenPlanId`, and while it's set, today's writes change the plan and reads show the system as
  planned. Plan-only writes (code nodes, packages, `MoveBuildUnit`) throw `DomainRuleException` with
  no plan open. `Plans`, `OpenPlanId`, `PlanChanges` and `PlanningHelpFor` are reads; `StartPlan`,
  `EditPlan`, `DeletePlan`, `RevertPlanItem` and `DiscardUnsavedChanges` (drops pending changes and
  re-reads the folder) are writes; `OpenPlan` and `ClosePlan` are session
  writes that change nothing on disk."
- **No domain types**: add "Every DTO a front end shows carries `PlanStatus` (`PlanStatusDto?`,
  null with no plan open), worked out by Core."

## `modules/VizArchitect.Domain.Common.md`

- **Project layout**: add `PlanStatus` (`New`, `Removed`, `Modified`, `Renamed`, `Moved`,
  `Unchanged`).

## `modules/VizArchitect.CodePort.md`

- **Project layout**: add `ICodePlanningHelp.cs`, `CodePlanningInfo.cs`, `CodeKindHelp.cs`,
  `CodeDetailField.cs`.
- **The port only reads; Core decides**: becomes "**The ports only read and describe; Core
  decides**", adding "`ICodePlanningHelp` describes what can be planned in a language (each
  `CodeNodeKind`'s labels and detail fields) and makes the key a planned item will have. It's
  matched to an `ICodeAdapter` by `AdapterId`; a language may have none. It never changes code."

## `modules/VizArchitect.CodePort.Net.md`

- **Project layout**: add `CSharpPlanningHelp.cs`.
- **Keys and names**: add "`CodeKeys.For(parent, kind, name, details)` makes a planned item's
  doc-comment ID, so it matches the key the adapter reads once the code is written."
- **Registration**: add "`AddCSharpCodeAdapter` also registers `CSharpPlanningHelp` as an
  `ICodePlanningHelp` with the adapter's ID."

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen**: add
  - "**Plans have their own menu.** Plan → New Plan…, Open Plan…, Edit Plan…, Close Plan, Delete
    Plan…. The open plan's title shows in the window title and at the top of the change list."
  - "**While a plan is open, the window docks three more parts**: the palette above the map (every
    kind of item the level shown can hold, dragged onto the map), the change list on the left (a
    tree; clicking an entry goes to it the way a Find result does; each entry has Revert Change),
    and the details panel on the right (the fields of a palette draft or a selected planned code
    item or package). The change list and details panel collapse. All three are hidden with no plan
    open."
  - "**Boxes and lines show plan changes.** Under a plan, new items are green, removed red, and
    modified, renamed or moved yellow, darker in scope and lighter outside it, instead of blue;
    external systems and packages keep their gray fill and take the color on their border. A
    flagged change shows a warning badge with its reason. Find results show the same color and
    label."
  - "**Leaving a plan asks to save first.** Opening, starting or closing a plan, including opening
    one from the actual state, asks Save / Discard / Cancel when there's unsaved work (Save /
    Cancel for a system never saved). Delete Plan… deletes only the open plan, after asking, and
    saves straight away; its unsaved changes go with it."
  - Right-click menus: add "under a plan, every changed box or line has Revert Change (asking first
    when it would drop more than one change); code boxes have Remove, and types and members can be
    linked".
- **Anything that needs input opens a modal dialog**: add "Exception: the planning details panel
  takes input without a modal dialog, docked beside the map (decision D6 of
  [request 012](../../../../specs/012-plans-on-the-map/architecture/decisions/details-panel/question.md)).
  It shows Core's refusal under its fields, as a dialog does."
- **Only one app edits a system at a time**: add the palette, Apply, Revert Change and the plan
  write commands to what's off while read-only; Open Plan and Close Plan stay on.

## `components/vizarchitect-app-desktop/components.md`

- **Windows and dialogs**: add `PlanDialog`, `OpenPlanDialog`, `PlanChangesPanel`, `PalettePanel`,
  `PlanItemDetailsPanel`.
- **Map drawing**: `MapCanvas` adds the plan-look brushes, line colors, the flag badge, and the
  palette drop.
- **Main window and map**: add `PlanChangesViewModel`, `PlanChangeItemViewModel`,
  `PaletteViewModel`, `PaletteItemViewModel`, `PlanItemDetailsViewModel`, `PlanLook`; note
  `SystemMapViewModel.GoTo` is shared by Find and the change list.
- **Dialog view models**: add `PlanDialogViewModel`, `OpenPlanDialogViewModel`; `BuildUnitDialogViewModel`
  gains the component pick under a plan.
- **Dialog service**: add `ShowPlanDialog`, `PickPlan`; `AskUnsaved` can leave out Discard.
- **Main window and map**: `UnsavedWorkGuard` adds `ConfirmSwitchPlan`, used by Open, New and
  Close Plan.
- **Data stores / System folder**: add `plans/<plan-id>.json`.

## `components/vizarchitect-app-desktop/component-diagram.md`

- **Static view**: add the plan panels (`PlanChangesViewModel`, `PaletteViewModel`,
  `PlanItemDetailsViewModel`) under the main window view model, each calling `IOpenSystem`; add
  `plans/` to the system folder node.

## `components/vizarchitect-app-cli/conventions.md`

- **Interface Design**: add
  - "**Any command can run under a plan.** `--plan <planId>` (or `VIZARCHITECT_PLAN`, read like
    `VIZARCHITECT_SESSION`) runs it under that plan; `--no-plan` ignores the variable. Under a plan,
    changes go into the plan, reads show the system as planned, every answer (success or failure)
    carries `planId` at its root, and every item carries `planStatus` (and `planProblem` when
    flagged)."
  - "Plan-level actions are options on `system edit` (`--start-plan`, `--plan-title`,
    `--plan-description`, `--plan-link`, `--plan-new-id`, `--delete-plan`) and parts of
    `system show` (`plans`, `plan`, `changes`); each group with changeable items has a `revert`
    verb (decision D5 of [request 012](../../../../specs/012-plans-on-the-map/architecture/decisions/cli-plan-actions/question.md))."
  - Groups list: add `package`.
- **Running**: add "`SystemFolderRunner` opens the plan named by the call right after opening the
  system, and hands its ID to `AnswerWriter` for every answer."
- **Output**: add "`OkAnswer` and `FailAnswer` carry an optional `planId`; text answers start with
  `plan: <id>` under a plan."

## `components/vizarchitect-app-cli/components.md`

- **Command groups**: add `PackageCommands`; `revert` on system, component, build-unit,
  external-system, link, code and package; `build-unit move`; `code kinds/add/edit/move/remove`.
- **Shared options**: add `--plan`, `--no-plan` (recursive), resolved by `PlanChoice`.
- **`SystemFolderRunner`**: add the plan opening and `planId` on answers.
- **Text forms**: `ScopeText` link ends accept `node:` under a plan; change items use the existing
  box forms and `link:<source>-><target>`.
- **`OutputMapper`, output records**: add `PlanOutput`, `PlanSummaryOutput`, `PlanChangeOutput`,
  `PlanningKindOutput`, `PlanStatusText`.
- **`AnswerWriter`**: add `planId`.

## `components/vizarchitect-app-cli/component-diagram.md`

- **Static view**: add `PlanChoice` beside `SessionToken`, and `PackageCommands`.

## Follow-up outside `docs/architecture/` (not architecture docs, listed so they're not missed)

- `docs/cli/commands.md`, `docs/cli/answers-and-failures.md`, `docs/cli/vizarchitect.1` and a new
  `docs/cli/guides/plans.md`: the commands and fields in the CLI contract.
- `docs/domain/`: the domain changes listed in the request (`/mich-docs-init-domain-concept "Plan"
  Planning`, `/mich-docs-init-domain-concept "Plan Change" Planning`, and the redefinitions).
