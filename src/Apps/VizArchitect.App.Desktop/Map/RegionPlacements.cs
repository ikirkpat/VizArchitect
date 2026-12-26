using Avalonia;

namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a region and everything in it goes on the map, by box key.
/// </summary>
/// <param name="Outlines">Each region's outline.</param>
/// <param name="Names">Where each region's name goes.</param>
/// <param name="Boxes">Where each node goes.</param>
/// <param name="Needs">What the parts of each divided region asked for.</param>
public sealed record RegionPlacements(
  IReadOnlyDictionary<string, RegionOutline> Outlines,
  IReadOnlyDictionary<string, Rect> Names,
  IReadOnlyDictionary<string, Rect> Boxes,
  IReadOnlyDictionary<string, DivisionNeeds> Needs)
{
  /// <summary>
  /// The same places, turned around (0, 0) together. Names and nodes stay upright.
  /// </summary>
  /// <param name="degrees">How far, clockwise.</param>
  public RegionPlacements TurnedBy(double degrees)
  {
    return this with
    {
      Outlines = Outlines.ToDictionary(outline => outline.Key, outline => outline.Value.At(TurnedBy(outline.Value.Pose, degrees))),
      Names = Names.ToDictionary(name => name.Key, name => TurnedBy(name.Value, degrees)),
      Boxes = Boxes.ToDictionary(box => box.Key, box => TurnedBy(box.Value, degrees)),
    };
  }

  private static RegionPose TurnedBy(RegionPose pose, double degrees)
  {
    Point center = RegionGeometry.Turn(pose.Center, new Point(0, 0), degrees);

    return new RegionPose(center, pose.Rotation + degrees);
  }

  private static Rect TurnedBy(Rect rect, double degrees)
  {
    Point center = RegionGeometry.Turn(rect.Center, new Point(0, 0), degrees);

    return rect.Translate(center - rect.Center);
  }
}
