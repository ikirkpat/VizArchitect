# System architecture: Move code items between parents

```mermaid
flowchart LR
  Planner([Planner]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    DCut["Cut / Paste in box menu, Ctrl+X / Ctrl+V NEW"]
    DState["SystemMapViewModel.Cut: map-wide, faded dashed box NEW"]
    DBg["background: targets on Cut, links check on Paste NEW (D3)"]
    DAsk["remove unused package reference? Confirm NEW"]
    DFit["View → Fit to View: Ctrl+0, was Ctrl+V CHANGED"]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    CMove["code move --parent full ref CHANGED, --remove-unused-links NEW"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    AMove["MoveCodeNode(node, toParent: CodeBoxRef, removesUnusedLinks) CHANGED"]
    ACheck["CodeMoveCheckFor(node, toParent) → CodeMoveCheckDto NEW, any thread"]
    ATargets["CodeMoveTargetsFor(node) → CodeMoveTargetsDto NEW, any thread (D3)"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Adp["ApiAdapters: checks read the snapshot; MoveCodeNode reuses the last check (D4)"]
    Sys["Systems: cross-owner MovePlannedCodeNode, one CodeMoveVerdictFor NEW (D5), PlannedCodeMoveTargetsFor NEW, BuildUnitDependencies NEW, ExternalPackage.Links NEW (D2)"]
    Plan["Planning: owner fields on the move entry, tagged link entries (D1), moved links' status"]
    Rev["Editing: RevertPlanItemChange drops tagged link entries"]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Core --> Files[(plan file .vap: same shape, new fields)]
```

No new services, projects or data stores. The plan file keeps its shape; a move's entry and the
link entries it writes carry a few new fields.

**Nuances**

