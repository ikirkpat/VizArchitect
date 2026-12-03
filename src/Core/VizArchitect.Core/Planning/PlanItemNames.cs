using System.Globalization;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// The names items go by in a system, for the words shown about them: a plan's change tree, and
/// what a change just did.
/// </summary>
public static class PlanItemNames
{
  private const string LinkNameFormat = "{0} → {1}";

  /// <summary>
  /// The item's name in the system, or its ID or key when the system doesn't have it. A link's name
  /// joins its ends' names.
  /// </summary>
  public static string Of(PlanItemRef place, SoftwareSystem system)
  {
    if (place.Link is not null)
    {
      string source = Of(PlanItemRef.ForEnd(place.Link.Source), system);
      string target = Of(PlanItemRef.ForEnd(place.Link.Target), system);
      return string.Format(CultureInfo.InvariantCulture, LinkNameFormat, source, target);
    }

    if (place.IsCodeNode)
    {
      return system.CodeNodeOf(place.CodeOwner!, place.CodeKey!)?.Name ?? place.CodeKey!.Value;
    }

    return place.Kind switch
    {
      ItemKind.System => system.Name,
      ItemKind.Component => system.Components.FirstOrDefault(component => component.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.BuildUnit => BuildUnitOf(place, system)?.Name ?? place.Id!.Value,
      ItemKind.ExternalSystem => system.ExternalSystems.FirstOrDefault(external => external.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.PackageGroup => system.PackageGroups.FirstOrDefault(group => group.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.PackageGroupMember => place.PackageName!,
      _ => system.ExternalPackages.FirstOrDefault(package => package.Key == place.CodeOwner!.PackageKey)?.Name ?? place.CodeOwner!.PackageKey!,
    };
  }

  private static BuildUnit? BuildUnitOf(PlanItemRef place, SoftwareSystem system)
  {
    return system.Components
      .Where(component => component.Id == place.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == place.Id);
  }
}
