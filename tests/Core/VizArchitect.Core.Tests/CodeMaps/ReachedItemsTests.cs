using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.CodeMaps;

public class ReachedItemsTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("core"));
  private static readonly CodeOwner Serilog = CodeOwner.ForPackage("serilog@3.1.0");

  [Fact]
  public void Holds_ANamespaceBoxHoldingAReachedMember_IsTrue()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    ReachedItems reached = Reached(system, NodeKey(Api, "M:Shop.Orders.Order.Save"));

    // When
    bool holds = reached.Holds(BoxFor(NodeKey(Api, "N:Shop.Orders")));

    // Then
    Assert.True(holds);
  }

  [Fact]
  public void Holds_ABuildUnitBoxOwningAReachedNode_IsTrue()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    ReachedItems reached = Reached(system, NodeKey(Api, "M:Shop.Orders.Order.Save"));

    // When
    bool holds = reached.Holds(BoxFor(new CodeBoxKey(Api, null)));

    // Then
    Assert.True(holds);
  }

  [Fact]
  public void Holds_AComponentContextBoxHoldingAReachedBuildUnit_IsTrue()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    ReachedItems reached = Reached(system, new CodeBoxKey(Core, null));

    // When
    bool holds = reached.Holds(BoxFor(new CodeBoxKey(CodeOwner.ForComponent(OrdersId), null)));

    // Then
    Assert.True(holds);
  }

  [Fact]
  public void Holds_APackageGroupBoxHoldingAPackageWithAReachedNode_IsTrue()
  {
    // Given
    SoftwareSystem system = ApiCallingLogging();
    ReachedItems reached = Reached(system, NodeKey(Serilog, "T:Serilog.Log"));

    // When
    bool holds = reached.Holds(BoxFor(LoggingGroupBox));

    // Then
    Assert.True(holds);
  }

  [Fact]
  public void Holds_ATypeWithNothingReachedInIt_IsFalse()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    ReachedItems reached = Reached(system, NodeKey(Api, "M:Shop.Orders.Order.Save"));

    // When
    bool holds = reached.Holds(BoxFor(NodeKey(Api, "T:Shop.Root")));

    // Then
    Assert.False(holds);
  }

  private static ReachedItems Reached(SoftwareSystem system, params CodeBoxKey[] items)
  {
    CodeIndex index = new CodeIndex(system);
    return new ReachedItems(system, index, CodeGrouping.Namespace, items.ToHashSet());
  }

  private static CodeBoxKey NodeKey(CodeOwner owner, string key) => new CodeBoxKey(owner, CodeKey.Parse(key));

  private static CodeMapBox BoxFor(CodeBoxKey key)
  {
    return new CodeMapBox(key, "box", "«box»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeMapBox>(), null);
  }
}
