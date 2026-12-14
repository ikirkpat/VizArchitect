# API contract: VizArchitect.Core.Api (`IOpenSystem`)

No new members, no request changes. Four DTOs gain one field each. Every new field defaults to
`false`, so existing callers compile unchanged.

## `CodeMapFor` [CHANGED shape]

```text
CodeBoxDto  + IsOutsidePrimaryDiffs bool = false   (plan open: Show Only Diffs with Primarily Nodes would hide it)
(request, other fields and errors unchanged)
```

## `MethodFlowFor` [CHANGED shape]

```text
FlowNodeDto + IsOutsidePrimaryDiffs bool = false   (always equal to IsOutsideDiffs)
(request, other fields and errors unchanged)
```

## `Current` [CHANGED shape]

```text
SystemDto         + IsOutsidePrimaryDiffs bool = false   (the world level's system box)
ExternalSystemDto + IsOutsidePrimaryDiffs bool = false   (the world level's external system boxes)
(rest unchanged)
```

## Used unchanged

```text
OpenPlanId, Changed   Show Only Diffs turns off when OpenPlanId becomes null; levels reload on Changed
```
