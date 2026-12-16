# Architecture doc changes

No new service, module or test suite. No change to `service-level-diagram.md` or
`external-dependencies.md`.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after "opens the system file it's started with (its first
  argument), as an "open with" does, or, given a `.vap` plan file, asks which system to open it with
  (its own, or one picked); a `.vap` opened while it runs goes to the running app;" add "File →
  Open… (Ctrl+O) opens a `.vas` system file or a `.vap` plan file; a plan file that names the open
  system opens over it without asking, otherwise the app asks which system to use (the open one,
  its own, or one picked);".

## `modules/VizArchitect.Core.Api.md`

- Where `IOpenSystem`'s plan members are described ("A plan is a mode of `IOpenSystem`…"): add
  "`IsSystemOf(PlanFileDto)` says whether a plan file names the open system (false for a system
  never saved), so a front end can open the plan without asking."

## `components/vizarchitect-app-desktop/components.md`

- `PlanSystemDialog.axaml(.cs)` row: "Opening a `.vap` with no system open, or one that names
  another system: which system to open it with: the open one (if any), its own (with the path
  shown) or one picked. Closes once `Chosen` or `IsOpenSystemChosen` is set."
- `PlanSystemDialogViewModel` row: add "`OpenSystemName` / `HasOpenSystem` offer Use the Open
  System (`UseOpenSystemCommand`), which sets `IsOpenSystemChosen`."
- Dialog service, `IDialogService.cs`: add "the system-or-plan file picker
  (`PickSystemOrPlanFileToOpen`, which shows `.vas` and `.vap` files, for File → Open…)"; keep
  `PickSystemFileToOpen` for Choose Another System….
- `AppSessionViewModel` row: replace "a system file as File → Open system would" with "a system file
  as File → Open… would"; add "File → Open… (`OpenFileCommand`) picks a `.vas` or `.vap`
  (`PickSystemOrPlanFileToOpen`) and opens a system file as before, a plan file through
  `OpenPlanFile`, and refuses anything else (`DialogText.NotSystemOrPlanFileFormat`). `OpenPlanFile`
  serves File → Open…, the start-up file and a handed-over file: if the open system is the one the
  plan names (`IOpenSystem.IsSystemOf`) it opens over it after `ConfirmSwitchPlan`; otherwise it asks
  with `PlanSystemDialogViewModel`. The open system means `ConfirmSwitchPlan` then the plan; another
  system means `ConfirmLeave`, open that system, then the plan." Replace "opens against the open
  system after the unsaved-work question, or as a start-up plan file with none open" with "opens
  through `OpenPlanFile`, as File → Open… does". Replace "(File → Open system or the start-up
  file)" with "(File → Open… or the start-up file)".

## `components/vizarchitect-app-desktop/conventions.md`

- *Menu items have shortcuts*: "Open system (O)" → "Open… (O)".
- *Launching*, One running app per user: "opens the file once any open or code generation in
  progress is done, asking about unsaved work first" → "opens the file once any open or code
  generation in progress is done, as File → Open… opens a plan file".

## `components/vizarchitect-app-desktop/authorization.md`

- Sequence diagram: `User->>App: File → Open system` → `User->>App: File → Open…`.
- Failures table: "OS refuses a read during File → Open system" → "OS refuses a read during File →
  Open…".

## `components/vizarchitect-app-desktop/component-diagram.md`

No change (`Open system and save` there names Core's `OpenSystem` class).
