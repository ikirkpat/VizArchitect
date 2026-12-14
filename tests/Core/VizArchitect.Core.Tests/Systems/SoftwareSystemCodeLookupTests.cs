using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemCodeLookupTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
  private static readonly CodeKey ServiceKey = CodeKey.Parse("T:Orders.Service");
  private static readonly CodeKey StoreKey = CodeKey.Parse("T:Orders.Store");
  private static readonly CodeKey ConvertKey = CodeKey.Parse("T:Json.Convert");

  [Fact]
  public void CodeNodeOf_AfterSetBuildUnitCode_FindsTheNewContents()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    system.CodeNodeOf(api, ServiceKey);

    // When
    system.SetBuildUnitCode(OrdersId, ApiId, CodeWith(TypeNode(StoreKey)));

    // Then
    Assert.Null(system.CodeNodeOf(api, ServiceKey));
    Assert.NotNull(system.CodeNodeOf(api, StoreKey));
  }

  [Fact]
  public void CodeNodeOf_AfterAPlannedNodeIsAdded_FindsIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    system.CodeNodeOf(api, ServiceKey);
    Dictionary<string, string> noDetails = new Dictionary<string, string>();

    // When
    system.AddPlannedCodeNode(api, null, StoreKey, CodeNodeKind.Type, "«class»", "Store", null, noDetails);

    // Then
    Assert.NotNull(system.CodeNodeOf(api, StoreKey));
  }

  [Fact]
  public void CodeNodeOf_AfterTheBuildUnitMoves_FindsItOnlyUnderItsNewComponent()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    system.AddComponent(BillingId, "Billing", null);
    CodeOwner before = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    CodeOwner after = CodeOwner.ForBuildUnit(BillingId, ApiId);
    system.CodeNodeOf(before, ServiceKey);

    // When
    system.MoveBuildUnit(OrdersId, ApiId, BillingId);

    // Then
    Assert.Null(system.CodeNodeOf(before, ServiceKey));
    Assert.NotNull(system.CodeNodeOf(after, ServiceKey));
  }

  [Fact]
  public void CodeNodeOf_AfterTheComponentIsRemoved_ReturnsNull()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    system.CodeNodeOf(api, ServiceKey);

    // When
    system.RemoveComponent(OrdersId);

    // Then
    Assert.Null(system.CodeNodeOf(api, ServiceKey));
  }

  [Fact]
  public void CodeNodeOf_AfterSetExternalPackages_FindsTheNewPackagesNode()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    ExternalPackage json = new ExternalPackage("Json", "1.0.0", false, new[] { TypeNode(ConvertKey) });
    CodeOwner owner = CodeOwner.ForPackage(json.Key);
    system.CodeNodeOf(owner, ConvertKey);

    // When
    system.SetExternalPackages(new[] { json });

    // Then
    Assert.NotNull(system.CodeNodeOf(owner, ConvertKey));
  }

  [Fact]
  public void CodeNodeOf_AfterAPackageIsRenamed_FindsItOnlyUnderItsNewKey()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    ExternalPackage json = new ExternalPackage("Json", "1.0.0", false, new[] { TypeNode(ConvertKey) });
    system.SetExternalPackages(new[] { json });
    CodeOwner before = CodeOwner.ForPackage(json.Key);
    CodeOwner after = CodeOwner.ForPackage(ExternalPackage.KeyOf("Json", "2.0.0"));
    system.CodeNodeOf(before, ConvertKey);

    // When
    system.EditPlannedPackage(json.Key, "Json", "2.0.0");

    // Then
    Assert.Null(system.CodeNodeOf(before, ConvertKey));
    Assert.NotNull(system.CodeNodeOf(after, ConvertKey));
  }

  [Fact]
  public void CodeNodeOf_OnACopy_StillFindsItAfterTheOriginalChanges()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    SoftwareSystem copy = system.Copy();
    copy.CodeNodeOf(api, ServiceKey);

    // When
    system.RemoveComponent(OrdersId);

    // Then
    Assert.NotNull(copy.CodeNodeOf(api, ServiceKey));
  }

  [Fact]
  public void CodeNodesOf_ForAComponent_IsEmpty()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(TypeNode(ServiceKey));
    CodeOwner component = CodeOwner.ForComponent(OrdersId);

    // When
    IReadOnlyList<CodeNode> nodes = system.CodeNodesOf(component);

    // Then
    Assert.Empty(nodes);
  }

  private static SoftwareSystem SystemWithApiCode(CodeNode node)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Api", null, null);
    system.SetBuildUnitCode(OrdersId, ApiId, CodeWith(node));
    return system;
  }

  private static BuildUnitCode CodeWith(CodeNode node)
  {
    return new BuildUnitCode(GeneratedAt, null, new[] { node }, Array.Empty<Integration>());
  }

  private static CodeNode TypeNode(CodeKey key)
  {
    return new CodeNode(key, CodeNodeKind.Type, "«class»", key.Value, null, null);
  }
}
