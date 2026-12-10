# Architecture doc changes

No new service, shared module or test suite. No change to `service-level-diagram.md` or
`external-dependencies.md`: no new data store or outside system. The plan file keeps its shape.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after the part about planning code items, add "moves a
  code item to another parent, build unit or external package under a plan with Cut and Paste
  (Ctrl+X, Ctrl+V);".
- **VizArchitect.App.Cli**, Purpose: no change (`code move` is already listed).

## `modules/VizArchitect.Core.Api.md`

- **Project layout**, the DTO list: add `CodeMoveCheckDto`, `CodeMoveLinkDto`, `CodeMoveTargetsDto`.
- **One method per user action; writes return nothing**, the list of reads: add
  "`CodeMoveCheckFor` (whether a code item may move to a parent, and the build-unit links the move
  would add or leave unused; it changes nothing)" and "`CodeMoveTargetsFor` (where a code item may
move: a refusal reason or null for every code box and owner top; it changes nothing)". In the
sentence "`CodeMapFor`, `LinkTargetsFor`, `Find` and `MethodFlowFor` are safe to call from any
thread", add `CodeMoveCheckFor` and `CodeMoveTargetsFor` to the list. In the plan paragraph, after "Plan-only writes
  (code nodes, …": add "`MoveCodeNode` takes the new parent as a `CodeBoxRef`, a node or an owner's
  top in any build unit or external package, and whether to remove the build-unit links it leaves
  unused".
- **Testing**, `FakeOpenSystem`: add "answers `CodeMoveCheckFor` from `ScriptMoveCheck` and
  `CodeMoveTargetsFor` from `ScriptMoveTargets`".

## `modules/VizArchitect.Core.md`

- **Project layout**, `ApiAdapters/`: in the `ReadSnapshot` description, "the state that
  `CodeMapFor`, `LinkTargetsFor`, `Find` and `MethodFlowFor` read" becomes "…, `MethodFlowFor`,
  `CodeMoveCheckFor` and `CodeMoveTargetsFor` read". After it, add "`OpenSystemApi` keeps the last
  `CodeMoveCheckFor` answer (a `MovePreparation`, with the snapshot it read); `MoveCodeNode` reuses
  it when it's for the same move and that snapshot is still the current one, and otherwise works
  the move out itself. The write still goes through `OpenSystem.Apply`, which has the final word."

- **Project layout**, `Systems/`: after "`ExternalPackage` (held in
  `SoftwareSystem.ExternalPackages`)", add "(which, in a plan's shown copy only, can hold code links
  that start in code moved into it, `Links`)"; add "`BuildUnitDependencies` counts,
  per pair of build units, the links that make one depend on the other (saved "package reference"
  links between build units, and code links that cross build units). `WithMove` gives the counts
  after a code item's move; from them it finds a loop and the links the move needs or leaves
  unused. `CodeMoveVerdictFor` is the one place a code item's move is judged: the move itself,
  `PlannedCodeMoveTargetsFor` (every target at once, like `PlannedCodeLinkTargetsFor`) and the
  API's checks all ask it. `LinkPaths.Find` is the path finder the saved-link loop check and the
  build-unit loop share."
- **Project layout**, `Planning/`: after the `FollowCallsLinks` sentence, add "A code item's move to
  another owner is its `CodeNodeEntry` with the owner fields (`ownerComponentId`,
  `ownerBuildUnitId`, `ownerPackage`) beside `parent`; applying it records the new place of the item
  and everything inside it in `ShownPlaces`. The "package reference" links a move adds or removes
  are `LinkEntry`s tagged with the moved item (`follows…` fields, `FollowMoveLinks`); folding the
  move back to the actual state, or reverting it (`RevertPlanItemChange`), drops them. A code link
  with no entry whose ends moved is "moved", and the old owner is "modified" as well as the new one."
- **Domain rules live in `Systems/`**, the plan rules: add "A plan can move a code item to another
  parent in any build unit or external package. Everything inside it goes along, every code link end
  in it is re-pointed, links that start in it move to the new owner, and every flow step that uses a
  moved member is re-pointed. The new place can't hold an item of the same kind and name (or the
  same key), and the move is refused when the build units would then depend on each other in a loop
  (`BuildUnitLoopReasonFormat`, naming the loop). Packages and components don't count toward the
  loop."

## `components/vizarchitect-app-desktop/conventions.md`

- **The screen**, the right-click menus: in "code boxes: Open, Expand / Collapse; …", add "and,
  under a plan, Cut and Paste".