- **A move to another owner is the item's own "moved" change.** The item's `CodeNodeEntry` gets
  the new owner as three fields (`ownerComponentId`, `ownerBuildUnitId`, `ownerPackage`, the same
  pattern as a flow step's `uses…` fields) beside `parent`. Applying it returns the item's new
  place, and `ShownPlaces` remembers the new place of the item and everything inside it, so later
  entries, link ends, flow steps and statuses find them. This is how a build unit's move to another
  component already works.
- **The rules live in `SoftwareSystem`, on the plan's shown copy.** The cross-owner
  `MovePlannedCodeNode` refuses a kind that doesn't fit, a parent inside the item, a same-kind
  same-name item at the new place, and a build-unit loop (`BuildUnitDependencies`, naming the loop).
  These rules are judged in one function, `CodeMoveVerdictFor`, which the move asks before moving
  anything and both checks ask too, so a check can never disagree with the move (D5). The loop is
  found on a count of build-unit dependencies after the move, not on a moved copy, and the
  saved-link loop check shares its path finder. Since every saved entry is merged through the same method, a move that now makes a loop is
  flagged when the plan is read (request 8).
- **Connections follow in the same method.** Every code link end inside the moved subtree is
  re-pointed; links that start in it move to the new owner's list (a build unit's code, or the
  package's new `Links`, D2); every flow step that uses a moved member is re-pointed; a moved
  member's own flow goes with its node.
- **Build-unit links are their own tagged entries (D1).** `OpenSystemApi.MoveCodeNode` asks
  `CodeMoveVerdictFor` what the move adds and leaves unused, and applies one
  `SetPlanEntryChange` with the move edit plus a tagged `LinkEntry` per link to add (and, when asked,
  to remove). If any is flagged, none is kept. Revert Change on the item, and moving it back, drop
  the entries tagged with it.
- **The checks run off the UI thread (D3).** Two reads answer "may I paste here?", and both read
  the snapshot taken on the last `Changed`, so they're safe from any thread, like `LinkTargetsFor`.
  `CodeMoveTargetsFor` gives every target's verdict at once: the desktop runs it in the background
  when an item is cut (and again after each change), so box menus and Ctrl+V answer without
  waiting. It works out the build-unit dependencies once and tests each owner against them, with
  the same rules the move throws on. `CodeMoveCheckFor` checks one target and works out the links
  the move would add and leave unused, by moving the item on a copy of the snapshot's system; the
  desktop runs it in the background on Paste, to ask about unused links; the command line uses it
  to report them. Writes still return nothing.
- **The write reuses the check (D4).** `MoveCodeNode` runs on the thread that opened the system, as
  every write does. It reuses the last `CodeMoveCheckFor` answer when it was for the same move and
  the snapshot is still the current one, so the UI thread only builds the edits and applies them.
  Its own merge still refuses the move if anything changed since, so it stays the final word.
- **Followed links show as "moved".** A code link with no entry whose shown ends differ from its
  actual ends is "moved", and the change list lists it under its new source. The old owner (and its
  component) is "modified" as well as the new one.
- **A moved member's flow still opens.** `MethodFlowBuilder` builds a member's flow from its own
  node even when its new build unit was never read since flows (a build unit the plan adds, or one
  never generated); today it would say "Refresh this build unit".
- **Comments go out of date, as today.** A comment on the moved item, on something inside it, or on
  a link that followed it, isn't found after the move, by the existing comment rule (a node the plan
  moved isn't found). Nothing in the comment code changes.
- **Big systems.** One build unit can hold about 100,000 code links. The loop check walks every
  code link once per cross-owner move in each plan merge, so it stays one pass with dictionary
  lookups, and two new performance tests time it (where a cut item may go; a move then the code map).
- **Ctrl+V only pastes.** View → Fit to View moves from Ctrl+V to Ctrl+0 (Cmd+0) in `MainWindow`
  (request OQ13), so the window has no Ctrl+V binding to fight the map's Paste.
- **Cut is screen state.** `SystemMapViewModel` keeps the cut item across levels until it's
  pasted, another is cut, Esc is pressed, or the plan closes. Nothing in Core knows about it.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a move record the build-unit links it adds or removes? | [move-link-entries](decisions/move-link-entries/question.md) | Decided: A. Tagged link entries |
| D2 | Where does a plan keep the code links that start in code moved into an external package? | [package-code-links](decisions/package-code-links/question.md) | Decided: A. Package links |
| D3 | When, and for which targets, does the move check run off the UI thread? | [move-check-shape](decisions/move-check-shape/question.md) | Decided: A. All targets on Cut |
| D4 | How much of the move itself is worked out off the UI thread? | [move-write-thread](decisions/move-write-thread/question.md) | Decided: B. Reuse the check |
| D5 | How do the move, the one-target check and the every-target check share the move rules? | [move-rule-sharing](decisions/move-rule-sharing/question.md) | Decided: A. One after-move graph |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

| Request action | Flow charts |
|---|---|
| 1 Pick the item | `desktop/flows/cut.md` (with the background targets), `cli/flows/move.md` |
| 2 Pick where it goes | `desktop/flows/paste.md` (with Fit to View's new shortcut), `cli/flows/move.md`, `core/flows/carry-connections.md` |
| 3 Check the move | `core/flows/check-move.md` (every target, and one target with links), `desktop/flows/paste.md` |
| 4 Carry the connections | `core/flows/carry-connections.md` |
| 5 Keep build-unit links in step | `core/flows/keep-build-unit-links.md` |
| 6 Show the move | `core/flows/show-move.md`, `desktop/flows/show-move.md` |
| 7 Take it back | `core/flows/take-back.md`, `desktop/flows/take-back.md`, `cli/flows/revert.md` |
| 8 Recheck a saved move | `core/flows/recheck.md` |

Fixed while checking:

- **Rechecked against the code on 2026-12-10** (13 commits since this plan: plan comments, the
  comments list, method flows in their own files, a faster load for big build units, the .deb
  build). The Core and command-line design still fits: `IOpenSystem.MoveCodeNode`, `code move`,
  the CLI's reference forms (`ScopeText`), `ReadSnapshot` and the box menus (now wrapped by
  `CommentMenu`, with `LevelBoxMenuItems` still the level's own list) are as the plan expects, and
  method flows are still held on their nodes in memory. Found and fixed:
  - A member moved into a build unit not read since flows would show "Refresh this build unit"
    instead of its flow (request 4.4). Added the `MethodFlowBuilder` change (C1, C5).
  - The performance-tests docs ask for a test for anything that could slow big systems, and a
    build unit can hold about 100,000 code links. Added two performance tests to the doc changes
    (C4, C5).
  - Comments (request 020) arrived after this plan. Noted that threads on a moved item go out of
    date by the existing comment rule; no design change (C2).
  - Ctrl+V was already Fit to View. Sent to the request as OQ13; answered: Ctrl+V pastes and Fit to
    View moves to Ctrl+0. Added the `MainWindow` change to the desktop class diagram and paste flow,
    and the shortcut list change to the doc changes (C1, C4, C5).

- Added the unchanged domain classes the actions touch (`CodeNode`, `Integration`, `MethodFlow`,
  `FlowStep`, `BuildUnit`, `Component`, the catalog, `OpenSystem`'s edit lock) to the Core class
  diagram, with a note mapping each domain concept to its class (C2).
- Listed the unchanged members the flows call (`RevertPlanItem`, `PlanChanges`, `CodeMapFor`,
  `code revert`) in the contracts (C3).
- Added `PlanChangeDto.Follows` and the `PlanReverter` change, so the question before a revert
  counts the move's link changes (found while checking the take-back flow against today's code).
- Ctrl+V stays enabled while something is cut and shows Core's reason, while the box menu's Paste
  is grayed out per box. That's the request's answer to OQ1, and it fits the existing split between
  a box menu item and its level command (as with Expand / Collapse and Ctrl+E), so it isn't a
  departure from the conventions (C5).
- Rerun for "as much of the checking as possible on background threads": added D3 and D4. Moved
  `CodeMoveCheckFor` to the snapshot (it had been on the owner thread), added `CodeMoveTargetsFor`,
  `PlannedCodeMoveTargetsFor`, `CodeMoveRefusalOf`, `LoopAfterMove`, `MovePreparation`,
  `CodeCut.Targets` and `FillCutTargets` to the diagrams, contract and flows. Added the new reads to
  the any-thread lists in the Core.Api module doc and the desktop conventions, so running them off
  the UI thread follows the docs rather than departing from them (C4, C5).
- The background check no longer merges the whole plan, so it can miss a refusal only the full
  merge finds (another saved entry clashing with the move). Paste shows `MoveCodeNode`'s refusal as
  an error in that case (`desktop/flows/paste.md`), so nothing wrong is ever applied (C3, C5).
- Rerun to share duplicated code: added D5. The loop rule had two versions (the move's check on a
  moved copy, and `LoopAfterMove` for every target, kept in step by a test), and the saved-link loop
  check walked links a third time. Replaced them with one `CodeMoveVerdictFor` on a counted
  `BuildUnitDependencies` (`WithMove`), plus `CodeMoveLinks`, `CodeMoveVerdict` and one `LinkPaths`
  path finder; dropped `RequireNoBuildUnitLoop`, `LoopIn`, `LoopAfterMove`, the system copy in
  `CodeMoveCheckFor` and the agreement test. Updated the Core class diagram, the check, carry and
  recheck flows, and the Core module doc change (C2, C4, C5).
