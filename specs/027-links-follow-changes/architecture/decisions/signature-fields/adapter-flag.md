# D2 option B: The adapter says

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `CodeDetailField.cs` CHANGED | Adds `bool IsSignature`. |
| Adapters | `CodePort.Net/CSharpPlanningHelp.cs` CHANGED | `parameters` and `returnType` set `IsSignature: true`. |
| Core, Planning | `Planning/SignatureRule.cs` NEW | Whether a member's `Changed` entry touches its signature: `id`, `name`, `kindLabel`, or a `detail.` field whose `CodeDetailField.IsSignature` is set in the member's build unit's help (`PlanningHelpFinder.HelpFor` its language adapter ID; a package's code gets plain help, which has no details). `SignatureRule.NamesOnly` (no help) counts `id`, `name` and `kindLabel` only. |
| Core, Planning | `Planning/OverlayMerge.cs`, `Planning/PlannedSystem.cs` CHANGED | `Build` takes an optional `SignatureRule` (default `NamesOnly`) and hands it to `PlannedSystem`, which hands it to `ChangeFollowers` (D1). |
| Core, Editing | `Editing/OpenSystemPorts.cs` CHANGED | Adds `PlanningHelpFinder? PlanningHelp` (null: no language help). |
| Core, Editing | `Editing/OpenSystem.cs` CHANGED | Builds `PlannedView` with `SignatureRule.For(ports.PlanningHelp)`. The other `OverlayMerge.Build` calls (`SetPlanEntryChange`, `RevertPlanItemChange`) fold edits and never read statuses, so they keep the default. |
| Core, ApiAdapters | `ApiAdapters/ServiceCollectionExtensions.cs` CHANGED | `PortsFrom` puts the registered `PlanningHelpFinder` into the ports. |

## API contract change

None (the port changes; `PlanningHelpDto` may carry the flag but needn't).

## Trade-offs

- ✅ Exact for any future adapter.
- ⚠️ Port change, adapter change, and the open system's ports carry the planning help.
- ⚠️ Same result as A today.

## Shape

```mermaid
classDiagram
  class CodeDetailField {
    +Name
    +Label
    +IsList
    +IsSignature NEW
  }
  class ICodePlanningHelp {
    +Help CodePlanningInfo
  }
  class PlanningHelpFinder
  class SignatureRule {
    <<NEW>>
  }
  class ChangeFollowers {
    <<NEW>>
  }
  ChangeFollowers --> SignatureRule
  SignatureRule --> PlanningHelpFinder
  PlanningHelpFinder --> ICodePlanningHelp
  ICodePlanningHelp --> CodeDetailField
```

```mermaid
flowchart LR
  subgraph Planning
    F[ChangeFollowers] --> R[SignatureRule] --> H[PlanningHelpFinder: help for the member's build unit]
    H --> G{changed field is id/name/kindLabel or a detail with IsSignature?}
  end
  subgraph Adapter
    C[CSharpPlanningHelp: parameters, returnType IsSignature]
  end
  H --> C
```
