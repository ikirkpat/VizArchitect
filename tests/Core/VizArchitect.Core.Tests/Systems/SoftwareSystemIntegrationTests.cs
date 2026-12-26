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
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId EmailId = ItemId.Parse("email");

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
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);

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
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);
    LinkEnd missing = LinkEnd.ForBuildUnit(OrdersId, ItemId.Parse("missing"));

    // When / Then
    Assert.Throws<DomainRuleException>(() => system.LinkTargetsFor(missing, IntegrationCatalog.PackageManagerId));
    Assert.Throws<DomainRuleException>(() => system.LinkTargetsFor(web, ItemId.Parse("no-such-point")));
  }

  [Fact]
  public void LinkTargetsFor_TargetAlreadyLinkedByThisPair_IsRefusedAsAlreadyLinked()
  {
    // Given
    SoftwareSystem system = RestoreOrders(new[] { "web", "domain" }, PackageLink(WebId, DomainId));
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);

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
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);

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
    LinkEnd domain = LinkEnd.ForBuildUnit(OrdersId, DomainId);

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
    LinkEnd data = LinkEnd.ForBuildUnit(OrdersId, dataId);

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
  [InlineData("pair not in pattern")]
  [InlineData("unknown point")]
  [InlineData("already linked")]
  [InlineData("loop")]
  public void AddIntegration_BreaksARule_ThrowsAndChangesNothing(string rule)
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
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
    Assert.Equal(LinkEnd.ForBuildUnit(salesId, WebId), link.Source);
    Assert.Equal(LinkEnd.ForBuildUnit(salesId, DomainId), link.Target);
  }

  [Fact]
  public void AddIntegration_FromTheOpenSystemToAnExternalSystem_AddsIt()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    Integration link = CallsOutTo(LinkEnd.ForSystem(SystemId), LinkEnd.ForExternalSystem(PaymentsId));

    // When
    system.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Fact]
  public void AddIntegration_FromAnExternalSystemToTheOpenSystem_AddsIt()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    Integration link = CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(SystemId));

    // When
    system.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Fact]
  public void AddIntegration_BetweenTwoExternalSystems_AddsIt()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments", "email");
    Integration link = CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForExternalSystem(EmailId));

    // When
    system.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Fact]
  public void AddIntegration_FromASystemToItself_Throws()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    LinkEnd payments = LinkEnd.ForExternalSystem(PaymentsId);
    Integration link = CallsOutTo(payments, payments);

    // When / Then
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(link));
    Assert.Equal(SoftwareSystem.SelfLinkReason, exception.Message);
  }

  [Fact]
  public void AddIntegration_FromABuildUnitToASystem_Throws()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web");
    system.AddExternalSystem(PaymentsId, "Payments", null);

    Integration link = new Integration(
      LinkEnd.ForBuildUnit(OrdersId, WebId),
      IntegrationCatalog.SystemDependencyId,
      LinkEnd.ForExternalSystem(PaymentsId),
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);

    // When / Then
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(link));
    Assert.Equal(SoftwareSystem.OtherLevelReason, exception.Message);
  }

  [Fact]
  public void AddIntegration_SameSystemsSamePairTwice_ThrowsAlreadyLinked()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    Integration link = CallsOutTo(LinkEnd.ForSystem(SystemId), LinkEnd.ForExternalSystem(PaymentsId));
    system.AddIntegration(link);

    // When / Then
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(link));
    Assert.Equal(SoftwareSystem.AlreadyLinkedReason, exception.Message);
  }

  [Fact]
  public void AddIntegration_EachWayBetweenTwoSystems_AddsBoth()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    Integration outward = CallsOutTo(LinkEnd.ForSystem(SystemId), LinkEnd.ForExternalSystem(PaymentsId));
    Integration back = CallsOutTo(LinkEnd.ForExternalSystem(PaymentsId), LinkEnd.ForSystem(SystemId));

    // When
    system.AddIntegration(outward);
    system.AddIntegration(back);

    // Then
    Assert.Equal(new[] { outward, back }, system.Integrations);
  }

  [Fact]
  public void LinkTargetsFor_FromASystem_GivesAVerdictForEveryOtherSystem()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments", "email");
    system.AddIntegration(CallsOutTo(LinkEnd.ForSystem(SystemId), LinkEnd.ForExternalSystem(EmailId)));

    // When
    LinkTargets targets = system.LinkTargetsFor(LinkEnd.ForSystem(SystemId), IntegrationCatalog.SystemDependencyId);

    // Then
    PatternPair pair = Assert.Single(targets.Pairs);
    Assert.Equal(IntegrationCatalog.CallsOutToId, pair.Pattern.Id);
    Assert.Equal(new[] { PaymentsId, EmailId }, targets.Verdicts.Keys);
    Assert.Equal(pair, targets.Verdicts[PaymentsId].Pair);
    Assert.Equal(SoftwareSystem.AlreadyLinkedReason, targets.Verdicts[EmailId].RefusedReason);
  }

  [Fact]
  public void RemoveIntegration_BetweenSystems_RemovesIt()
  {
    // Given
    SoftwareSystem system = NewSystemWithExternals("payments");
    Integration link = CallsOutTo(LinkEnd.ForSystem(SystemId), LinkEnd.ForExternalSystem(PaymentsId));
    system.AddIntegration(link);

    // When
    system.RemoveIntegration(link);

    // Then
    Assert.Empty(system.Integrations);
  }

  private static Integration LinkBreaking(string rule)
  {
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);
    LinkEnd domain = LinkEnd.ForBuildUnit(OrdersId, DomainId);
    ItemId packageManager = IntegrationCatalog.PackageManagerId;
    ItemId package = IntegrationCatalog.PackageId;
    ItemId packageReference = IntegrationCatalog.PackageReferenceId;

    switch (rule)
    {
      case "missing build unit":
        return new Integration(web, packageManager, LinkEnd.ForBuildUnit(OrdersId, ItemId.Parse("missing")), package, packageReference);
      case "same build unit":
        return new Integration(web, packageManager, web, package, packageReference);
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

  [Fact]
  public void AddIntegration_HandMadeBetweenBuildUnitsInDifferentComponents_IsAllowed()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web");
    system.AddComponent(PaymentsId, "Payments", null);
    system.AddBuildUnit(PaymentsId, DomainId, "Domain", null, null);
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, WebId);
    LinkEnd target = LinkEnd.ForBuildUnit(PaymentsId, DomainId);
    Integration link = new Integration(
      source,
      IntegrationCatalog.PackageManagerId,
      target,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);

    // When
    system.AddIntegration(link);

    // Then
    Assert.Equal(link, Assert.Single(system.Integrations));
  }

  [Fact]
  public void MoveBuildUnit_WithAHandMadeLinkToABuildUnitLeftBehind_KeepsTheLink()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    system.AddIntegration(PackageLink(WebId, DomainId));
    system.AddComponent(PaymentsId, "Payments", null);

    // When
    system.MoveBuildUnit(OrdersId, DomainId, PaymentsId);

    // Then
    Integration link = Assert.Single(system.Integrations);
    Assert.Equal(LinkEnd.ForBuildUnit(OrdersId, WebId), link.Source);
    Assert.Equal(LinkEnd.ForBuildUnit(PaymentsId, DomainId), link.Target);
    SoftwareSystem reloaded = SoftwareSystem.Restore(SystemId, "Shop", null, null, null, system.Components, system.Integrations);
    Assert.Single(reloaded.Integrations);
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
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);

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
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, targetId);

    return new Integration(
      source,
      IntegrationCatalog.PackageManagerId,
      target,
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
  }

  private static SoftwareSystem NewSystemWithExternals(params string[] externalSystemIds)
  {
    SoftwareSystem system = new SoftwareSystem(SystemId, "Shop", null);
    foreach (string externalSystemId in externalSystemIds)
    {
      system.AddExternalSystem(ItemId.Parse(externalSystemId), externalSystemId, null);
    }

    return system;
  }

  private static Integration CallsOutTo(LinkEnd source, LinkEnd target)
  {
    return new Integration(
      source,
      IntegrationCatalog.SystemDependencyId,
      target,
      IntegrationCatalog.SystemDependencyTargetId,
      IntegrationCatalog.CallsOutToId);
  }

  [Fact]
  public void AddIntegration_CodeEnd_ThrowsFromCodeOnly()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    CodeOwner owner = CodeOwner.ForBuildUnit(OrdersId, WebId);
    LinkEnd source = LinkEnd.ForCode(ItemKind.Member, owner, CodeKey.Parse("M:Web.Page.Show"));
    LinkEnd target = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForBuildUnit(OrdersId, DomainId), CodeKey.Parse("M:Domain.Order.Save"));
    Integration call = new Integration(source, IntegrationCatalog.ReferenceId, target, IntegrationCatalog.TargetId, IntegrationCatalog.CallsId);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(call));

    // Then
    Assert.Equal(SoftwareSystem.FromCodeOnlyReason, exception.Message);
  }

  [Fact]
  public void AddIntegration_RollUpOnlyPattern_ThrowsRollUpOnly()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    LinkEnd source = LinkEnd.ForBuildUnit(OrdersId, WebId);
    LinkEnd target = LinkEnd.ForBuildUnit(OrdersId, DomainId);
    Integration references = new Integration(source, IntegrationCatalog.ReferrerId, target, IntegrationCatalog.ReferencedId, IntegrationCatalog.ReferencesId);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(references));

    // Then
    Assert.Equal(SoftwareSystem.RollUpOnlyReason, exception.Message);
    Assert.Empty(system.Integrations);
  }

  [Fact]
  public void RemoveIntegration_FoundInCode_Throws()
  {
    // Given
    SoftwareSystem system = NewSystemWithOrders("web", "domain");
    LinkEnd web = LinkEnd.ForBuildUnit(OrdersId, WebId);
    LinkEnd domain = LinkEnd.ForBuildUnit(OrdersId, DomainId);
    system.ReplaceCodeSourceReferences(web, new[] { domain });
    Integration handMade = SourceLink(WebId, DomainId);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.RemoveIntegration(handMade));

    // Then
    Assert.Equal(SoftwareSystem.FoundInCodeReason, exception.Message);
    Assert.True(Assert.Single(system.Integrations).IsFromCode);
  }

  [Fact]
  public void AddIntegration_DependsOnThatMakesALoop_Throws()
  {
    // Given
    SoftwareSystem system = SystemWithRegions(NewRegion("ui"), NewRegion("app"), NewRegion("domain"));
    system.AddIntegration(DependsOn("ui", "app"));
    system.AddIntegration(DependsOn("app", "domain"));

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(DependsOn("domain", "ui")));

    // Then
    Assert.Equal(SoftwareSystem.LoopReason, exception.Message);
    Assert.Equal(2, system.Integrations.Count);
  }

  [Fact]
  public void AddIntegration_ResultsInCallsToThatLoops_IsAllowed()
  {
    // Given
    SoftwareSystem system = SystemWithRegions(NewRegion("ui"), NewRegion("app"));
    system.AddIntegration(ResultsInCallsTo("ui", "app"));

    // When
    system.AddIntegration(ResultsInCallsTo("app", "ui"));

    // Then
    Assert.Equal(2, system.Integrations.Count);
  }

  [Theory]
  [InlineData("outer", "inner")]
  [InlineData("inner", "outer")]
  public void AddIntegration_BetweenARegionAndOneInsideIt_Throws(string source, string target)
  {
    // Given
    Region outer = NewRegion("outer");
    Region between = NewRegion("between") with { ParentId = outer.Id };
    Region inner = NewRegion("inner") with { ParentId = between.Id };
    SoftwareSystem system = SystemWithRegions(outer, between, inner);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => system.AddIntegration(ResultsInCallsTo(source, target)));

    // Then
    Assert.Equal(SoftwareSystem.RegionInsideOtherReason, exception.Message);
    Assert.Empty(system.Integrations);
  }

  [Fact]
  public void AddIntegration_BetweenLayersOfAnOnion_IsAllowed()
  {
    // Given
    Region inner = NewRegion("inner");
    Region outer = NewRegion("outer") with { IsHollow = true, MiddleRegionId = inner.Id };
    SoftwareSystem system = SystemWithRegions(outer, inner);

    // When
    system.AddIntegration(DependsOn("outer", "inner"));

    // Then
    Assert.Single(system.Integrations);
  }

  [Fact]
  public void AddIntegration_BetweenARegionAndABuildUnitOrSystem_ThrowsOtherLevel()
  {
    // Given
    SoftwareSystem system = SystemWithRegions(NewRegion("ui"));
    LinkEnd ui = LinkEnd.ForRegion(ItemId.Parse("ui"));
    Integration toSystem = DependsOn("ui", "ui") with { Target = LinkEnd.ForSystem(SystemId) };
    Integration fromSystem = CallsOutTo(LinkEnd.ForSystem(SystemId), ui);

    // When
    DomainRuleException toSystemException = Assert.Throws<DomainRuleException>(() => system.AddIntegration(toSystem));
    DomainRuleException fromSystemException = Assert.Throws<DomainRuleException>(() => system.AddIntegration(fromSystem));

    // Then
    Assert.Equal(SoftwareSystem.OtherLevelReason, toSystemException.Message);
    Assert.Equal(SoftwareSystem.OtherLevelReason, fromSystemException.Message);
  }

  [Fact]
  public void LinkTargetsFor_ARegion_GivesAVerdictForEveryOtherRegion()
  {
    // Given
    Region outer = NewRegion("outer");
    Region inner = NewRegion("inner") with { ParentId = outer.Id };
    SoftwareSystem system = SystemWithRegions(outer, inner, NewRegion("other"));

    // When
    LinkTargets targets = system.LinkTargetsFor(LinkEnd.ForRegion(inner.Id), IntegrationCatalog.DependentRegionId);

    // Then
    Assert.Equal(new[] { "other", "outer" }, targets.Verdicts.Keys.Select(id => id.Value).Order());
    Assert.Equal(SoftwareSystem.RegionInsideOtherReason, targets.Verdicts[outer.Id].RefusedReason);
    Assert.Equal(IntegrationCatalog.NeededRegionId, targets.Verdicts[ItemId.Parse("other")].Pair?.Pair.TargetPointId);
  }

  private static Integration DependsOn(string source, string target)
  {
    return new Integration(
      LinkEnd.ForRegion(ItemId.Parse(source)),
      IntegrationCatalog.DependentRegionId,
      LinkEnd.ForRegion(ItemId.Parse(target)),
      IntegrationCatalog.NeededRegionId,
      IntegrationCatalog.DependsOnId);
  }

  private static Integration ResultsInCallsTo(string source, string target)
  {
    return new Integration(
      LinkEnd.ForRegion(ItemId.Parse(source)),
      IntegrationCatalog.CallingRegionId,
      LinkEnd.ForRegion(ItemId.Parse(target)),
      IntegrationCatalog.CalledRegionId,
      IntegrationCatalog.ResultsInCallsToId);
  }

  private static Region NewRegion(string id)
  {
    return new Region(ItemId.Parse(id), id, RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
  }

  private static SoftwareSystem SystemWithRegions(params Region[] regions)
  {
    return SoftwareSystem.Restore(SystemId, "Shop", null, null, null, Array.Empty<Component>(), regions: regions);
  }
}
