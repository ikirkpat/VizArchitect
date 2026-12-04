# Architecture doc changes

No new service, shared module or test suite. No change to `service-level-diagram.md` or
`external-dependencies.md`: no new data store or outside system, and the system folder's files
keep their names.

## `services.md`

- **VizArchitect.App.Desktop**, Purpose: after "reading a build unit's C# code into a map of its
  namespaces or folders, files, types and members,", add "scoping into a method, property with
  code or operator to see its method flow (its member uses in order, decisions, loops, try blocks,
  exits and inner functions, expanding down to external members, with copies highlighted on
  select, and editable in a plan),".
- **VizArchitect.App.Cli**, Purpose: add "; shows a method flow with `flow show` and plans changes
  to it with `flow add/edit/move/remove/revert`".
- **VizArchitect.CodePort**, Purpose: add `CodeFlowInfo`, `CodeStepInfo`, `CodeBranchInfo` to the
  records a read hands back.
- **VizArchitect.CodePort.Net**, Purpose: after "touched package nodes", add "and each shown
  method's flow (member uses in order, decisions, loops, try blocks, exits, inner functions, with
  private helpers walked in line)".
- **VizArchitect.Core**, Purpose: add "method flows (saved on their member's code node, built into
  a tree by `Flows/MethodFlowBuilder`, planned per step with `FlowStepEntry`, adding and removing
  'calls' link entries as uses come and go)".
- **VizArchitect.Domain.Common**, Purpose: add `FlowNodeKind` to the list.

## `modules/VizArchitect.CodePort.md`

- **Project layout**: add `CodeFlowInfo.cs`, `CodeStepInfo.cs`, `CodeBranchInfo.cs` to the root's
  records.
- **Results are language-neutral records**: add "A read also hands back one `CodeFlowInfo` per
  shown member with code: its steps in written order, each a `CodeStepInfo` of a neutral
  `FlowNodeKind` (member use, decision, loop, try block, exit, inner function) with a key the
  adapter makes from its place in the code, its line, its text (a condition or an exit's keyword),
  the member it uses (placed by `CodeTargetInfo`, as a link's far end is), and its branches
  (`CodeBranchInfo`, with a label). Only uses of shown members are steps."

## `modules/VizArchitect.CodePort.Net.md`

- **Project layout**, Reading: add "`FlowReader` (each shown member's flow), with `StatementSteps`
  (statements and expressions to steps), `HelperInliner` (a hidden helper's steps in line where
  it's called, each helper once per path), `InnerFunctions` (lambdas, local functions and query
  expressions as inner functions named after their declaring member) and `FlowStepKeys` (step keys
  from their place in the member)".
- New section **Flows follow the code as written**: "`if` chains, `switch` statements and
  expressions, `?:`, `?.` and `??` are decisions with one labeled branch per condition or case
  (the condition text as written, or `else` / `default`); `&&` and `||` aren't. `for`, `foreach`,
  `while` and `do` are loops; `try` is a try block with its normal path, each catch and the
  `finally`; `return`, `throw` and `break` are exits. A call to an interface or overridable member
  is an ordinary member use; Core works out its implementations."
- **Testing**: add a `Flows` sample project and `CSharpCodeAdapterTests` cases for each step kind,
  helpers in line, inner functions and keys.

## `modules/VizArchitect.Core.md`

- **Project layout**:
  - `Systems/`: add "`MethodFlow`, `FlowStep` and `FlowBranch` (a member's flow, held on its
    `CodeNode.Flow`); `BuildUnitCode.HasFlows`; the plan-only flow members in the partial file
    `SoftwareSystem.Flows.cs` (`AddPlannedFlowStep`, `EditPlannedFlowStep`, `MovePlannedFlowStep`,
    `RemovePlannedFlowStep`, `FlowOf`)".
  - New bullet **`Flows/`**: "working out a method flow for `MethodFlowFor`. `MethodFlowBuilder`
    expands every used member with a flow (no depth limit), draws an arrow back to a member
    already on the path, leaves external members as leaves, turns an interface or overridable use
    into a decision over its implementations (`ImplementationFinder`, through `CodeIndex`'s
    inherits and implements links and shown names), leaves out platform libraries unless shown,
    leaves out collapsed paths' children, and groups runs of uses of one type into class boxes
    (`ClassBoxRuns`; none for the scoped member's own type). Each node gets a path and a copy key.
    `FlowUses` counts a flow's uses of a member, for plans. Read only; it changes nothing and never
    reads the disk."
  - `Planning/`: add `FlowStepEntry` to the entry kinds, and "`PlanEditor.Fold` adds a 'calls'
    `LinkEntry` when a flow edit makes a method's first use of a member, and one that removes it
    when it drops the last; reverting a step re-checks both".
  - `ApiAdapters/`: add `FlowMapper`, and `MethodFlowFor` to the reads `ReadSnapshot` serves.
  - `Storage/`: add "`CodeNodeFileDocument.Flow` (`FlowFileDocument`, `FlowStepFileDocument`,
    `FlowBranchFileDocument`) and `BuildUnitCodeFileDocument.HasFlows`".
- **Domain rules**, add: "A member's flow comes only from `GenerateCodeChange` in the actual state.
  A planned flow step names an existing member and a place (parent step, branch, after step) that
  exists in the planned flow; a member use names a member, a decision or loop has text."
- **The system folder**: "The system file carries `FormatVersion` (now 8, which adds method flows
  on code nodes and `hasFlows` on code files; older folders still open, with no flows)." (7 if
  request 014 hasn't landed.)
