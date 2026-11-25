using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Turns Core's domain into the DTOs <c>VizArchitect.Core.Api</c> hands to front ends.
/// </summary>
public static class SystemMapper
{
  /// <summary>
  /// The system, its components and their build units, as DTOs.
  /// </summary>
  public static SystemDto ToDto(SoftwareSystem system)
  {
    List<ComponentDto> components = system.Components.Select(ToDto).ToList();

    return new SystemDto(
      system.Id,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      system.LastRefreshedAt,
      components);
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
