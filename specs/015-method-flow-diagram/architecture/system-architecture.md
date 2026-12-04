# System architecture: method flows

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DLevel[MethodFlowLevelViewModel: scope in, start collapsed, highlight copies, Open in Editor, class box opens its type NEW]
    DNav[NavigationHistory: Back, Forward, list of past places NEW]
    DLayout[Map/FlowTreeLayout; MapCanvas draws decision, loop, try, exit, class box CHANGED]
    DPlan[Flow palette, drag to move, details panel for steps CHANGED]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CFlow[flow show/add/edit/move/remove/revert NEW]
  end
  subgraph Common[VizArchitect.Domain.Common CHANGED]
    Kind[FlowNodeKind, ItemKind.FlowStep NEW]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Read[MethodFlowFor + flow DTOs; request gains Opened, OpensUsedMembers NEW]
    Write[Add/Edit/Move/RemoveFlowStep NEW]
    Box[CodeBoxDto.HasFlow NEW]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Sys[Systems/: MethodFlow, FlowStep, FlowBranch on CodeNode; SoftwareSystem.Flows NEW]
    Flows[Flows/: MethodFlowBuilder, ImplementationFinder, ClassBoxRuns, FlowUses NEW]
    Gen[Generating/ReadMapping maps flows CHANGED]
    Plan[Planning/: FlowStepEntry; Fold adds calls LinkEntries CHANGED]
    Store[Storage/: flow on code nodes, hasFlows, format +1 CHANGED]
  end
  subgraph Port[VizArchitect.CodePort CHANGED]
    PFlow[CodeFlowInfo, CodeStepInfo, CodeBranchInfo on CodeReadResult NEW]
  end
  subgraph Net[VizArchitect.CodePort.Net CHANGED]
    NFlow[FlowReader, FlowStepKeys, HelperInliner NEW]
  end
  Desktop --> Api
  Cli --> Api
  Api --> Common
  Api -. implemented by .-> Core
  Core --> Port
  Net -. implements .-> Port
  Net --> Code[(User's code, read only)]
  Store --> Folder[(System folder: code/*.json gains flows)]
```

No new services, projects or test projects. Every part goes into a project that already exists.

**Nuances**

- **Reading (adapter).** On generate or refresh, `FlowReader` walks the body of every shown
  method, property with code and operator. Each statement becomes a step in written order:
  - member uses of public members;
  - decisions (`if` chains, `switch`, `?:`, `?.`, `??`, each with its condition text and
    labeled branches);
  - loops;
  - try blocks (normal path, each catch, `finally`);
  - exits (`return`, `throw`, `break`);
  - inner functions (lambdas, local functions, query expressions, named
    `<method> › <kind> <n>`, each holding its own steps).

  Calls to private helpers are walked in line (`HelperInliner`, visiting each helper once per
  path). `&&` and `||` aren't decisions. Each step gets a key from its place in the code
  (`FlowStepKeys`). A step's far end is placed with the existing `TargetResolver`.
- **Saving (D1).** A flow is saved on its member's node in the build unit's code file. A code
  file gains `hasFlows`. A build unit without it doesn't offer scoping in until it's refreshed.
  The format version goes up by one: 8 if request 014 lands first at 7, otherwise 7.
- **Reading a flow (D2).** `IOpenSystem.MethodFlowFor` is its own read, safe from any thread,
  served from `ReadSnapshot`. `MethodFlowBuilder` works out the whole tree:
  - It expands every used member that has a flow, with no depth limit, and draws an arrow back
    when a member is already on the path.
  - A use of an external member is a leaf.
  - An interface or overridable call becomes a decision with one branch per implementation.
    `ImplementationFinder` finds them through the types' inherits and implements links in
    `CodeIndex`, matching members by shown name. It's a leaf when none is found.
  - Platform library uses follow the setting.
  - `ClassBoxRuns` groups a run of sibling uses of one type into one class box. Only a use of
    another type splits the run. Members of the scoped method's own type get no box.
  - Every node gets a path (its place in this tree) and a copy key (what it is, so copies can be
    highlighted).
  - A plan's statuses are filled in when a plan is open.
- **Editing in a plan (D3, D4).** The four flow writes are plan-only and wrapped in
  `SetPlanEntryChange`. Each changed step is a `FlowStepEntry`, placed by parent step, branch and
  the step it comes after.
  - `OverlayMerge` applies flow step entries after code nodes, through
    `SoftwareSystem.Flows`. It flags an entry whose member, parent or "after" step is gone.
  - When folding adds a method's first use of a member, `PlanEditor.Fold` also writes a
    "calls" `LinkEntry` that adds the link. When it removes the last use, it writes one that
    removes the link (D4).
  - Reverting a step re-checks first and last use the same way. A "calls" entry can also be
    reverted on its own.
  - The change tree lists step entries and their link entries under the method, and the method
    under its type as modified.
- **Desktop.** Drilling into a box whose `CodeBoxDto.HasFlow` is true opens a
  `MethodFlowLevelViewModel`, kept per member like code levels. It gets its tree through
  `MapActivity.RunInBackground`; the loading bar's 250 ms delay already meets "progress after
  0.25 s".
  - `FlowTreeLayout` (in `Map/`) lays the tree top-down, siblings left to right. The map
    control draws the new shapes, class boxes as frames around their members, branch labels on
    lines, and arrows back.
  - Selecting a node highlights every drawn node with the same copy key. Collapse is sent to
    Core as collapsed paths.
  - In a plan, the palette offers the step kinds. Dropping one, or dragging a step onto a
    node, places it after that node (or first in a branch when dropped on a branch's line). The
    details panel edits a step's text and the member it uses, picked through `Find`.
  - Starting a drag calls nothing in Core, so it meets the 0.5-second limit.
- **Command-line app.** A new `flow` group: `show` prints the tree from `MethodFlowFor`;
  `add`, `edit`, `move`, `remove` and `revert` call the flow writes under `--plan`.
- **Speed.** `MethodFlowFor` reads only memory. A new performance test times it on MiRead for a
  flow of up to 200 nodes (1 s at most), and a flow edit followed by the re-read (1 s at most).

- **Feedback of 2026-12-04 (request 3.9, 3.10, 9).**
  - *Starting collapsed (D5).* `MethodFlowRequest` gains `Opened` and `OpensUsedMembers`. A used
    member below the top starts with its own flow closed, unless it's in `Opened`. Its passed
    inner functions still show. `MethodFlowBuilder` builds nothing under a closed node, so a
    first read covers only the scoped method's own steps. The flow level keeps `opened` and
    `collapsed` while the system is open (OQ31). `flow show` first sent `OpensUsedMembers` true
    and printed the whole flow. Changed later on 2026-12-04: on a real member that answer was
    hundreds of megabytes, so `flow show` now sends it false and prints one level at a time,
    as the desktop starts. An agent walks further with `flow show` on a used member's `uses`.
  - *Class boxes.* Double-clicking a class box runs `MethodFlowLevelViewModel.OpenClassBox`. A
    type of the system's own code opens its code level through `OpenCode`, as on other levels.
    An external type says why it can't.
  - *Back and Forward (D6, D7).* Desktop only, all in view models and views. No Core change.
    - `SystemMapViewModel` owns a `NavigationHistory` and adds a place on each level change it
      didn't make itself.
    - Each place keeps the level, its name, the selected box and its own view (`MapViewSpot`).
      The map control notes the view onto the level, and `MapViewRequest.RestoreView` puts it
      back.
    - Back is a `SplitButton` whose drop-down lists past places. Forward is a plain button
      beside it. Both sit left of the breadcrumbs. `MainWindow` binds Alt+Left, Alt+Right and
      the mouse's back and forward buttons to the same commands.
    - A place whose level is already closed is refused before showing it. Any other gone place
      shows, then the map comes back, says so, and drops it.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where are the method flows a refresh reads saved in the system folder? | [flow-storage](decisions/flow-storage/question.md) | Decided: A. On each member node |
| D2 | How do the desktop and command-line apps ask Core for a method flow? | [flow-read-shape](decisions/flow-read-shape/question.md) | Decided: A. Its own read |
| D3 | How does a plan record the changes made to a method's flow? | [flow-plan-entries](decisions/flow-plan-entries/question.md) | Decided: A. One entry per step |
| D4 | How do flow edits in a plan keep the map's "calls" links in step? | [calls-sync](decisions/calls-sync/question.md) | Decided: B. Written as link entries |
| D5 | How does the desktop tell Core which nodes of a method flow are open? | [flow-start-collapsed](decisions/flow-start-collapsed/question.md) | Decided: A. Opened and collapsed lists |
| D6 | What does one place in the Back/Forward history hold? | [history-entries](decisions/history-entries/question.md) | Decided: B. Its own copy |
| D7 | How does Back or Forward find out a place no longer exists? | [gone-place-check](decisions/gone-place-check/question.md) | Decided: C. Show it, then come back |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking (2026-12-04):**
- C1: added flows for request 3.10 (`open-class-box`) and 9 (`back-forward`, `back-list`,
  `gone-place`). Updated `collapse`, `scope-in`, the Core build flow and `flow show` for 3.9.
- C2: added `NavigationHistory`, `HistoryPlace` and `MapViewSpot` to the desktop class diagram.
  Type (the class box's `Type`) was already in it through `FlowClassBoxDto`.
- C3: the only contract change is `MethodFlowRequest`'s two new fields, shown in the Core.Api
  contract. Every flow that reads a flow uses it.
- C4: added the desktop conventions, the Core and Core.Api module docs, and `services.md` changes
  for the feedback.
- C5: zoom state crossing into a view model is D6's chosen option. Showing a gone place briefly
  is D7's.

**Fixed while checking (earlier):**
- C2: added `Plan` and `LinkEntry` to the Core class diagram, since D4 writes link entries, and
  `Integration` for the "calls" links they add.
- C3: added `RevertPlanItem` (for steps and their link entries) and `Find` (picking a step's
  member in the details panel) to the Core.Api contract as used-unchanged entries. Added
  `flow revert` to the command-line flows.
- C4: added the performance-tests target, and the `hasFlows`/format notes to the Core module
  changes.
- C5: the desktop drag on a flow level calls no Core read, keeping the 0.5-second start limit.
  The CLI's new group follows `<group> <verb>`.

No ER diagram: there's no database; the system folder's file shapes are in the Core class diagram.
