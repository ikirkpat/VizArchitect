using Avalonia;
using VizArchitect.App.Desktop.Map;

namespace VizArchitect.App.Desktop.Tests.Map;

public class RegionGeometryTests
{
  private static readonly IReadOnlyList<RegionPose> Parents = new[]
  {
    new RegionPose(new Point(400, 300), 90),
    new RegionPose(new Point(50, 20), 30),
  };

  [Fact]
  public void PlaceOnMap_InATurnedParent_AddsOffsetsOuterToInner()
  {
    // Given
    RegionPose parent = new RegionPose(new Point(400, 300), 90);
    RegionPose region = new RegionPose(new Point(100, 0), 15);

    // When
    RegionPose placed = RegionGeometry.PlaceOnMap(region, new[] { parent });

    // Then
    Assert.Equal(400, placed.Center.X, 6);
    Assert.Equal(400, placed.Center.Y, 6);
    Assert.Equal(105, placed.Rotation, 6);
  }

  [Fact]
  public void OffsetFrom_UndoesPlaceOnMap()
  {
    // Given
    Point offset = new Point(70, -25);
    RegionPose placed = RegionGeometry.PlaceOnMap(new RegionPose(offset, 0), Parents);

    // When
    Point back = RegionGeometry.OffsetFrom(placed.Center, Parents);

    // Then
    Assert.Equal(offset.X, back.X, 6);
    Assert.Equal(offset.Y, back.Y, 6);
  }
}
