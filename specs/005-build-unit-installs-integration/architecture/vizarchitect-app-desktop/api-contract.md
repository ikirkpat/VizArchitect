# API contract: VizArchitect.Core.Api changes

The app has no HTTP API. This is the C# contract between the app and Core. Unchanged members of
`IOpenSystem` and `ISystemSessions` aren't listed.

```text
IOpenSystem [CHANGED]
  SourcePointsOn(kind: ItemKind) -> IReadOnlyList<SourcePointDto>                 [NEW]
  LinkTargetsFor(componentId: ItemId, buildUnitId: ItemId, sourcePointId: ItemId)
    -> LinkTargetsDto                                                               [NEW]
    throws DomainRuleException   (no such build unit; no such source point; point not on build units)
  AddIntegration(link: IntegrationRef) -> void                                     [NEW]
    throws DomainRuleException   (no such build unit; same build unit; different components;
                                  pair not in pattern; point not on build units; already linked;
                                  would make a loop)
  RemoveIntegration(link: IntegrationRef) -> void                                  [NEW]
    throws DomainRuleException   (no such link)
  Current: SystemDto                                                               [CHANGED: see SystemDto]

SystemDto [CHANGED]
  + Integrations: IReadOnlyList<IntegrationDto>
  (Id, Name, Description, SharedCodeLocation, LastRefreshedAt, Components unchanged)

IntegrationDto [NEW] sealed record
  Link: IntegrationRef
  PatternName: string

IntegrationRef [NEW] readonly record struct
  SourceComponentId: ItemId
  SourceBuildUnitId: ItemId
  SourcePointId: ItemId
  TargetComponentId: ItemId
  TargetBuildUnitId: ItemId
  TargetPointId: ItemId
  PatternId: ItemId

SourcePointDto [NEW] readonly record struct
  Id: ItemId
  Name: string
  Icon: IntegrationIcon

LinkTargetsDto [NEW] sealed record
  Pairs: IReadOnlyList<LinkPairDto>
  Targets: IReadOnlyDictionary<ItemId, LinkTargetDto>      // every build unit in the source's component except the source

LinkPairDto [NEW] readonly record struct
  PatternId: ItemId
  PatternName: string
  TargetPointId: ItemId
  TargetPointName: string
  TargetPointIcon: IntegrationIcon

LinkTargetDto [NEW] readonly record struct
  Pair: LinkPairDto?                                      // set when it can be the target
  RefusedReason: string?                                  // set when it can't

ItemIdChange, OpenSystemChangedEventArgs                  [unchanged; ItemKind now from Domain.Common]

VizArchitect.Domain.Common [CHANGED]
  ItemKind { Component, BuildUnit }                       [MOVED from Core.Api]
  IntegrationIcon { Package }                             [NEW]
```
