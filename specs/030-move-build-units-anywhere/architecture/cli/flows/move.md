# Flow: `build-unit move` with or without a plan (request 2.1, 2.4)

```mermaid
flowchart LR
  Agent([Agent / script]) --> Cmd[build-unit move comp id --to other, --plan optional]
  subgraph Commands[Commands]
    Cmd --> Runner[CommandRunner.Change: open session, plan if given]
    Runner --> Call[IOpenSystem.MoveBuildUnits BuildUnitRef comp,id, other]
  end
  Call --> Core[Core: see core/flows/move-build-units.md]
  Core --> Save[saves straight away]
  Save --> Answer[Answer: build unit in its new component]
  Call -- DomainRuleException --> Fail[rule failure, nothing saved]
```
