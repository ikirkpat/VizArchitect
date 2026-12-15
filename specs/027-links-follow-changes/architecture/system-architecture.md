# System architecture: Links follow removals and signature changes

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop unchanged]
    DMap[map, lines, method flows, Show Removed, Show Only Diffs, change list: read plan status from DTOs]
  end
  subgraph Cli[VizArchitect.App.Cli unchanged]
    CRead[map / flow / link output: planStatus from DTOs]
  end
  subgraph Api[VizArchitect.Core.Api unchanged]
    Dtos[PlanStatusDto on boxes, lines, flow nodes]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    OS[Editing/OpenSystem: builds PlannedView with the signature rule CHANGED]
    Ports[Editing/OpenSystemPorts + PlanningHelp CHANGED]
    Merge[Planning/OverlayMerge.Build + signature rule CHANGED]
    PS[Planning/PlannedSystem.StatusOf: removed by target / used member, marked, ripple-up CHANGED]
    CF[Planning/ChangeFollowers NEW]
    SR[Planning/SignatureRule NEW]
    Help[Planning/PlanningHelpFinder unchanged]
    Tree[Planning/PlanChangeTree unchanged: lists causes only]
    DI[ApiAdapters/ServiceCollectionExtensions.PortsFrom CHANGED]
  end
  subgraph Port[VizArchitect.CodePort CHANGED]
    CDF[CodeDetailField + IsSignature CHANGED]
  end
  subgraph Net[VizArchitect.CodePort.Net CHANGED]
    CS[CSharpPlanningHelp: parameters, returnType are signature CHANGED]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  DI --> Ports --> OS --> Merge --> PS
  PS --> CF --> SR --> Help --> CS
  CS --> CDF
  Tree --> PS
```

No new services, projects, data stores or test projects. The plan file doesn't change: nothing new
is saved.

**Nuances**

- **Worked out when read (D1).** What follows a change is never saved. `PlannedSystem` builds
  `ChangeFollowers` once, lazily, from its applied entries and its shown system, the same way it
  works out links out of a removed item and links a move took along. So:
  - reverting a removal or a member's change drops its entry, and everything that followed it goes
    with it (request 4, 6.3);
  - editing a member back to how it is in the code already drops its signature fields
    (`PlanEditor.FoldEdit`), so its marks go (6.3);
  - a caller found by a later code refresh, or a link added after the removal, is covered on the
    next read.
- **Removed with the node (request 2).** `WholeStatusOf` already walks a link's source and
  everything holding it. It now also walks its **target** and everything holding that, and a flow
  step's **used member** (resolved through `ShownPlaceOf`, since the plan may have renamed or moved
  it) and everything holding that. Any removed one → `Removed`. This covers every kind of link
  (calls, inherits, implements, saved links, source and package references): they're all links
  with two ends. The order stays: the item's own entry first (removed or added), then the source
  chain, then the target or used member chain. So a link the plan adds into a removed item stays
  new, as a link the plan adds out of a removed item does today.
- **Marked by a signature change (request 6, 7).** A member's change is a signature change when
  `SignatureRule` (D2) finds a signature field in it: `id`, `name`, `kindLabel`, or a `detail.`
  field the member's language marks `IsSignature` (C#: `parameters`, `returnType`). The links
  ending at that member (by its place in the shown system, since `EditPlannedCodeNode` re-points
  link ends on a key change), each link's source (the caller), and each flow step whose used
  member is that member get `Modified`. Only when their own status isn't new or removed: an added
  or removed one keeps that (6.2, 7). A caller with its own change keeps its own statuses and gains
  `Modified` beside them (7.2).
- **Ripple-up (request 7).** Each follower ripples `Modified` up to everything holding it, as an
  explicit change does: a removed or marked link's source, a removed or marked step's member, and a
  marked caller's type, namespace, build unit and component. So Show Only Diffs, Expand Diffs and
  the change counts pick them up.
- **Not listed (request 4, 7.2, 8).** `PlanChangeTree` lists `ChangedPlaces` (the entries) and the
  links a move took along. Followers aren't in either, so the change list shows only the cause, and
  revert only offers the cause.
- **Signature help (D2).** `SignatureRule.For(PlanningHelpFinder?)` looks up the member's build
  unit's language adapter help (`HelpFor`) and its member kind's detail fields. A package's code has
  no planning help, so only `id`, `name` and `kindLabel` count there. The help reaches the open
  plan's `PlannedSystem` through `OpenSystemPorts.PlanningHelp` (wired in `PortsFrom`) and
  `OpenSystem`, its only reader of statuses. `SetPlanEntryChange` and `RevertPlanItemChange`
  build planned systems only to fold edits, never read statuses, and keep the default
  (`SignatureRule.NamesOnly`).
- **Outside a plan (request 2.1).** Unchanged: removing a component, build unit or external system
  already removes its links.
- **Command-line app (request 9).** Every map, flow and link read already reports `planStatus` from
  `StatusOf`, so agents see the same removals and marks with no CLI code change.
- **Cost.** `ChangeFollowers` makes one pass over `Shown.AllLinks()` and every method flow's steps
  per planned system, cached for its life (a planned view never changes once built), the same cost
  `FollowedLinkPlaces` pays when a plan moves code. Statuses stay per item and cached.

## Actions and their flows

| Request action | Flow |
|---|---|
| 1, 2, 4 Remove a node, its connections and flow steps follow, revert | [core/flows/remove-node.md](core/flows/remove-node.md) |
| 5, 6, 7 Change a member's signature, links, callers and steps get marked | [core/flows/change-signature.md](core/flows/change-signature.md) |
| 3, 8, 9 See removals and marks (map, flows, change list, command-line app) | [core/flows/read-statuses.md](core/flows/read-statuses.md) |

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Are the removals and marks that follow a change worked out when read, or saved in the plan? | [follow-marks](decisions/follow-marks/question.md) | Decided: A. Work it out when read |
| D2 | How does Core know which member fields are its signature? | [signature-fields](decisions/signature-fields/question.md) | Decided: B. The adapter says |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: D2's write-up first had `PlannedSystem` reach the planning help directly. It
now gets it through `OpenSystemPorts` (the record for what an open system reads from outside) and
an optional `SignatureRule` on `OverlayMerge.Build`, since `OpenSystem` builds the planned view
and the API layer can't reach it (C5). Added `CodeDetailField` and `PlanningHelpFinder` to the class
diagram (C2). Added the CodePort and CodePort.Net module doc lines and the Core module doc's
test notes to the doc changes (C4). No endpoint changes, so there's no API contract, and none of the flows names one (C3).
