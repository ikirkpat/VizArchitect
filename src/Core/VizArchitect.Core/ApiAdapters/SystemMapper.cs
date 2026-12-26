using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Turns Core's domain into the DTOs <c>VizArchitect.Core.Api</c> hands to front ends.
/// </summary>
public static class SystemMapper
{
  /// <summary>
  /// The system, its components, their build units, its external systems and packages, and the
  /// links between them, as DTOs.
  /// </summary>
  /// <param name="system">The system.</param>
  /// <param name="markedNew">The build units marked "new" this session.</param>
  /// <param name="naturalGroupings">How each language groups its code, for the starting grouping.</param>
  /// <param name="planned">
  /// The open plan's view of the system, whose statuses each item carries, and from which the
  /// system and its external systems are marked when Diffs Only would hide them; null with no plan open.
  /// </param>
  /// <param name="codeArtifactsFolder">
  /// The folder on this machine its code artifacts are saved in, or null when they're in its files.
  /// </param>
  /// <param name="proposedCodeArtifactsFolder">
  /// The folder on this machine its code artifacts would be saved in if they were kept here.
  /// </param>
  public static SystemDto ToDto(
    SoftwareSystem system,
    IReadOnlyCollection<BuildUnitKey> markedNew,
    NaturalGroupings naturalGroupings,
    PlannedSystem? planned = null,
    string? codeArtifactsFolder = null,
    string? proposedCodeArtifactsFolder = null)
  {
    List<ComponentDto> components = system.Components
      .Select(component => ToDto(component, markedNew, planned))
      .ToList();

    List<IntegrationDto> integrations = system.Integrations.Select(link => ToDto(link, planned)).ToList();
    DiffFocusResult<ItemId>? focus = null;
    if (planned is not null)
    {
      focus = DiffFocus.ForWorld(system, planned);
    }

    List<ExternalSystemDto> externalSystems = system.ExternalSystems.Select(externalSystem => ToDto(externalSystem, planned, focus)).ToList();
    List<ExternalPackageDto> externalPackages = system.ExternalPackages.Select(package => ToDto(package, system, planned)).ToList();
    List<PackageGroupDto> packageGroups = system.PackageGroups.Select(group => ToDto(group, planned)).ToList();
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForSystem(system.Id));
    DiffMarksDto diffMarks = focus?.MarksOf(system.Id) ?? default;
    CodeGrouping startingGrouping = StartingGrouping.Of(system, naturalGroupings);
    bool hasNoCodeArtifacts = system.Components
      .SelectMany(component => component.BuildUnits)
      .All(buildUnit => buildUnit.Code is null);

