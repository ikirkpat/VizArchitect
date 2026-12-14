using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.CodeMaps;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

public class PlanItemRefTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);

  [Fact]
  public void IsInside_ATypeInsideABuildUnit_IsTrue()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    PlanItemRef type = PlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Orders.Order"));
    PlanItemRef buildUnit = PlanItemRef.ForBuildUnit(OrdersId, ApiId);

    // When
    bool isInside = type.IsInside(buildUnit, system);

    // Then
    Assert.True(isInside);
  }

  [Fact]
  public void CodeParentOf_UsesNaturalGrouping()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    CodeKey orderKey = CodeKey.Parse("T:Shop.Orders.Order");
    PlanItemRef order = PlanItemRef.ForCode(ItemKind.Type, Api, orderKey);

    // When
    PlanItemRef? parent = order.ParentOf(system);

    // Then
    CodeKey namespaceKey = CodeKey.Parse("N:Shop.Orders");
    PlanItemRef expected = PlanItemRef.ForCode(ItemKind.Namespace, Api, namespaceKey);
    Assert.Equal(expected, parent);
  }

  [Fact]
  public void ParentOf_AMember_IsItsType()
  {
    // Given
    SoftwareSystem system = CodeMapBuilderTests.SystemWithApiCode();
    PlanItemRef member = PlanItemRef.ForCode(ItemKind.Member, Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));

    // When
    PlanItemRef? parent = member.ParentOf(system);

    // Then
    PlanItemRef type = PlanItemRef.ForCode(ItemKind.Type, Api, CodeKey.Parse("T:Shop.Orders.Order"));
    Assert.Equal(type, parent);
  }
}
