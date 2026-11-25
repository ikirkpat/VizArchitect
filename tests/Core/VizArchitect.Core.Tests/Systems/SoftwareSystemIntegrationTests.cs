using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemIntegrationTests
{
  private static readonly ItemId SystemId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId WebId = ItemId.Parse("web");
  private static readonly ItemId DomainId = ItemId.Parse("domain");

  [Fact]
  public void Restore_WithIntegrations_KeepsThemInIntegrations()
  {
    // Given
    BuildUnit web = new BuildUnit(WebId, "Web", null, null, OrdersId);
    BuildUnit domain = new BuildUnit(DomainId, "Domain", null, null, OrdersId);
    Component orders = new Component(OrdersId, "Orders", null, SystemId, new[] { web, domain });
    Integration link = PackageLink(WebId, DomainId);

    // When
    SoftwareSystem system = SoftwareSystem.Restore(SystemId, "Shop", null, null, null, new[] { orders }, new[] { link });

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Fact]
  public void LinkTargetsFor_PackageManager_GivesThePackagePairForEveryOtherBuildUnitInTheComponent()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain", "data");
    system.AddComponent(ItemId.Parse("billing"), "Billing", null);
    system.AddBuildUnit(ItemId.Parse("billing"), ItemId.Parse("worker"), "Worker", null, null);
    BuildUnitRef web = new BuildUnitRef(OrdersId, WebId);

    // When
    LinkTargets targets = system.LinkTargetsFor(web, IntegrationCatalog.PackageManagerId);

    // Then
    PatternPair pair = Assert.Single(targets.Pairs);
    Assert.Equal(IntegrationCatalog.PackageId, pair.Pair.TargetPointId);
    Assert.Equal(new[] { "data", "domain" }, targets.Verdicts.Keys.Select(id => id.Value).Order());
    Assert.All(targets.Verdicts.Values, verdict => Assert.Equal(pair, verdict.Pair));
    Assert.All(targets.Verdicts.Values, verdict => Assert.Null(verdict.RefusedReason));
  }

  [Fact]
  public void LinkTargetsFor_UnknownBuildUnitOrPoint_Throws()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    BuildUnitRef web = new BuildUnitRef(OrdersId, WebId);
    BuildUnitRef missing = new BuildUnitRef(OrdersId, ItemId.Parse("missing"));

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.LinkTargetsFor(missing, IntegrationCatalog.PackageManagerId));
    Assert.Throws<DomainRuleException>(() => system.LinkTargetsFor(web, ItemId.Parse("no-such-point")));
  }

  [Fact]
  public void LinkTargetsFor_TargetAlreadyLinkedByThisPair_IsRefusedAsAlreadyLinked()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));
    BuildUnitRef web = new BuildUnitRef(OrdersId, WebId);

    // When
    LinkTargets targets = system.LinkTargetsFor(web, IntegrationCatalog.PackageManagerId);

    // Then
    LinkVerdict verdict = targets.Verdicts[DomainId];
    Assert.Null(verdict.Pair);
    Assert.Equal(SoftwareSystem.AlreadyLinkedReason, verdict.RefusedReason);
  }

  [Fact]
  public void LinkTargetsFor_TargetLinkedByTheOtherPair_IsStillATarget()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));
    BuildUnitRef web = new BuildUnitRef(OrdersId, WebId);

    // When
    LinkTargets targets = system.LinkTargetsFor(web, IntegrationCatalog.SourceReferenceId);

    // Then
    LinkVerdict verdict = targets.Verdicts[DomainId];
    Assert.Equal(IntegrationCatalog.SourceCodeId, verdict.Pair?.Pair.TargetPointId);
  }

  [Fact]
  public void LinkTargetsFor_TargetThatLinksStraightBackToTheSource_IsRefusedAsALoop()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));
    BuildUnitRef domain = new BuildUnitRef(OrdersId, DomainId);

    // When
    LinkTargets targets = system.LinkTargetsFor(domain, IntegrationCatalog.PackageManagerId);

    // Then
    LinkVerdict verdict = targets.Verdicts[WebId];
    Assert.Null(verdict.Pair);
    Assert.Equal(SoftwareSystem.LoopReason, verdict.RefusedReason);
  }

  [Fact]
  public void LinkTargetsFor_TargetThatLeadsBackThroughBothPairsOfThePattern_IsRefusedAsALoop()
  {
    // Given
    ItemId dataId = ItemId.Parse("data");
    SoftwareSystem system = RestoreOrders(
      new[] { "web", "domain", "data" },
      PackageLink(WebId, DomainId),
      SourceLink(DomainId, dataId));
    BuildUnitRef data = new BuildUnitRef(OrdersId, dataId);

    // When
    LinkTargets targets = system.LinkTargetsFor(data, IntegrationCatalog.PackageManagerId);

    // Then
    LinkVerdict verdict = targets.Verdicts[WebId];
    Assert.Null(verdict.Pair);
    Assert.Equal(SoftwareSystem.LoopReason, verdict.RefusedReason);
  }

  [Fact]
  public void AddIntegration_ValidLink_IsAdded()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    Integration link = PackageLink(WebId, DomainId);

    // When
    system.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Theory]
  [InlineData("missing build unit")]
  [InlineData("same build unit")]
  [InlineData("different components")]
  [InlineData("pair not in pattern")]
  [InlineData("unknown point")]
  [InlineData("already linked")]
  [InlineData("loop")]
  public void AddIntegration_BreaksARule_ThrowsAndChangesNothing(string rule)
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    system.AddComponent(ItemId.Parse("billing"), "Billing", null);
    system.AddBuildUnit(ItemId.Parse("billing"), ItemId.Parse("worker"), "Worker", null, null);
    system.AddIntegration(PackageLink(WebId, DomainId));
    Integration broken = LinkBreaking(rule);

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.AddIntegration(broken));
    Assert.Single(system.Integrations);
  }

  [Fact]
  public void RemoveIntegration_RemovesIt()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));

    // When
    system.RemoveIntegration(PackageLink(WebId, DomainId));

    // Then
    Assert.Empty(system.Integrations);
  }

  [Fact]
  public void RemoveIntegration_NoSuchLink_Throws()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" });

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.RemoveIntegration(PackageLink(WebId, DomainId)));
  }

  [Fact]
  public void RemoveBuildUnit_RemovesLinksBothWays()
  {
    // Given
    ItemId dataId = ItemId.Parse("data");
    SoftwareSystem system = RestoreOrders(
      new[] { "web", "domain", "data" },
      PackageLink(WebId, DomainId),
      PackageLink(DomainId, dataId),
      PackageLink(WebId, dataId));

    // When
    system.RemoveBuildUnit(OrdersId, DomainId);

    // Then
    Assert.Equal(PackageLink(WebId, dataId), Assert.Single(system.Integrations));
  }

  [Fact]
  public void RemoveComponent_RemovesItsLinks()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));

    // When
    system.RemoveComponent(OrdersId);

    // Then
    Assert.Empty(system.Integrations);
  }

  [Fact]
  public void EditBuildUnit_NewId_RePointsLinks()
  {
    // Given
    ItemId dataId = ItemId.Parse("data");
    ItemId coreId = ItemId.Parse("core");
    SoftwareSystem system = RestoreOrders(
      new[] { "web", "domain", "data" },
      PackageLink(WebId, DomainId),
      PackageLink(DomainId, dataId));

    // When
    system.EditBuildUnit(OrdersId, DomainId, coreId, "Core", null, null);

    // Then
    Assert.Equal(
      new[] { PackageLink(WebId, coreId), PackageLink(coreId, dataId) },
      system.Integrations);
  }

  [Fact]
  public void EditComponent_NewId_RePointsLinks()
  {
    // Given
    ItemId salesId = ItemId.Parse("sales");
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));

    // When
    system.EditComponent(OrdersId, salesId, "Sales", null);

    // Then
    Integration link = Assert.Single(system.Integrations);
    Assert.Equal(new BuildUnitRef(salesId, WebId), link.Source);
    Assert.Equal(new BuildUnitRef(salesId, DomainId), link.Target);
  }

  private static Integration LinkBreaking(string rule)
  {
    BuildUnitRef web = new BuildUnitRef(OrdersId, WebId);
    BuildUnitRef domain = new BuildUnitRef(OrdersId, DomainId);
    ItemId packageManager = IntegrationCatalog.PackageManagerId;
    ItemId package = IntegrationCatalog.PackageId;
    ItemId packageReference = IntegrationCatalog.PackageReferenceId;

    switch (rule)
    {
      case "missing build unit":
        return new Integration(web, packageManager, new BuildUnitRef(OrdersId, ItemId.Parse("missing")), package, packageReference);
      case "same build unit":
        return new Integration(web, packageManager, web, package, packageReference);
      case "different components":
        return new Integration(web, packageManager, new BuildUnitRef(ItemId.Parse("billing"), ItemId.Parse("worker")), package, packageReference);
      case "pair not in pattern":
        return new Integration(web, packageManager, domain, IntegrationCatalog.SourceCodeId, packageReference);
      case "unknown point":
        return new Integration(web, ItemId.Parse("no-such-point"), domain, package, packageReference);
      case "already linked":
        return PackageLink(WebId, DomainId);
      default:
        return PackageLink(DomainId, WebId);
    }
  }

  private static SoftwareSystem RestoreOrders(string[] buildUnitIds, params Integration[] links)
  {
    List<BuildUnit> buildUnits = buildUnitIds
      .Select(id => new BuildUnit(ItemId.Parse(id), id, null, null, OrdersId))
      .ToList();
    Component orders = new Component(OrdersId, "Orders", null, SystemId, buildUnits);
    return SoftwareSystem.Restore(SystemId, "Shop", null, null, null, new[] { orders }, links);
  }

  private static Integration SourceLink(ItemId sourceId, ItemId targetId)
  {
    BuildUnitRef source = new BuildUnitRef(OrdersId, sourceId);
    BuildUnitRef target = new BuildUnitRef(OrdersId, targetId);

    return new Integration(
      source,
      IntegrationCatalog.SourceReferenceId,
      target,
      IntegrationCatalog.SourceCodeId,
      IntegrationCatalog.PackageReferenceId);
  }

  private static SoftwareSystem NewSystemWithOrders(params string[] buildUnitIds)
  {
    SoftwareSystem system = new SoftwareSystem(SystemId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    foreach (string buildUnitId in buildUnitIds)
    {
      system.AddBuildUnit(OrdersId, ItemId.Parse(buildUnitId), buildUnitId, null, null);
    }

    return system;
  }

  private static Integration PackageLink(ItemId sourceId, ItemId targetId)
  {
    BuildUnitRef source = new BuildUnitRef(OrdersId, sourceId);
    BuildUnitRef target = new BuildUnitRef(OrdersId, targetId);

    return new Integration(
      source,
      IntegrationCatalog.PackageManagerId,
      target,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
  }
}
