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

  private static readonly CodeBoxKey Run = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Root.Run"));
  private static readonly CodeBoxKey Save = new CodeBoxKey(Api, CodeKey.Parse("M:Shop.Orders.Order.Save"));
  private static readonly CodeBoxKey Write = new CodeBoxKey(Core, CodeKey.Parse("M:Core.Store.Write"));
  private static readonly CodeBoxKey Read = new CodeBoxKey(Core, CodeKey.Parse("M:Core.Store.Read"));
  private static readonly CodeBoxKey ApiBox = new CodeBoxKey(Api, null);
  private static readonly CodeBoxKey CoreBox = new CodeBoxKey(Core, null);
  private static readonly CodeBoxKey WebBox = new CodeBoxKey(CodeOwner.ForBuildUnit(OrdersId, WebId), null);

  [Fact]
  public void From_AMember_ReachesTheDiffsItCalls_AndTheDiffsThatCallIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, new[] { Write, Run }, Save);

    // Then
    Assert.True(reached.Contains(Write));
    Assert.True(reached.Contains(Run));
  }

  [Fact]
  public void From_AMember_FollowsABranchThroughUnchangedItemsToADiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, new[] { Write }, Run);

    // Then
    Assert.True(reached.Contains(Save));
    Assert.True(reached.Contains(Write));
  }

  [Fact]
  public void From_AMember_StopsABranchAtItsLastDiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, new[] { Save }, Run);

    // Then
    Assert.True(reached.Contains(Save));
    Assert.False(reached.Contains(Write));
  }

  [Fact]
  public void From_AMember_DropsABranchWithNoDiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, Array.Empty<CodeBoxKey>(), Run);

    // Then
    Assert.True(reached.Contains(Run));
    Assert.False(reached.Contains(Save));
    Assert.False(reached.Contains(Write));
  }

  [Fact]
  public void From_AMember_NeverTurnsAround()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Api, "M:Shop.Orders.Order.Save", ItemKind.Member));

    // When
    ReachedItems reached = Trace(system, new[] { Save, Write }, Run);

    // Then
    Assert.True(reached.Contains(Save));
    Assert.False(reached.Contains(Write));
  }

  [Fact]
  public void From_AnUnchangedMember_GoesUpThroughItsCallersToTheLastDiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Read", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    ReachedItems reached = Trace(system, new[] { Run }, Write);

    // Then
    Assert.True(reached.Contains(Save));
    Assert.True(reached.Contains(Run));
    Assert.False(reached.Contains(Read));
  }

  [Fact]
  public void From_AType_StartsFromItsMembersToo()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, new[] { Write }, NodeKey(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.True(reached.Contains(Write));
  }

  [Fact]
  public void From_AType_FollowsInheritsDown_AndImplementsUp()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Inherits(Api, "T:Shop.Orders.Order", Api, "T:Shop.Root"));
    GiveCoreCode(system, Implements(Core, "T:Core.Store", Api, "T:Shop.Orders.Order"));
    CodeBoxKey root = NodeKey(Api, "T:Shop.Root");
    CodeBoxKey store = NodeKey(Core, "T:Core.Store");

    // When
    ReachedItems reached = Trace(system, new[] { root, store }, NodeKey(Api, "T:Shop.Orders.Order"));

    // Then
    Assert.True(reached.Contains(root));
    Assert.True(reached.Contains(store));
  }

  [Fact]
  public void From_AMember_InALoop_Ends()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Api, "M:Shop.Orders.Order.Save", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Api, "M:Shop.Root.Run", ItemKind.Member));

    // When
    ReachedItems reached = Trace(system, new[] { Save }, Run);

    // Then
    Assert.True(reached.Contains(Save));
  }

  [Fact]
  public void From_ABuildUnit_StartsFromItAndAllItsCode()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member));
    GiveCoreCode(system);

    // When
    ReachedItems reached = Trace(system, new[] { Write }, ApiBox);

    // Then
    Assert.True(reached.Contains(ApiBox));
    Assert.True(reached.Contains(Write));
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
    ReachedItems reached = Trace(system, new[] { CoreBox, WebBox }, ApiBox);

    // Then
    Assert.True(reached.Contains(CoreBox));
    Assert.True(reached.Contains(WebBox));
  }

  [Fact]
  public void From_ABuildUnit_FollowsBuildUnitLinksOneWay_ToTheLastDiff()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    system.AddIntegration(SourceReference(ApiId, CoreId));
    system.AddBuildUnit(OrdersId, WebId, "Orders Web", null, null);
    system.AddIntegration(SavedPackageLink(WebId, ApiId));

    // When
    ReachedItems reached = Trace(system, new[] { WebBox }, ApiBox);

    // Then
    Assert.True(reached.Contains(WebBox));
    Assert.False(reached.Contains(CoreBox));
  }

  [Fact]
  public void ReachingABuildUnitThroughABuildUnitLink_DoesNotReachItsCode()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode();
    system.AddIntegration(SourceReference(ApiId, CoreId));
    GiveCoreCode(system, Calls(Core, "M:Core.Store.Write", Json, "M:Json.Convert.Write", ItemKind.Member));
    GiveJsonPackage(system);
    CodeBoxKey jsonWrite = NodeKey(Json, "M:Json.Convert.Write");

    // When
    ReachedItems reached = Trace(system, new[] { CoreBox, Write, jsonWrite }, ApiBox);

    // Then
    Assert.True(reached.Contains(CoreBox));
    Assert.False(reached.Contains(Write));
    Assert.False(reached.Contains(jsonWrite));
  }

  [Fact]
  public void ReachingAMember_DoesNotReachTheTypeAroundIt_OrGoOnFromIt()
  {
    // Given
    SoftwareSystem system = SystemWithApiCode(
      Calls(Api, "M:Shop.Root.Run", Core, "M:Core.Store.Write", ItemKind.Member),
      Calls(Api, "M:Shop.Orders.Order.Save", Core, "M:Core.Store.Read", ItemKind.Member));
    GiveCoreCode(system);
    CodeBoxKey store = NodeKey(Core, "T:Core.Store");

    // When
    ReachedItems reached = Trace(system, new[] { Write, store, Read, Save }, Run);

    // Then
    Assert.False(reached.Contains(store));
    Assert.False(reached.Contains(Read));
    Assert.False(reached.Contains(Save));
  }

  private static ReachedItems Trace(SoftwareSystem system, IReadOnlyCollection<CodeBoxKey> diffs, params CodeBoxKey[] starting)
  {
    CodeIndex index = new CodeIndex(system);
    return ConnectionTrace.From(system, index, starting, CodeGrouping.Namespace, diffs.Contains);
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
