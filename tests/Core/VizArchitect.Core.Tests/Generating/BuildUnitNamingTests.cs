using VizArchitect.Core.Generating;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Generating;

public class BuildUnitNamingTests
{
  [Fact]
  public void FreeIdAndName_FromProjectName()
  {
    // Given
    Component component = new Component(ItemId.Parse("orders"), "Orders", null, ItemId.Parse("shop"));

    // When
    BuildUnitName name = BuildUnitNaming.FreeIdAndName(component, "Orders.Core");

    // Then
    Assert.Equal(ItemId.Parse("orders-core"), name.Id);
    Assert.Equal("Orders.Core", name.Name);
  }

  [Fact]
  public void FreeIdAndName_Taken_AddsNumber()
  {
    // Given
    ItemId ordersId = ItemId.Parse("orders");
    BuildUnit taken = new BuildUnit(ItemId.Parse("orders-core"), "Orders.Core", null, null, ordersId);
    Component component = new Component(ordersId, "Orders", null, ItemId.Parse("shop"), new[] { taken });

    // When
    BuildUnitName name = BuildUnitNaming.FreeIdAndName(component, "Orders.Core");

    // Then
    Assert.Equal(ItemId.Parse("orders-core-2"), name.Id);
    Assert.Equal("Orders.Core 2", name.Name);
  }

  [Fact]
  public void FreeIdAndName_TakenTwice_KeepsCounting()
  {
    // Given
    ItemId ordersId = ItemId.Parse("orders");
    BuildUnit first = new BuildUnit(ItemId.Parse("orders-core"), "Orders.Core", null, null, ordersId);
    BuildUnit second = new BuildUnit(ItemId.Parse("other"), "Orders.Core 2", null, null, ordersId);
    Component component = new Component(ordersId, "Orders", null, ItemId.Parse("shop"), new[] { first, second });

    // When
    BuildUnitName name = BuildUnitNaming.FreeIdAndName(component, "Orders.Core");

    // Then
    Assert.Equal(ItemId.Parse("orders-core-3"), name.Id);
    Assert.Equal("Orders.Core 3", name.Name);
  }

  [Theory]
  [InlineData("My_Lib (v2)", "my-lib-v2")]
  [InlineData("2Fast", "unit-2fast")]
  [InlineData("...", "unit")]
  public void FreeIdAndName_OddCharacters_GivesValidId(string projectName, string expectedId)
  {
    // Given
    Component component = new Component(ItemId.Parse("orders"), "Orders", null, ItemId.Parse("shop"));

    // When
    BuildUnitName name = BuildUnitNaming.FreeIdAndName(component, projectName);

    // Then
    Assert.Equal(expectedId, name.Id.Value);
  }
}
