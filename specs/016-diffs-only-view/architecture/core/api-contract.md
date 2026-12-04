# API contract: VizArchitect.Core.Api (`IOpenSystem`)

No new members. Two reads change; four DTOs gain fields. Every new field defaults so existing
callers compile unchanged.

## `CodeMapFor` [CHANGED] (read, any thread)

```text
CodeMapDto CodeMapFor(CodeMapRequest request)
CodeMapRequest + DiffsOnly bool = false   (true: leave out boxes outside the diffs and their lines)
CodeBoxDto     + IsOutsideDiffs bool = false       (plan open: Diffs Only would hide it)
               + HasLeftOutNeighbors bool = false  (DiffsOnly: a line joins it to a left-out box)
throws: DomainRuleException + "Diffs only needs an open plan." (DiffsOnly with no plan open)
(rest unchanged)
```

## `MethodFlowFor` [CHANGED] (read, any thread)

```text
MethodFlowDto MethodFlowFor(MethodFlowRequest request)
MethodFlowRequest + DiffsOnly bool = false
FlowNodeDto       + IsOutsideDiffs bool = false, + HasLeftOutNeighbors bool = false
  DiffsOnly: outside nodes are left out of Branches; a class box with no node left is left out
throws: DomainRuleException + "Diffs only needs an open plan."
(rest unchanged)
```

## `Current` [CHANGED shapes]

```text
SystemDto         + IsOutsideDiffs bool = false   (the world level's system box)
ExternalSystemDto + IsOutsideDiffs bool = false   (the world level's external system boxes)
(rest unchanged)
```

## Used unchanged

```text
OpenPlanId, OpenPlan, ClosePlan   the desktop turns Diffs Only off when OpenPlanId becomes null
Changed                           levels reload; marks follow the plan as it is now
```
