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
  /// joins its ends' names; a flow step reads as the member it uses, its name, or its text.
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

    if (place.IsFlowStep)
    {
      return StepNameOf(place, system);
    }

    if (place.Node is not null)
    {
      return place.Node.PackageName ?? Of(place.PlacedItem, system);
    }

    return place.Kind switch
    {
      ItemKind.System => system.Name,
      ItemKind.Component => system.Components.FirstOrDefault(component => component.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.BuildUnit => BuildUnitOf(place, system)?.Name ?? place.Id!.Value,
      ItemKind.ExternalSystem => system.ExternalSystems.FirstOrDefault(external => external.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.PackageGroup => system.PackageGroups.FirstOrDefault(group => group.Id == place.Id)?.Name ?? place.Id!.Value,
      ItemKind.PackageGroupMember => place.PackageName!,
      ItemKind.Region => system.Regions.FirstOrDefault(region => region.Id == place.Id)?.Name ?? place.Id!.Value,
      _ => system.ExternalPackages.FirstOrDefault(package => package.Key == place.CodeOwner!.PackageKey)?.Name ?? place.CodeOwner!.PackageKey!,
    };
  }

  // A step reads as the member it uses, its name, or its text, as its node on the flow does.
  private static string StepNameOf(PlanItemRef place, SoftwareSystem system)
  {
    FlowStep? step = system.FlowStepOf(place.CodeOwner!, place.CodeKey!, place.StepKey!);
    if (step?.Uses is LinkEnd uses)
    {
      return Of(PlanItemRef.ForEnd(uses), system);
    }

    return step?.Name ?? step?.Text ?? place.StepKey!;
  }

  private static BuildUnit? BuildUnitOf(PlanItemRef place, SoftwareSystem system)
  {
    return system.Components
      .Where(component => component.Id == place.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == place.Id);
  }
}
