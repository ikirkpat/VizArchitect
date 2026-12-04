# System architecture: a package taken out of a group has nothing more to do with it (bug 002)

```mermaid
flowchart LR
  Planner([Planner])
  subgraph Desktop["VizArchitect.App.Desktop (unchanged)"]
    List["Change list + Revert Change"]
  end
  Cli["VizArchitect.App.Cli (unchanged): system show, package-group revert"]
  subgraph CoreMod["VizArchitect.Core"]
    Api["OpenSystemApi (unchanged): RevertPlanItem, PlanChanges, plan statuses"]
    Revert["RevertPlanItemChange (unchanged)"]
    Planned["PlannedSystem [CHANGED]: a membership change is only under the group the package is in now"]
    Tree["PlanChangeTree [CHANGED]: lists a membership change where the package is now"]
  end
  Disk[(plans/<id>.vap)]

  Planner --> List --> Api
  Planner --> Cli --> Api
  Api --> Revert --> Planned
  Api --> Tree --> Planned
  Revert --> Disk
```

Notes:

- **One rule, already in the code:** a package's membership change belongs to the group the package
  is in now (`PlanItemRef.ParentOf` in the shown system), and to no other group. A package in no
  group sits under the system.
- **The fix removes the two places that broke that rule**, both from request 014:
  - `PlannedSystem.FindPlacesHoldingChanges` marked the group a package left as "modified";
  - `PlanChangeTree.TreeParentOf` listed a package in no group under the group it left.
- `EntriesInside`, which Revert Change uses, already follows the rule, so reverting a group leaves a
  package taken out of it alone. It goes back to its request-014 form (the first version of this fix
  had added the group a package left).
- `PlannedSystem.GroupLeftBy`, added by the first version of this fix, goes away: nothing needs the
  group a package left any more.
- `RevertPlanItemChange`, `OpenSystemApi`, the desktop and the CLI don't change.
- No Api signature, data store or file format changes. No endpoints, so no API contract. No new
  module, service or test suite.

## Decisions

None. The rule already exists (`PlanItemRef.ParentOf`); the fix only stops two readers from
overriding it (`docs/architecture/modules/VizArchitect.Core.md`, Planning).

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** Reworked from the user's feedback (2026-12-03): the first version made
reverting a group take back packages taken out of it. C1: flows now cover reverting a group (action
1), seeing a package taken out (action 2) and the ID-change guard (action 3). C4: the Core module
doc's membership sentence is rewritten to the new rule.
