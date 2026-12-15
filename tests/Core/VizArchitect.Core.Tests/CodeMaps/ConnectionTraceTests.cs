using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;
using static VizArchitect.Core.Tests.CodeMaps.CodeMapBuilderTests;

namespace VizArchitect.Core.Tests.CodeMaps;

public class ConnectionTraceTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CoreId = ItemId.Parse("core");
  private static readonly ItemId WebId = ItemId.Parse("web");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeOwner Core = CodeOwner.ForBuildUnit(OrdersId, CoreId);
  private static readonly CodeOwner Json = CodeOwner.ForPackage("json@1.0.0");

  [Fact]
  public void From_AMember_ReachesWhatItCalls_AndWhatCallsIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, NodeKey(Api, "M:Shop.Orders.Order.Save"));

    // Then
    Assert.True(reached.Contains(NodeKey(Core, "M:Core.Store.Write")));
    Assert.True(reached.Contains(NodeKey(Api, "M:Shop.Root.Run")));
  }

  [Fact]
  public void From_AMember_FollowsTheWholeChain()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, NodeKey(Api, "M:Shop.Root.Run"));

    // Then
    Assert.True(reached.Contains(NodeKey(Core, "M:Core.Store.Write")));
  }

  [Fact]
  public void From_AType_StartsFromItsMembersToo()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, NodeKey(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.True(reached.Contains(NodeKey(Core, "M:Core.Store.Write")));
  }

  [Fact]
  public void From_ABuildUnit_StartsFromItAndAllItsCode()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey apiBox = new CodeBoxKey(Api, null);

    // When
    ReachedItems reached = Trace(system, apiBox);

    // Then
    Assert.True(reached.Contains(apiBox));
    Assert.True(reached.Contains(NodeKey(Core, "M:Core.Store.Write")));
  }

  [Fact]
  public void From_ABuildUnit_ReachesTheBuildUnitsItsSavedLinksAndSourceReferencesJoin()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    system.AddIntegration(SourceReference(ApiId, CoreId));
    system.AddBuildUnit(OrdersId, WebId, "Orders Web", null, null);
    system.AddIntegration(SavedPackageLink(WebId, ApiId));

    // When
    ReachedItems reached = Trace(system, new CodeBoxKey(Api, null));

    // Then
    Assert.True(reached.Contains(new CodeBoxKey(Core, null)));
    Assert.True(reached.Contains(new CodeBoxKey(CodeOwner.ForBuildUnit(OrdersId, WebId), null)));
  }

  [Fact]
  public void ReachingABuildUnitThroughABuildUnitLink_DoesNotReachItsCode()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    system.AddIntegration(SourceReference(ApiId, CoreId));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);

    // When
    ReachedItems reached = Trace(system, new CodeBoxKey(Api, null));

    // Then
    Assert.True(reached.Contains(new CodeBoxKey(Core, null)));
    Assert.False(reached.Contains(NodeKey(Core, "M:Core.Store.Write")));
    Assert.False(reached.Contains(NodeKey(Json, "M:Json.Convert.Write")));
  }

  [Fact]
  public void ReachingAMember_DoesNotReachTheTypeAroundIt_OrGoOnFromIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Read", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, NodeKey(Api, "M:Shop.Root.Run"));

    // Then
    Assert.False(reached.Contains(NodeKey(Core, "T:Core.Store")));
    Assert.False(reached.Contains(NodeKey(Core, "M:Core.Store.Read")));
    Assert.False(reached.Contains(NodeKey(Api, "M:Shop.Orders.Order.Save")));
  }

  private static ReachedItems Trace(SoftwareSystem system, params CodeBoxKey[] starting)
  {
    CodeIndex index = new CodeIndex(system);
    return ConnectionTrace.From(system, index, starting, CodeGrouping.Namespace);
  }

  private static CodeBoxKey NodeKey(CodeOwner owner, string key) => new CodeBoxKey(owner, CodeKey.Parse(key));

  private static Integration SourceReference(ItemId sourceId, ItemId targetId)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);
    return new Integration(source, IntegrationCatalog.SourceReferenceId, target, IntegrationCatalog.SourceCodeId, IntegrationCatalog.PackageReferenceId);
  }

  private static Integration SavedPackageLink(ItemId sourceId, ItemId targetId)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);
    return new Integration(source, IntegrationCatalog.PackageManagerId, target, IntegrationCatalog.PackageId, IntegrationCatalog.PackageReferenceId);
  }
}
