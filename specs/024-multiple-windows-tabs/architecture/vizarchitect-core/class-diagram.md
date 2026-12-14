# Core class diagram (VizArchitect.Core, Core.Api, CodePort, CodePort.Net)

```mermaid
classDiagram
  direction LR

  class ICodeAdapter {
    <<interface>>
    CodePort
    NaturalGrouping : CodeGrouping [NEW]
  }
  class CSharpCodeAdapter {
    CodePort.Net
    NaturalGrouping => Namespace [NEW]
  }
  class IOpenSystem {
    <<interface>>
    Core.Api
    CodeMapFor(CodeMapRequest) [CHANGED]
    MethodFlowFor(MethodFlowRequest) [CHANGED]
    Find(FindRequest) [CHANGED]
    ThreadsOn(ThreadViewRef) [CHANGED]
    ThreadList(grouping) [CHANGED]
    SetCodeGrouping() [REMOVED]
  }
  class SystemDto {
    CodeGrouping [REMOVED]
    StartingGrouping [NEW]
  }
  class CodeMapRequest { Grouping [NEW] }
  class MethodFlowRequest { Grouping [NEW] }
  class FindRequest { Grouping [NEW] }
  class ThreadViewRef { Grouping [NEW] }
  class OpenSystemApi {
    [CHANGED]
    passes each request's grouping on
  }
  class SoftwareSystem {
    [CHANGED]
    CodeGrouping [REMOVED]
    SetCodeGrouping() [REMOVED]
  }
  class NaturalGroupings {
    [NEW]
    from IEnumerable~ICodeAdapter~
    For(system, owner)
  }
  class StartingGrouping {
    [NEW]
    Of(system, adapters)
  }
  class CodeMapBuilder { query.Grouping }
  class ItemFinder { [CHANGED] request grouping }
  class ThreadResolver { [CHANGED] view grouping }
  class CodePaths { grouping parameter }
  class CodeNodeEntry { [CHANGED] Parent from natural grouping }
  class OverlayMerge { [CHANGED] HasNodeNamedLike: either parent }
  class PlanItemRef { [CHANGED] CodeParentOf: natural grouping }
  class SetCodeGroupingChange { [REMOVED] }
  class SystemFileDocument { CodeGrouping [REMOVED] }
  class JsonSystemFolderStore { [CHANGED] no codeGrouping read or write }
  class CodeGrouping { <<enum>> Domain.Common: Namespace, Folder }

  OpenSystemApi ..|> IOpenSystem
  CSharpCodeAdapter ..|> ICodeAdapter
  OpenSystemApi --> CodeMapRequest
  OpenSystemApi --> FindRequest
  OpenSystemApi --> MethodFlowRequest
  OpenSystemApi --> ThreadViewRef
  OpenSystemApi --> StartingGrouping
  OpenSystemApi --> CodeMapBuilder
  OpenSystemApi --> ItemFinder
  OpenSystemApi --> ThreadResolver
  CodeMapBuilder --> CodePaths
  StartingGrouping --> NaturalGroupings
  NaturalGroupings --> ICodeAdapter
  NaturalGroupings --> SoftwareSystem : build unit's adapter ID
  CodeNodeEntry --> NaturalGroupings
  OverlayMerge --> NaturalGroupings
  PlanItemRef --> NaturalGroupings
  OpenSystemApi --> NaturalGroupings
  JsonSystemFolderStore --> SystemFileDocument
  SystemDto --> CodeGrouping
```

Notes:

- `NaturalGroupings` is built from the `IEnumerable<ICodeAdapter>` Core already gets in
  `SystemSessionsApi`, and handed to the open system. `For(system, owner)` reads the build unit's
  language adapter ID and returns that adapter's grouping. A package owner is always by namespace
  (as `CodeIndex.GroupingFor` does now), and so is an unknown adapter. It's a Core class, not a
  `SoftwareSystem` method, so the domain model doesn't depend on the port.
- `ChangeAction.GroupingSet` (Domain.Common) and its toast text go with `SetCodeGroupingChange`.
- `CodeIndex` is unchanged: it already takes a grouping per call.
