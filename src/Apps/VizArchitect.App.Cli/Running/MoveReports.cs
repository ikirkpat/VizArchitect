using VizArchitect.App.Cli.Output;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Works out what a change drops, for the command to print. What a move will drop is asked inside the
/// change, just before the move is made, since nothing is left to find afterwards. Core still decides whether the move is
/// allowed, when it's made.
/// </summary>
public static class MoveReports
{
  /// <summary>
  /// What putting items in a region, or taking them out of theirs, drops.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="items">The boxes of the nodes and regions to move.</param>
  /// <param name="regionId">The region they go in; null to take them out.</param>
  public static DroppedOutput DroppedByRegionMove(IOpenSystem openSystem, IReadOnlyList<CodeBoxRef> items, ItemId? regionId)
  {
    MoveToRegionCheckDto check = openSystem.MoveToRegionCheckFor(items, regionId);
    return OutputMapper.DroppedOf(check);
  }

  /// <summary>
  /// The nodes that leave their regions when nodes move into a parent that's in one.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="nodes">The boxes of the nodes to move.</param>
  /// <param name="toParent">The box they move into.</param>
  public static IReadOnlyList<DroppedPlacementOutput> DroppedByMove(IOpenSystem openSystem, IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent)
  {
    IReadOnlyList<PlacementDto> dropped = openSystem.PlacementsDroppedByMove(nodes, toParent);
    return dropped.Select(OutputMapper.DroppedPlacementOf).ToList();
  }

  /// <summary>
  /// The regions that left another's hollow middle during a change.
  /// </summary>
  /// <param name="before">The regions before the change.</param>
  /// <param name="after">The regions after it.</param>
  public static IReadOnlyList<DroppedSurroundingOutput> SurroundingsEnded(IReadOnlyList<RegionDto> before, IReadOnlyList<RegionDto> after)
  {
    Dictionary<ItemId, ItemId?> middlesAfter = after.ToDictionary(region => region.Id, region => region.MiddleRegionId);
    return before
      .Where(region => region.MiddleRegionId is not null && middlesAfter.GetValueOrDefault(region.Id) != region.MiddleRegionId)
      .Select(region => new DroppedSurroundingOutput(region.Id.Value, region.MiddleRegionId!.Value))
      .ToList();
  }
}
