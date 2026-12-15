# System architecture: Expand Diffs, Expand Diffs From Here, Hide Everything Else

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    VMenu[View → Diffs → Expand Diffs NEW]
    BMenu[box menu, one or several selected: Expand Diffs From Here NEW, Hide Everything Else NEW]
    Level[MapLevelViewModel: asks Core to open diffs, keeps what's shown, fits; hides everything else CHANGED]
    Keep[DiffOpenings, EverythingElse NEW pure helpers]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Req[CodeMapRequest + OpenDiffs CHANGED]
    Open[DiffOpeningRequest NEW]
    Dto[CodeMapDto + OpenedDiffs CHANGED]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Api2[OpenSystemApi.CodeMapFor CHANGED]
    Opening[Planning/DiffOpening NEW: open, rebuild, repeat]
    Trace[CodeMaps/ConnectionTrace NEW: branches, cut after the last diff]
    Index[CodeMaps/CodeIndex + links by node CHANGED]
    Builder[CodeMapBuilder unchanged]
  end
  Cli[VizArchitect.App.Cli unchanged]
  VMenu --> Level
  BMenu --> Level
  Level --> Keep
  Level --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Api2 --> Opening --> Builder
  Opening --> Trace --> Index
```

No new services, projects, data stores or test projects. Nothing is saved.

**Nuances**

- **Core opens, the desktop drops (D1).** A level asks `CodeMapFor` with its usual request plus
  `OpenDiffs`. Core builds the map, opens every closed diff box that has contents (for From Here,
  only boxes holding something reached), builds again, and repeats until none is left. It answers
  the map with `OpenedDiffs`, the boxes it opened. The desktop runs its own hiding rules over that
  map (Hide's list, Show Only Diffs, Show Removed, each minus what was brought back) and keeps an
  opened box only when it's shown, every box around it is shown and kept, and at least one box
  inside it is shown (request 2.1.3). Kept boxes join the level's open list. If it dropped none,
  the map Core sent is applied as is; otherwise the level reloads normally. Then the map fits the
  level (2.6, 5.3).
- **Same as opening by hand.** Core opens with `CodeMapBuilder` and the request's View toggles, so
  each box shows what it would if opened by hand, and boxes the toggles leave off are never seen.
  Members can't open; method flows aren't touched (2.1.1). Nothing is closed: the open list only
  grows (2.3).
- **The trace (5.1, Q5, Q6, Q11, Q16–Q20).** `ConnectionTrace` starts from each starting box's item
  and every node inside it (a build unit: itself and all its code). These always count, changed or
  not. From them it follows **branches**: one walk down (a link's source to its target: what it
  calls, inherits from, implements, or a build unit's link to another) and one walk up (target to
  source). A branch never turns around. Code links go node to node; links between build units
  (saved links and source references) go build unit to build unit. An item a branch reaches counts
  only when the same walk, going on from it the same way, reaches a diff item (it may be that item
  itself), so each branch is cut after its last diff and a branch with no diff counts for nothing.
  `DiffOpening` tells the trace which items are diffs with a function (`isDiff`, from
  `PlannedSystem.StatusOf` and `DiffFocus.IsDiff`), the way `CodeMapBuilder` hands `LineTally` a
  link status function. A starting box that isn't a diff works the same way (5.1.4). Reaching a
  node doesn't reach the box around it, and reaching a build unit doesn't reach its code. Hidden and closed boxes don't
  matter to it; the desktop's "shown only" rule applies afterwards. A box "holds something reached"
  when it is a reached item, holds a reached node, or (a component's or package group's box) holds a
  reached build unit or package.
- **Starting boxes.** Expand Diffs From Here and Hide Everything Else go on build units, namespaces,
  code folders, code files, types and members of the system's own code (`MapBoxViewModel.IsSystemCode`:
  a build unit's box, or a node box whose owner is a build unit). Not packages, package groups,
  their contents, component context boxes, or flow nodes (Q9, Q15). With several selected, they act
  on the shown selected boxes that qualify and ignore the rest (Q13).
- **Hide Everything Else is desktop only.** It keeps the qualifying selected boxes, every box
  around them and every box inside them, and puts each other top-most box into Hide's list (as Hide
  does, dropping it from the brought-back sets). Lines go with their boxes. Available with or
  without a plan; the map doesn't move (8, Q12, Q14).
- **Availability.** Expand Diffs is greyed out unless the level opens boxes in place (component and
  code levels) and a plan is open; the Diffs submenu itself is shown only with a plan. Expand Diffs
  From Here is in the box menu only while a plan is open (Q10).
- **Read only.** All three only read and change screen state, so they work while another app holds
  the edit lock.
- **Command-line app.** Unchanged (request 11).

## Actions and their flows

| Request action | Flow |
|---|---|
| 1, 2, 3 Expand Diffs | [desktop/flows/expand-diffs.md](desktop/flows/expand-diffs.md), [core/flows/open-diffs-read.md](core/flows/open-diffs-read.md) |
| 4, 5, 6 Expand Diffs From Here | [desktop/flows/expand-diffs-from-here.md](desktop/flows/expand-diffs-from-here.md), [core/flows/open-diffs-read.md](core/flows/open-diffs-read.md) |
| 7, 8, 9 Hide Everything Else, and bringing boxes back | [desktop/flows/hide-everything-else.md](desktop/flows/hide-everything-else.md) |
| 10 Focus on a call stack | [desktop/flows/focus-call-stack.md](desktop/flows/focus-call-stack.md) |
| 11 Command-line app | no change |

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Who works out which boxes Expand Diffs and Expand Diffs From Here open? | [opening-diffs](decisions/opening-diffs/question.md) | Decided: A. Core opens, desktop drops |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: two product questions found while designing (which package boxes get the
items, Q15; how far a build-unit link reaches, Q16) were asked and recorded in `request.md`.
Added the focus-on-a-call-stack flow (C1). Moved the desktop's walk of the opened map into the
background read, over a copy of the hiding state (C5). Added the Core module doc's test classes and the
Core.Api doc's failure and fakes notes to the doc changes (C4).

**Revised after the request's non-diff tweak (Q17–Q20, added after implementation).** Only the
trace changes: `ConnectionTrace.From` takes `isDiff` and follows one-way branches cut after their
last diff, instead of the whole chain both ways; `DiffOpening` builds `isDiff`. No endpoint, DTO,
desktop or decision change. Checked again: the From Here flows and the Core class diagram show the
new trace (C1, C2); the doc changes now also replace the trace text already in the Core module doc
and the desktop conventions (C4); passing a status function follows `LineTally`'s precedent, so
it's not a decision (C5, C6).
