using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A level of the map named without pointing at the level object that shows it: the world, the
/// system, a component, a code scope, a region or a member's method flow. Each window has its own level
/// objects, so a place is how a tab, or a level's view state, moves from one window to another.
/// </summary>
/// <param name="Kind">Which sort of level it is.</param>
/// <param name="ComponentId">The component shown, for <see cref="MapPlaceKind.Component"/>.</param>
/// <param name="Scope">The scope shown, for <see cref="MapPlaceKind.Code"/> and <see cref="MapPlaceKind.Region"/>.</param>
/// <param name="Member">The member whose flow is shown, for <see cref="MapPlaceKind.Flow"/>.</param>
public sealed record MapPlace(MapPlaceKind Kind, ItemId? ComponentId, CodeScopeRef? Scope, CodeBoxRef? Member)
{
  /// <summary>The world level.</summary>
  public static MapPlace World { get; } = new MapPlace(MapPlaceKind.World, null, null, null);

  /// <summary>The system level, which shows the system's components.</summary>
  public static MapPlace SystemLevel { get; } = new MapPlace(MapPlaceKind.System, null, null, null);

  /// <summary>A component's level, which shows its build units.</summary>
  public static MapPlace ForComponent(ItemId componentId) => new MapPlace(MapPlaceKind.Component, componentId, null, null);

  /// <summary>
  /// The inside of a box: a build unit's, package's, package group's or code node's code level, or the
  /// region's own level for a region.
  /// </summary>
  public static MapPlace ForCode(CodeScopeRef scope)
  {
    MapPlaceKind kind = scope.Box?.Owner.RegionId is null ? MapPlaceKind.Code : MapPlaceKind.Region;
    return new MapPlace(kind, null, scope, null);
  }

  /// <summary>A region opened as a level of its own, which shows everything in it.</summary>
  public static MapPlace ForRegion(ItemId regionId)
  {
    CodeBoxRef region = CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(regionId));
    return ForCode(CodeScopeRef.ForBox(region));
  }

  /// <summary>A member's method flow.</summary>
  public static MapPlace ForFlow(CodeBoxRef member) => new MapPlace(MapPlaceKind.Flow, null, null, member);

  /// <summary>
  /// The place a level up from this one, for a tab whose place is gone: a flow or a code node's
  /// level goes to the top of its build unit or package, a build unit's top goes to its
  /// component, and a component, region, package or package group goes to the system. The system goes to
  /// the world, and the world stays where it is. Null only for the world.
  /// </summary>
  public MapPlace? Above()
  {
    switch (Kind)
    {
      case MapPlaceKind.Flow:
        return TopOf(Member!.Value.Owner);
      case MapPlaceKind.Code:
        return AboveCode(Scope!.Value);
      case MapPlaceKind.Component:
      case MapPlaceKind.Region:
        return SystemLevel;
      case MapPlaceKind.System:
        return World;
      default:
        return null;
    }
  }

  private static MapPlace AboveCode(CodeScopeRef scope)
  {
    if (scope.Box is not CodeBoxRef box)
    {
      return SystemLevel;
    }

    if (box.Key is not null)
    {
      return TopOf(box.Owner);
    }

    if (box.Owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return ForComponent(buildUnit.ComponentId);
    }

    return SystemLevel;
  }

  private static MapPlace TopOf(CodeOwnerRef owner)
  {
    CodeBoxRef top = CodeBoxRef.ForOwner(owner);
    return ForCode(CodeScopeRef.ForBox(top));
  }
}
