# API contract: VizArchitect.Core.Api changes

The app has no HTTP API. This is the C# contract between the app and Core. Unchanged members of
`IOpenSystem` and `ISystemSessions` aren't listed.

```text
IOpenSystem [CHANGED]
  AddExternalSystem(id: ItemId, name: string, description: string?) -> void          [NEW]
    throws DomainRuleException   (name blank; ID or name used by another external system
                                  or by the open system)
  EditExternalSystem(currentId: ItemId, id: ItemId, name: string, description: string?) -> void
                                                                                       [NEW]
    throws DomainRuleException   (no such external system; name blank; ID or name used)
  RemoveExternalSystem(id: ItemId) -> void                                             [NEW]
    throws DomainRuleException   (no such external system)
  LinkTargetsFor(source: LinkEndRef, sourcePointId: ItemId) -> LinkTargetsDto         [CHANGED]
    (was LinkTargetsFor(componentId, buildUnitId, sourcePointId))
    Targets keyed by build unit ID (build unit source) or system ID (system source)
    throws DomainRuleException   (no such item or source point; point not on the item's kind)
  AddIntegration(link: IntegrationRef) -> void                                         [CHANGED]
    throws DomainRuleException   (+ ends on different levels; point not on the end's kind)
  EditSystemDetails(id: ItemId, name: string, description: string?) -> void           [CHANGED]
    throws DomainRuleException   (+ ID or name used by an external system)
  SourcePointsOn(kind: ItemKind)        unchanged signature; System / ExternalSystem now return
                                        "system dependency"
  RemoveIntegration(link: IntegrationRef)   unchanged signature
  Current: SystemDto                                                                   [CHANGED]

SystemDto [CHANGED]
  + ExternalSystems: IReadOnlyList<ExternalSystemDto>
  (Id, Name, Description, SharedCodeLocation, LastRefreshedAt, Components, Integrations unchanged)

ExternalSystemDto [NEW] sealed record
  Id: ItemId
  Name: string
  Description: string?

LinkEndRef [NEW] readonly record struct
  Kind: ItemKind
  ComponentId: ItemId?
  Id: ItemId
  static ForBuildUnit(componentId: ItemId, id: ItemId)
  static ForSystem(id: ItemId)
  static ForExternalSystem(id: ItemId)

IntegrationRef [CHANGED] readonly record struct
  Source: LinkEndRef          (was SourceComponentId, SourceBuildUnitId)
  SourcePointId: ItemId
  Target: LinkEndRef          (was TargetComponentId, TargetBuildUnitId)
  TargetPointId: ItemId
  PatternId: ItemId

ItemIdChange [CHANGED]   same fields; Kind may now be System or ExternalSystem
                         (ComponentId null for both)
```

## Domain.Common

```text
ItemKind [CHANGED]          + System, + ExternalSystem
IntegrationIcon [CHANGED]   + Arrow
```