- **The screen**, add a bullet after "Boxes can be hidden to narrow the focus.": "**Code items move
  with Cut and Paste.** Under a plan, Cut (Ctrl+X / Cmd+X) marks a code box to move; it's drawn
  faded with a dashed outline on every level until it's pasted, another is cut, Esc is pressed or
  the plan closes, and nothing changes yet. Paste (Ctrl+V / Cmd+V) moves it into the selected box,
  or the level's scope when nothing is selected, in any build unit or external package. Paste is
  grayed out in the menu where Core refuses the move, and Ctrl+V there shows Core's reason. Where
  the item may go is worked out in the background when it's cut (and again after each change), and
  Paste's check of the links runs in the background too; only the question and the move itself run
  on the UI thread. When the
  move would leave a saved package reference unused, it asks whether to remove it. The cut item is
  screen state, kept by `SystemMapViewModel`."
- **The screen**, "Menu items have shortcuts": change "Fit to View (V)" to "Fit to View (0)", and
  add "Cut is Ctrl+X (Cmd+X) and Paste is Ctrl+V (Cmd+V) on the map, bound on the map view so text
  boxes keep their own".

- **Slow reads in the background, through `MapActivity`**: in "calls `IOpenSystem.CodeMapFor`,
  `MethodFlowFor` or `LinkTargetsFor` through `MapActivity.RunInBackground`", add
  `CodeMoveTargetsFor` and `CodeMoveCheckFor` to the list.

## `components/vizarchitect-app-desktop/components.md`

- **Text**: add "Cut and Paste's text is `MapText.Cut`, `MapText.Paste`, and the unused package
  reference question's is in `DialogText`."
- **View Models**, `SystemMapViewModel`: add "`Cut` (a `CodeCut`, or null) is the code item cut on
  any level, screen state; it's cleared by `ClearCutCommand` (Esc), a paste, or the plan closing,
  and each level marks that box `IsCut`. The cut's `Targets` (where it may go, from
  `IOpenSystem.CodeMoveTargetsFor`) are worked out in the background when it's cut and after each
  change, and are null until they arrive."
- **View Models**, `CodeLevelViewModel`: add "Its box menu adds Cut and Paste, and `CutCommand` /
  `PasteCommand` back Ctrl+X and Ctrl+V, through a `CodeMoveMenu`."
- **View Models**: add a row after `PackageGroupMenu`: "| `CodeMoveMenu` | Cut and Paste for the
  code levels: Cut sets the map's `Cut`; Paste picks the target (the selected box, or the level's
  scope), reads the cut's `Targets` to gray out Paste, asks `IOpenSystem.CodeMoveCheckFor` in the
  background, shows a refusal as an error, asks about each saved
  package reference the move would leave unused, and calls `MoveCodeNode`. |"
- **View Models**, `MapBoxViewModel`: add "`IsCut` while it's the map's cut item."
- **View Models**, `PlanReverter`: add "It counts the link changes that came with a move
  (`PlanChangeDto.Follows`) among those a revert drops."
- **Map drawing**, `MapCanvas.cs`: add "A box that `IsCut` is drawn faded, with a dashed outline."

## `test-suites/performance-tests/description.md`

- **Purpose**, add to the numbered list:
  - "7. **Where a cut code item may go** takes 0.5 s at most
    (`CodeMoveTargetsFor_ATypeInMiRead_TakesHalfASecondAtMost`: `CodeMoveTargetsFor` on a type of
    `SisAdaptersBuildUnitId`, the same target as working out call targets)."
  - "8. **A code item's move to another build unit, followed by the shown level's code map**, takes
    1 s at most (`MoveCodeNodeToAnotherBuildUnit_ThenCodeMapFor_TakesOneSecondAtMost`: `MoveCodeNode`
    of a type into another build unit of MiRead, then `CodeMapFor` of its new build unit)."
- After "the method flow targets come from request 015 (…)", add "; the code move targets from
  request 019 (`specs/019-move-code-between-parents/request.md`)".

## `test-suites/performance-tests/architecture.md`

- **Test infrastructure**, `MiReadCopy.cs`: no new file. Add to the list of IDs it holds the second
  build unit and the type the move tests use, as the file already asks ("Add new MiRead IDs to
  `MiReadCopy`").

## `components/vizarchitect-app-cli/components.md`

- **Commands**, `CodeCommands`: no change to the list; **Output**: add "`MovedOutput` is `code
  move`'s answer: the box, the links the move added, the saved links it left unused, and whether
  they were removed (`--remove-unused-links`)."
