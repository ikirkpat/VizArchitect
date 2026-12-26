using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapPlaceTests
{
  private static readonly ItemId ComponentId = ItemId.Parse("api");
  private static readonly CodeOwnerRef BuildUnit = CodeOwnerRef.ForBuildUnit(ComponentId, ItemId.Parse("web"));
  private static readonly CodeBoxRef BuildUnitBox = CodeBoxRef.ForOwner(BuildUnit);
  private static readonly CodeScopeRef BuildUnitScope = CodeScopeRef.ForBox(BuildUnitBox);
  private static readonly MapPlace BuildUnitTop = MapPlace.ForCode(BuildUnitScope);

  [Fact]
  public void Above_AFlow_IsTheTopOfItsBuildUnit()
  {
    // Given
    CodeKey addKey = CodeKey.Parse("M:Shop.Cart.Add");
    CodeBoxRef add = CodeBoxRef.ForNode(BuildUnit, addKey);
    MapPlace flow = MapPlace.ForFlow(add);

    // When
    MapPlace? above = flow.Above();

    // Then
    Assert.Equal(BuildUnitTop, above);
  }

  [Fact]
  public void Above_ACodeNodesLevel_IsTheTopOfItsBuildUnit()
  {
    // Given
    CodeKey shopKey = CodeKey.Parse("N:Shop");
    CodeBoxRef shop = CodeBoxRef.ForNode(BuildUnit, shopKey);
    CodeScopeRef shopScope = CodeScopeRef.ForBox(shop);
    MapPlace node = MapPlace.ForCode(shopScope);

    // When
    MapPlace? above = node.Above();

    // Then
    Assert.Equal(BuildUnitTop, above);
  }

  [Fact]
  public void Above_ABuildUnitsTop_IsItsComponent()
  {
    // When
    MapPlace? above = BuildUnitTop.Above();

    // Then
    MapPlace component = MapPlace.ForComponent(ComponentId);
    Assert.Equal(component, above);
  }

  [Fact]
  public void Above_APackagesTop_IsTheSystemLevel()
  {
    // Given
    CodeOwnerRef packageOwner = CodeOwnerRef.ForPackage("Newtonsoft.Json");
    CodeBoxRef packageBox = CodeBoxRef.ForOwner(packageOwner);
    CodeScopeRef packageScope = CodeScopeRef.ForBox(packageBox);
    MapPlace package = MapPlace.ForCode(packageScope);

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

  [Fact]
  public void Above_ARegion_IsTheSystemLevelWhenTheViewIsOff()
  {
    // Given
    MapPlace region = MapPlace.ForRegion(ItemId.Parse("domain"));

    // When
    MapPlace? above = region.Above();

    // Then
    Assert.Equal(MapPlace.SystemLevel, above);
    Assert.Equal(region, MapPlace.ForCode(region.Scope!.Value));
  }
}
