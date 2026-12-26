using Avalonia;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Turns where a region was dropped into the arrangement to save.
/// </summary>
public static class RegionPlaces
{
  /// <summary>
  /// The arrangement of a region dropped in the region it was already in, or on the map it was already on:
  /// only its position changes.
  /// </summary>
  /// <param name="region">The region's box.</param>
  /// <param name="outline">Its outline where it was dropped.</param>
  /// <param name="around">The region it's in; null for the map.</param>
  public static RegionPlaceDto MovedTo(MapBoxViewModel region, RegionOutline outline, RegionOutline? around)
  {
    Point offset = OffsetIn(around, outline.Pose.Center);
    RegionArrangementDto arrangement = region.RegionLook!.Arrangement with { X = offset.X, Y = offset.Y };
    return new RegionPlaceDto(region.RegionId!, arrangement);
  }

  /// <summary>
  /// The arrangement of a region dropped somewhere else than it was in. It keeps looking the way it's
  /// turned, and one from a hollow region's middle keeps its size. A sub-region gets a shape of its own, so
  /// it only keeps its position.
  /// </summary>
  /// <param name="region">The region's box.</param>
  /// <param name="outline">Its outline where it was dropped.</param>
  /// <param name="bounds">Its bounds there.</param>
  /// <param name="around">The region it goes in; null for the map.</param>
  /// <param name="wasInAMiddle">Whether it was in a hollow region's middle.</param>
  public static RegionPlaceDto DroppedAt(MapBoxViewModel region, RegionOutline outline, Rect bounds, RegionOutline? around, bool wasInAMiddle)
  {
    if (region.RegionLook!.SubRegionOrder is not null)
    {
      Point spot = OffsetIn(around, bounds.Center);
      return new RegionPlaceDto(region.RegionId!, new RegionArrangementDto(X: spot.X, Y: spot.Y));
    }

    RegionArrangementDto moved = MovedTo(region, outline, around).Arrangement with { Rotation = outline.Pose.Rotation - (around?.Pose.Rotation ?? 0) };
    if (wasInAMiddle)
    {
      moved = moved with { Width = outline.Size.Width, Height = outline.Size.Height };
    }

    return new RegionPlaceDto(region.RegionId!, moved);
  }

  private static Point OffsetIn(RegionOutline? around, Point mapSpot)
  {
    return around is null ? mapSpot : RegionGeometry.OffsetFrom(mapSpot, new[] { around.Pose });
  }
}
