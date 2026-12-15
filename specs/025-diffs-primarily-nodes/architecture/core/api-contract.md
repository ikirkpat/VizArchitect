# API contract: VizArchitect.Core.Api (`IOpenSystem`)

No new members, no request changes. The four box DTOs swap their two marks for one `DiffMarks`
value (D2), and `CodeLineDto` gains one flag. Every new field has a default, so callers that don't
set them compile unchanged.

## `DiffMarksDto` [NEW]

```text
readonly record struct DiffMarksDto(
  Outside bool,                     Show Only Diffs hides it
  OutsidePrimary bool,              ... with Primarily Nodes on
  OutsideLessRemoved bool,          ... with Show Removed off
  OutsidePrimaryLessRemoved bool)   ... with Primarily Nodes on and Show Removed off
  IsOutside(primarilyNodes bool, showRemoved bool) bool
default: all false (no plan open)
```

## `CodeMapFor` [CHANGED shape]

```text
CodeBoxDto  - IsOutsideDiffs bool          [REMOVED]
            - IsOutsidePrimaryDiffs bool   [REMOVED]
            + DiffMarks DiffMarksDto = default
CodeLineDto + IsWhollyRemoved bool = false   (every link it stands for is removed)
(request, other fields and errors unchanged)
```

## `MethodFlowFor` [CHANGED shape]

```text
FlowNodeDto - IsOutsideDiffs, IsOutsidePrimaryDiffs   [REMOVED]
            + DiffMarks DiffMarksDto = default        (primary answers equal the plain ones)
(request, other fields and errors unchanged)
```

## `Current` [CHANGED shape]

```text
SystemDto         - IsOutsideDiffs, IsOutsidePrimaryDiffs   [REMOVED]
                  + DiffMarks DiffMarksDto = default        (the world level's system box)
ExternalSystemDto - IsOutsideDiffs, IsOutsidePrimaryDiffs   [REMOVED]
                  + DiffMarks DiffMarksDto = default        (the world level's external system boxes)
(rest unchanged)
```

## Used unchanged

```text
OpenPlanId, Changed            Show Only Diffs turns off when OpenPlanId becomes null; levels reload on Changed
PlanStatusDto on boxes/lines   Removed status hides boxes and hand-made lines while Show Removed is off
CodeMapRequest.DiffsOnly       command-line diffs-only read, still today's kept set
```