- **Testing**: add `Flows/MethodFlowBuilderTests`, `Planning/FlowStepEntryTests`, flow files in
  `IntegrationTests/Storage/`, and the flow performance tests.

## `modules/VizArchitect.Core.Api.md`

- **Project layout**: add `MethodFlowRequest`, `MethodFlowDto`, `FlowNodeDto`, `FlowBranchDto`,
  `FlowClassBoxDto`, `FlowStepDraft`, `FlowPlace`, `FlowStepRef` to the DTOs.
- **One method per user action**: add `MethodFlowFor` to the reads that are safe from any thread,
  and "`AddFlowStep`, `EditFlowStep`, `MoveFlowStep` and `RemoveFlowStep` are plan-only writes".
- **Testing**: `FakeOpenSystem` answers scripted `MethodFlowDto`s per member
  (`ScriptMethodFlow`) and records flow writes.

## `modules/VizArchitect.Domain.Common.md`

- **Project layout**: add `FlowNodeKind`, and `ItemKind.FlowStep`.

## `components/vizarchitect-app-desktop/conventions.md`

- **The map has levels**: change "Any box with contents (…) opens the same way; members don't."
  to "Any box with contents (…) opens the same way. A method, property with code or operator
  whose build unit has been refreshed since flows were added opens its method flow: the member
  at the top, its steps fanning out in code order (decisions, loops, try blocks and exits as their
  own shapes, used members inside a frame for their type labeled 'Build unit › Namespace.Type'),
  each used member's own flow below it, and an arrow back to a member already above it on the
  path. Selecting any node highlights every drawn copy of it. Branches collapse like boxes. The
  breadcrumbs end with the member."
- **While a plan is open**: add "On a method flow, the palette offers member use, decision, loop,
  try block and exit; dropping one on a node puts it after that node (on a branch's line, first in
  that branch); dragging a step does the same to move it. The details panel edits a selected
  step's text and the member it uses."
- **Right-click menus**: add "flow nodes: Expand / Collapse, Open in Editor (every node, at its
  line), Hide; under a plan, Remove and Revert Change on steps".
- **Design Patterns › Custom-drawn controls**: add `FlowTreeLayout` (tree layout of a method
  flow) to the `Map/` math classes.
