using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapPlaceTests
{
  private static readonly ItemId ComponentId = ItemId.Parse("api");
  private static readonly CodeOwnerRef BuildUnit = CodeOwnerRef.ForBuildUnit(ComponentId, ItemId.Parse("web"));

  [Fact]
  public void Above_AFlow_IsTheTopOfItsBuildUnit()
  {
    // Given
    MapPlace flow = MapPlace.ForFlow(CodeBoxRef.ForNode(BuildUnit, CodeKey.Parse("M:Shop.Cart.Add")));

    // When
    MapPlace? above = flow.Above();

    // Then
    Assert.Equal(MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(BuildUnit))), above);
  }

  [Fact]
  public void Above_ACodeNodesLevel_IsTheTopOfItsBuildUnit()
  {
    // Given
    MapPlace node = MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForNode(BuildUnit, CodeKey.Parse("N:Shop"))));

    // When
    MapPlace? above = node.Above();

    // Then
    Assert.Equal(MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(BuildUnit))), above);
  }

  [Fact]
  public void Above_ABuildUnitsTop_IsItsComponent()
  {
    // Given
    MapPlace top = MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(BuildUnit)));

    // When
    MapPlace? above = top.Above();

    // Then
    Assert.Equal(MapPlace.ForComponent(ComponentId), above);
  }

  [Fact]
  public void Above_APackagesTop_IsTheSystemLevel()
  {
    // Given
    MapPlace package = MapPlace.ForCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("Newtonsoft.Json"))));

    // When
    MapPlace? above = package.Above();

    // Then
    Assert.Equal(MapPlace.SystemLevel, above);
  }

  [Fact]
  public void Above_AComponent_IsTheSystemLevel()
  {
    // When
    MapPlace? above = MapPlace.ForComponent(ComponentId).Above();

    // Then
    Assert.Equal(MapPlace.SystemLevel, above);
  }

  [Fact]
  public void Above_TheSystemLevel_IsTheWorld()
  {
    // When
    MapPlace? above = MapPlace.SystemLevel.Above();

    // Then
    Assert.Equal(MapPlace.World, above);
  }

  [Fact]
  public void Above_TheWorld_IsNull()
  {
    // When
    MapPlace? above = MapPlace.World.Above();

    // Then
    Assert.Null(above);
  }
}