    return new SystemDto(
      system.Id,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      system.LastRefreshedAt,
      components,
      integrations,
      externalSystems,
      externalPackages,
      packageGroups,
      RegionMapper.ToDtos(system, planned),
      startingGrouping,
      status,
      diffMarks,
      system.CodeArtifactsStorage,
      codeArtifactsFolder,
      hasNoCodeArtifacts,
      proposedCodeArtifactsFolder);
  }

  /// <summary>
  /// A build unit an Api ref names, in Core's terms.
  /// </summary>
  public static BuildUnitKey ToDomain(BuildUnitRef buildUnit) => new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id);

  /// <summary>
  /// A source integration point, as a DTO.
  /// </summary>
  public static SourcePointDto ToDto(SourceIntegrationPoint point)
  {
    return new SourcePointDto(point.Id, point.Name, point.Icon);
  }

  /// <summary>
  /// What a link being drawn can reach, as a DTO.
  /// </summary>
  public static LinkTargetsDto ToDto(LinkTargets targets)
  {
    List<LinkPairDto> pairs = targets.Pairs.Select(ToDto).ToList();
    Dictionary<ItemId, LinkTargetDto> verdicts = targets.Verdicts.ToDictionary(
      verdict => verdict.Key,
      verdict => ToDto(verdict.Value));

    Dictionary<CodeBoxRef, LinkTargetDto>? codeVerdicts = targets.CodeVerdicts?.ToDictionary(
      verdict => new CodeBoxRef(ToRef(verdict.Key.CodeOwner!), verdict.Key.CodeKey!),
      verdict => ToDto(verdict.Value));

    return new LinkTargetsDto(pairs, verdicts, codeVerdicts);
  }

  /// <summary>
  /// The link an <see cref="IntegrationRef"/> names, in Core's terms.
  /// </summary>
  public static Integration ToDomain(IntegrationRef link)
  {
    LinkEnd source = ToDomain(link.Source);
    LinkEnd target = ToDomain(link.Target);
    return new Integration(source, link.SourcePointId, target, link.TargetPointId, link.PatternId);
  }

  /// <summary>
  /// The link end a <see cref="LinkEndRef"/> names, in Core's terms.
  /// </summary>
  public static LinkEnd ToDomain(LinkEndRef end)
  {
    switch (end.Kind)
    {
      case ItemKind.System:
        return LinkEnd.ForSystem(end.Id!);
      case ItemKind.ExternalSystem:
        return LinkEnd.ForExternalSystem(end.Id!);
      case ItemKind.Region:
        return LinkEnd.ForRegion(end.Id!);
      case ItemKind.Type:
      case ItemKind.Member:
        return CodeEndOf(end);
      default:
        return LinkEnd.ForBuildUnit(end.ComponentId!, end.Id!);
    }
  }

  /// <summary>
  /// The code owner a <see cref="CodeOwnerRef"/> names, in Core's terms.
  /// </summary>
  public static CodeOwner ToDomain(CodeOwnerRef owner)
  {
    if (owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    }

    if (owner.ComponentId is ItemId componentId)
    {
      return CodeOwner.ForComponent(componentId);
    }

    if (owner.PackageGroupId is ItemId groupId)
    {
      return CodeOwner.ForPackageGroup(groupId);
    }

    if (owner.RegionId is ItemId regionId)
    {
      return CodeOwner.ForRegion(regionId);
    }

    if (owner.ExternalSystemId is ItemId externalSystemId)
    {
      return CodeOwner.ForExternalSystem(externalSystemId);
    }

    if (owner.SystemId is ItemId systemId)
    {
      return CodeOwner.ForSystem(systemId);
    }

    return CodeOwner.ForPackage(owner.PackageKey!);
  }

  /// <summary>
  /// The home level a map scope names, for a package group or region; null for no scope.
  /// </summary>
  public static MapLevelKey? ToHome(CodeScopeRef? scope) => scope is CodeScopeRef shown ? ToLevel(shown) : null;

  /// <summary>
  /// The map level a scope names, in Core's terms.
  /// </summary>
  public static MapLevelKey ToLevel(CodeScopeRef scope)
  {
    if (scope.IsWorld)
    {
      return MapLevelKey.ForWorld();
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return MapLevelKey.ForComponent(componentId);
    }

    if (scope.Box is CodeBoxRef box)
    {
      return MapLevelKey.ForBox(ToDomain(box.Owner), box.Key);
    }

    return MapLevelKey.ForSystem();
  }

  /// <summary>
  /// A map level, as the Api names it.
  /// </summary>
  public static CodeScopeRef ToScope(MapLevelKey level)
  {
    if (level.IsWorld)
    {
      return CodeScopeRef.ForWorld();
    }

    if (level.ComponentId is not null)
    {
      return CodeScopeRef.ForComponent(level.ComponentId);
    }

    if (level.Owner is not null)
    {
      return CodeScopeRef.ForBox(new CodeBoxRef(ToRef(level.Owner), level.Key));
    }

    return CodeScopeRef.ForSystem();
  }

  /// <summary>
  /// A code owner, as the Api names it.
  /// </summary>
  public static CodeOwnerRef ToRef(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return CodeOwnerRef.ForBuildUnit(owner.ComponentId!, owner.BuildUnitId!);
    }

    if (owner.IsComponent)
    {
      return CodeOwnerRef.ForComponent(owner.ComponentId!);
    }

    if (owner.IsPackageGroup)
    {
      return CodeOwnerRef.ForPackageGroup(owner.PackageGroupId!);
    }

    if (owner.IsRegion)
    {
      return CodeOwnerRef.ForRegion(owner.RegionId!);
    }

    if (owner.IsExternalSystem)
    {
      return CodeOwnerRef.ForExternalSystem(owner.ExternalSystemId!);
    }

    if (owner.IsSystem)
    {
      return CodeOwnerRef.ForSystem(owner.SystemId!);
    }

    return CodeOwnerRef.ForPackage(owner.PackageKey!);
  }

  /// <summary>
  /// Who holds the open system's edit lock, or null when nobody does.
  /// </summary>
  public static EditLockDto? EditLockOf(OpenSystem openSystem)
  {
    EditLockRecord? record = openSystem.LockRecord;
    if (record is null)
    {
      return null;
    }

    EditLockHolder holder = HolderOf(record);
    bool isMine = record.HolderId == openSystem.Editor.Id;
    bool canTakeOver = record.IsSession && !isMine;
    return new EditLockDto(holder, record.Since, record.Machine, isMine, canTakeOver);
  }

  private static EditLockHolder HolderOf(EditLockRecord record)
  {
    if (record.Holder == EditLockRecord.SessionHolder)
    {
      return EditLockHolder.CliSession;
    }

    if (record.Holder == EditLockRecord.CommandHolder)
    {
      return EditLockHolder.CliCommand;
    }

    return EditLockHolder.Desktop;
  }

  /// <summary>
  /// The open system's code locations and whether the shared one can be set yet.
  /// </summary>
  public static CodeLocationsDto CodeLocationsOf(OpenSystem openSystem)
  {
    MachineCodeLocation? machine = openSystem.MachineCodeLocation;
    string? cannotShareReason = openSystem.FolderPath is null ? OpenSystem.SaveBeforeSharingReason : null;

    return new CodeLocationsDto(
      machine?.Path,
      openSystem.System.SharedCodeLocation,
      machine?.PickedSource,
      cannotShareReason);
  }

  /// <summary>
  /// The item whose ID a change gave a new ID, or null if the change gave no item a new ID.
  /// </summary>
  public static ItemIdChange? IdChangeOf(ISystemChange? change)
  {
    if (change is EditComponentChange componentEdit)
    {
      return IdChangeOf(ItemKind.Component, componentEdit.CurrentId, componentEdit.Id);
    }

    if (change is EditBuildUnitChange buildUnitEdit)
    {
      return BuildUnitIdChangeOf(buildUnitEdit);
    }

    if (change is EditSystemDetailsChange systemEdit && systemEdit.PreviousId is not null)
    {
      return IdChangeOf(ItemKind.System, systemEdit.PreviousId, systemEdit.Id);
    }

    if (change is EditExternalSystemChange externalSystemEdit)
    {
      return IdChangeOf(ItemKind.ExternalSystem, externalSystemEdit.CurrentId, externalSystemEdit.Id);
    }

    if (change is EditPackageGroupChange groupEdit)
    {
      return IdChangeOf(ItemKind.PackageGroup, groupEdit.CurrentId, groupEdit.Id);
    }

    if (change is EditRegionChange regionEdit)
    {
      return IdChangeOf(ItemKind.Region, regionEdit.CurrentId, regionEdit.Id);
    }

    return null;
  }

  /// <summary>
  /// A link, as the Api names it.
  /// </summary>
  public static IntegrationRef ToRef(Integration integration)
  {
    LinkEndRef source = ToRef(integration.Source);
    LinkEndRef target = ToRef(integration.Target);

    return new IntegrationRef(
      source,
      integration.SourcePointId,
      target,
      integration.TargetPointId,
      integration.PatternId);
  }

  /// <summary>
  /// A link, with its status under the open plan.
  /// </summary>
  public static IntegrationDto ToDto(Integration integration, PlannedSystem? planned)
  {
    IntegrationRef link = ToRef(integration);
    string patternName = IntegrationCatalog.BuiltIn.Pattern(integration.PatternId).Name;
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForLink(integration));
    return new IntegrationDto(link, patternName, integration.IsFromCode, status);
  }

  private static LinkPairDto ToDto(PatternPair pair)
  {
    TargetIntegrationPoint targetPoint = IntegrationCatalog.BuiltIn.TargetPoint(pair.Pair.TargetPointId);

    return new LinkPairDto(
      pair.Pattern.Id,
      pair.Pattern.Name,
      targetPoint.Id,
      targetPoint.Name,
      targetPoint.Icon);
  }

  private static LinkTargetDto ToDto(LinkVerdict verdict)
  {
    if (verdict.Pair is null)
    {
      return new LinkTargetDto(null, verdict.RefusedReason);
    }

    LinkPairDto pair = ToDto(verdict.Pair);
    return new LinkTargetDto(pair, null);
  }

  private static ComponentDto ToDto(Component component, IReadOnlyCollection<BuildUnitKey> markedNew, PlannedSystem? planned)
  {
    List<BuildUnitDto> buildUnits = component.BuildUnits
      .Select(buildUnit => ToDto(buildUnit, markedNew, planned))
      .ToList();

    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForComponent(component.Id));
    return new ComponentDto(component.Id, component.Name, component.Description, buildUnits, status);
  }

  private static BuildUnitDto ToDto(BuildUnit buildUnit, IReadOnlyCollection<BuildUnitKey> markedNew, PlannedSystem? planned)
  {
    BuildUnitKey key = new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id);
    bool hasCode = buildUnit.Code?.HasBeenGenerated == true;
    bool isMarkedNew = markedNew.Contains(key);
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id));

    return new BuildUnitDto(
      buildUnit.Id,
      buildUnit.Name,
      buildUnit.Description,
      buildUnit.CodePath,
      buildUnit.ComponentId,
      buildUnit.LanguageAdapterId,
      hasCode,
      buildUnit.Code?.LastGeneratedAt,
      buildUnit.Code?.CodeProblem,
      isMarkedNew,
      status);
  }

  private static ExternalPackageDto ToDto(ExternalPackage package, SoftwareSystem system, PlannedSystem? planned)
  {
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForPackage(package.Key));
    ItemId? groupId = system.GroupOfPackage(package.Name)?.Id;
    return new ExternalPackageDto(package.Key, package.Name, package.Version, package.IsPlatform, status, groupId);
  }

  private static PackageGroupDto ToDto(PackageGroup group, PlannedSystem? planned)
  {
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForPackageGroup(group.Id));
    return new PackageGroupDto(group.Id, group.Name, group.Description, group.PackageNames, status);
  }

  private static ExternalSystemDto ToDto(ExternalSystem externalSystem, PlannedSystem? planned, DiffFocusResult<ItemId>? focus)
  {
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForExternalSystem(externalSystem.Id));
    DiffMarksDto diffMarks = focus?.MarksOf(externalSystem.Id) ?? default;

    return new ExternalSystemDto(
      externalSystem.Id,
      externalSystem.Name,
      externalSystem.Description,
      status,
      diffMarks);
  }

  private static ItemIdChange? BuildUnitIdChangeOf(EditBuildUnitChange edit)
  {
    if (edit.CurrentId == edit.Id)
    {
      return null;
    }

    return new ItemIdChange(ItemKind.BuildUnit, edit.ComponentId, edit.CurrentId, edit.Id);
  }

  private static ItemIdChange? IdChangeOf(ItemKind kind, ItemId currentId, ItemId id)
  {
    if (currentId == id)
    {
      return null;
    }

    return new ItemIdChange(kind, null, currentId, id);
  }

  private static LinkEndRef ToRef(LinkEnd end)
  {
    if (end.IsCode)
    {
      CodeOwnerRef owner = ToRef(end.CodeOwner!);
      return LinkEndRef.ForCode(end.Kind, owner, end.CodeKey!);
    }

    return new LinkEndRef(end.Kind, end.ComponentId, end.Id, null, null);
  }

  private static LinkEnd CodeEndOf(LinkEndRef end)
  {
    if (end.CodeOwner is not CodeOwnerRef ownerRef || end.CodeKey is null)
    {
      throw new DomainRuleException("A type or member end needs its owner and key.");
    }

    CodeOwner owner = ToDomain(ownerRef);
    return LinkEnd.ForCode(end.Kind, owner, end.CodeKey);
  }
}