- **Design Patterns › One view model per map level**: add "`MethodFlowLevelViewModel`, one per
  member visited, shows a `MethodFlowDto` from `IOpenSystem.MethodFlowFor` and keeps its
  collapsed paths and highlighted copy key. Core works out copies, class boxes and arrows back."

## `components/vizarchitect-app-desktop/components.md`

- **Map drawing (`Map/`)**: add `FlowTreeLayout`, and the new shapes `MapCanvas` draws (decision,
  loop, try block, exit, class frame, branch labels, arrows back) and the copy highlight look.
- **Main window and map**: add `MethodFlowLevelViewModel` and `FlowUsesPicker`.

## `components/vizarchitect-app-cli/conventions.md`

- **Commands are `<group> <verb>`**: add the `flow` group (`show`, `add`, `edit`, `move`,
  `remove`, `revert`), with a member box as its first positional argument and a step key second.

## `components/vizarchitect-app-cli/components.md`

- **Command groups**: add `FlowCommands`.
- **Output**: add `FlowOutput` and `FlowNodeOutput`.

## `test-suites/performance-tests/description.md`

- **Purpose**: add "4. **A method flow** of up to 200 nodes takes 1 s at most. 5. **A flow edit
  under a plan, followed by the method flow**, takes 1 s at most." Targets come from request 015.

Outside `docs/architecture/` (kept in step by the implementation, not this design):
`docs/cli/commands.md`, `answers-and-failures.md` and `vizarchitect.1` gain the `flow` group.

## Feedback of 2026-12-04 (request 3.9, 3.10, 9)

### `services.md`

- **VizArchitect.App.Desktop**, Purpose: change "with copies highlighted on select, and editable
  in a plan)" to "starting with only its own steps open, with copies highlighted on select, class
  boxes that open their type, and editable in a plan)". After "opening a box's code in the
  architect's code editor (Open in Editor, Ctrl+G; Edit → Code Editor…)," add "moving back and
  forward between the levels visited (Back with a list of past places, Forward; Alt+Left,
  Alt+Right and the mouse's back and forward buttons),".

### `components/vizarchitect-app-desktop/conventions.md`

- **The screen**, the bullet on levels:
  - Change "Branches collapse like boxes." to "It starts with only the member's own steps open:
    each member it uses starts collapsed, and opens like a box. Branches collapse like boxes, and
    what's open is kept while the system is open. Double-clicking a class box of the system's own
    code goes to its type's level; an external one says why it can't."
  - After "clicking one goes back up.", add "Back and Forward, left of the breadcrumbs, move
    through the levels visited, as in a web browser. Back's drop-down lists the earlier places,
    newest first. Alt+Left, Alt+Right and the mouse's back and forward buttons do the same.
    Every change of level is a place, except moves made by Back and Forward. Going back brings
    back what was selected and the zoom and scroll of that visit. The history lasts while the
    system is open. A place that no longer exists is shown for a moment, then the map comes back,
    says so, and drops it."
- **View models**, the bullet on levels:
  - Change "keeps its collapsed paths" to "keeps its collapsed paths and the used members it has
    opened (Core starts used members closed)".
  - Add "`NavigationHistory`, one per `SystemMapViewModel`, holds the places visited: a level,
    its name, the selected box's key and its view (`MapViewSpot`). The map control notes each
    level's view on `MapLevelViewModel.NoteView` and restores a saved one on
    `MapViewRequest.RestoreView`."

### `modules/VizArchitect.Core.Api.md`

- Change "the app passes the member, its collapsed paths and whether platform libraries show" to
  "the app passes the member, its collapsed paths, the used members it has opened
  (`Opened`; used members start closed unless `OpensUsedMembers`), and whether platform libraries
  show".

### `modules/VizArchitect.Core.md`

- **`Flows/`**: change "leaves out collapsed paths' children" to "starts each used member below
  the top with its own flow closed, unless it's in `Opened` or `OpensUsedMembers` is set (passed
  inner functions still show), builds nothing under a closed node or a collapsed path".
