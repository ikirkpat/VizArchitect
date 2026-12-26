using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The details of a region to add, from the region dialog or a palette draft.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="Shape">Its shape.</param>
/// <param name="IsHollow">Whether it has an empty middle.</param>
/// <param name="Color">Its color.</param>
public sealed record NewRegion(ItemId Id, string Name, string? Description, RegionShape Shape, bool IsHollow, RegionColor Color)
{
  /// <summary>
  /// Adds the region. On a region's own level, it's nested in that region unless the spot is in another.
  /// </summary>
  /// <param name="openSystem">The system to add it to.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="spot">Where its center goes, and the region it's nested in or in the middle of, if any; null leaves it to the map's layout.</param>
  /// <exception cref="DomainRuleException">Core refused it.</exception>
  public void AddTo(IOpenSystem openSystem, CodeScopeRef level, MapDropSpot? spot)
  {
    // One in a middle goes where that is.
    ItemId? outerId = spot?.SurroundedById;
    ItemId? parentId = outerId is null ? spot?.RegionId ?? level.Box?.Owner.RegionId : null;
    RegionArrangementDto? arrangement = spot is null || outerId is not null ? null : new RegionArrangementDto(X: spot.X, Y: spot.Y);
    openSystem.AddRegion(Id, Name, Description, Shape, IsHollow, Color, parentId, outerId, level, arrangement);
  }
}
