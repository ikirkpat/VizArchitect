# System architecture: reverting a package group takes back every change under it (bug 002)

```mermaid
flowchart LR
  Planner([Planner])
  subgraph Desktop["VizArchitect.App.Desktop (unchanged)"]
    List["Change list + Revert Change"]
  end
  Cli["VizArchitect.App.Cli (unchanged): package-group revert"]
  subgraph CoreMod["VizArchitect.Core"]
    Api["OpenSystemApi (unchanged): RevertPlanItem, PlanChanges, plan statuses"]
    Revert["RevertPlanItemChange (unchanged)"]
    Planned["PlannedSystem [CHANGED]: GroupLeftBy [NEW], one rule for 'under a group'"]
    Tree["PlanChangeTree [CHANGED]: asks PlannedSystem"]
  end
  Disk[(plans/<id>.vap)]

  Planner --> List --> Api
  Planner --> Cli --> Api
  Api --> Revert --> Planned
  Api --> Tree --> Planned
  Revert --> Disk
```

Notes:

- **The fix is one rule in one place.** `PlannedSystem.GroupLeftBy(place)` gives, for a package
  membership change, the shown place of the group the package was in in the actual state. It's null
  when the package is still in that group, or the group isn't shown. The group is found through the
  plan's renames (`ShownPlaceOf`), so a group the plan gives a new ID still matches.
- **Three readers use that rule**, so they can't disagree again:
  - `EntriesInside`: an entry is also inside the group its package left, so Revert Change on that
    group takes it back;
  - `FindPlacesHoldingChanges`: the group a package left is "modified", by its shown ID;
  - `PlanChangeTree.TreeParentOf`: a package in no group now is listed under the group it left.
- A package moved from group A to group B stays listed under B (a change has one place in the
  list), but it counts as a change under A too: A is "modified", and reverting A takes the move back.
  That follows the request: each package the plan takes out of a group is under that group.
- `RevertPlanItemChange`, `OpenSystemApi`, the desktop and the CLI don't change: they already go
  through `EntriesInside` and `PlanChanges`, so the desktop's "how many changes" question and the
  CLI's `package-group revert` get the fix for free.
- No Api signature, data store or file format changes. No endpoints, so no API contract. No new
  module, service or test suite.

## Decisions

None. The rule belongs in `PlannedSystem`, which already owns "what's inside an item" and plan
statuses (`docs/architecture/modules/VizArchitect.Core.md`, Planning); no other option follows the
conventions without duplicating the rule.

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** C1: added a flow for request action 3 (reverting an ID change leaves no
package naming the new ID), which already works, so it's a guard flow. C4: added the Core module
doc line about membership changes counting under the group they left.
