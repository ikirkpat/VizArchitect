using VizArchitect.App.Desktop.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One shape a region can be given.
/// </summary>
/// <param name="Shape">The shape.</param>
/// <param name="Name">The name shown for it.</param>
public sealed record RegionShapeChoice(RegionShape Shape, string Name)
{
  /// <summary>
  /// Every shape, in the order they're offered.
  /// </summary>
  public static IReadOnlyList<RegionShapeChoice> All { get; } = new[]
  {
    new RegionShapeChoice(RegionShape.Rectangle, DialogText.RectangleShape),
    new RegionShapeChoice(RegionShape.Circle, DialogText.CircleShape),
    new RegionShapeChoice(RegionShape.Oval, DialogText.OvalShape),
    new RegionShapeChoice(RegionShape.Triangle, DialogText.TriangleShape),
    new RegionShapeChoice(RegionShape.Hexagon, DialogText.HexagonShape),
    new RegionShapeChoice(RegionShape.Octagon, DialogText.OctagonShape),
  };
}
