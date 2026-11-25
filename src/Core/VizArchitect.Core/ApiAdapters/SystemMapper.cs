using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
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
  /// The system, its components, their build units and the links between them, as DTOs.
  /// </summary>
  public static SystemDto ToDto(SoftwareSystem system)
  {
    List<ComponentDto> components = system.Components.Select(ToDto).ToList();
    List<IntegrationDto> integrations = system.Integrations.Select(ToDto).ToList();

    return new SystemDto(
      system.Id,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      system.LastRefreshedAt,
      components,
      integrations);
  }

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

    return new LinkTargetsDto(pairs, verdicts);
  }

  /// <summary>
  /// The link an <see cref="IntegrationRef"/> names, in Core's terms.
  /// </summary>
  public static Integration ToDomain(IntegrationRef link)
  {
    BuildUnitRef source = new BuildUnitRef(link.SourceComponentId, link.SourceBuildUnitId);
    BuildUnitRef target = new BuildUnitRef(link.TargetComponentId, link.TargetBuildUnitId);
    return new Integration(source, link.SourcePointId, target, link.TargetPointId, link.PatternId);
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
      return ComponentIdChangeOf(componentEdit);
    }

    if (change is EditBuildUnitChange buildUnitEdit)
    {
      return BuildUnitIdChangeOf(buildUnitEdit);
    }

    return null;
  }

  private static IntegrationDto ToDto(Integration integration)
  {
    IntegrationRef link = new IntegrationRef(
      integration.Source.ComponentId,
      integration.Source.BuildUnitId,
      integration.SourcePointId,
      integration.Target.ComponentId,
      integration.Target.BuildUnitId,
      integration.TargetPointId,
      integration.PatternId);

    string patternName = IntegrationCatalog.BuiltIn.Pattern(integration.PatternId).Name;
    return new IntegrationDto(link, patternName);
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

  private static ComponentDto ToDto(Component component)
  {
    List<BuildUnitDto> buildUnits = component.BuildUnits.Select(ToDto).ToList();
    return new ComponentDto(component.Id, component.Name, component.Description, buildUnits);
  }

  private static BuildUnitDto ToDto(BuildUnit buildUnit)
  {
    return new BuildUnitDto(
      buildUnit.Id,
      buildUnit.Name,
      buildUnit.Description,
      buildUnit.CodePath,
      buildUnit.ComponentId);
  }

  private static ItemIdChange? ComponentIdChangeOf(EditComponentChange edit)
  {
    if (edit.CurrentId == edit.Id)
    {
      return null;
    }

    return new ItemIdChange(ItemKind.Component, null, edit.CurrentId, edit.Id);
  }

  private static ItemIdChange? BuildUnitIdChangeOf(EditBuildUnitChange edit)
  {
    if (edit.CurrentId == edit.Id)
    {
      return null;
    }

    return new ItemIdChange(ItemKind.BuildUnit, edit.ComponentId, edit.CurrentId, edit.Id);
  }
}
