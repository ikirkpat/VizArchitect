using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class ChangeSummaryCoverageTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId WebId = ItemId.Parse("web");
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly ItemId BankId = ItemId.Parse("bank");
  private static readonly ItemId PlanId = ItemId.Parse("next");

  [Fact]
  public void EveryChangeClass_SetsASummaryWhenApplied()
  {
    // Given
    IReadOnlyList<Func<SoftwareSystem, ISystemChange>> samples = Samples();
    List<string> withoutSummary = new List<string>();
    HashSet<Type> sampled = new HashSet<Type>();

    // When
    foreach (Func<SoftwareSystem, ISystemChange> sample in samples)
    {
      SoftwareSystem system = SampleSystem();
      ISystemChange change = sample(system);
      change.ApplyTo(system);
      sampled.Add(change.GetType());
      if (change.Summary is null)
      {
        withoutSummary.Add(change.GetType().Name);
      }
    }

    // Then
    IEnumerable<Type> changeTypes = typeof(ISystemChange).Assembly.GetTypes()
      .Where(type => typeof(ISystemChange).IsAssignableFrom(type) && type.IsClass && !type.IsAbstract);
    Assert.Empty(changeTypes.Where(type => !sampled.Contains(type)).Select(type => type.Name));
    Assert.Empty(withoutSummary);
  }

  // One change of each kind, each made against a fresh sample system (some prepare it first).
  private static IReadOnlyList<Func<SoftwareSystem, ISystemChange>> Samples()
  {
    FakeClock clock = FakeClock.AtTen();
    PlanEdit addShipping = new PlanEdit(PlanEditKind.Add, PlanItemRef.ForComponent(ItemId.Parse("shipping")), NameFields("Shipping"));

    return new List<Func<SoftwareSystem, ISystemChange>>
    {
      system => new AddComponentChange(ItemId.Parse("billing"), "Billing", null),
      system => new EditComponentChange(OrdersId, OrdersId, "Orders and returns", null),
      system => new RemoveComponentChange(OrdersId),
      system => new AddBuildUnitChange(OrdersId, ItemId.Parse("api"), "API", null, null),
      system => new EditBuildUnitChange(OrdersId, WebId, WebId, "Website", null, null),
      system => new RemoveBuildUnitChange(OrdersId, WebId),
      system =>
      {
        system.AddComponent(ItemId.Parse("billing"), "Billing", null);
        return new MoveBuildUnitsChange(new[] { new BuildUnitKey(OrdersId, WebId) }, ItemId.Parse("billing"));
      },
      system => new AddExternalSystemChange(ItemId.Parse("mail"), "Mail", null),
      system => new EditExternalSystemChange(BankId, BankId, "Big bank", null),
      system => new RemoveExternalSystemChange(BankId),
      system => new AddIntegrationChange(WebToDomain()),
      system =>
      {
        system.AddIntegration(WebToDomain());
        return new RemoveIntegrationChange(WebToDomain());
      },
      system => new EditSystemDetailsChange(ShopId, "Big shop", null),
      system => new SetSharedCodeLocationChange("../code"),
      system => new SetCodeArtifactsPlaceChange(CodeArtifactsStorage.SystemFiles, null),
      system => new CreateSystemChange(),
      system => new AddPackageGroupChange(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null),
      system => new MovePackagesToGroupChange(new[] { "Serilog" }, null, null),
      system =>
      {
        system.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
        return new EditPackageGroupChange(ItemId.Parse("logging"), ItemId.Parse("logging"), "Log writers", null);
      },
      system =>
      {
        system.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
        return new RemovePackageGroupChange(ItemId.Parse("logging"));
      },
      system => new AddRegionChange(SampleRegion("core", "Core")),
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        return new EditRegionChange(ItemId.Parse("core"), ItemId.Parse("core"), "Center", null, RegionShape.Oval, false, RegionColor.Parse("#F8BBD0"));
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        return new RemoveRegionChange(ItemId.Parse("core"));
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        RegionItem item = new RegionItem(CodeOwner.ForComponent(system.Components[0].Id), null);
        RegionMove move = new RegionMove(new[] { item }, ItemId.Parse("core"));
        return new MoveToRegionChange(move, MapLevelKey.ForSystem(), Array.Empty<RegionPlace>());
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        RegionArrangement turned = new RegionArrangement(MapLevelKey.ForSystem()) { Rotation = 30 };
        return new ArrangeRegionsChange(new[] { new RegionPlace(ItemId.Parse("core"), turned) });
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        RegionArrangement turned = new RegionArrangement(MapLevelKey.ForSystem()) { Rotation = 30 };
        system.ArrangeRegions(new[] { new RegionPlace(ItemId.Parse("core"), turned) });
        return new ResetRegionsChange(MapLevelKey.ForSystem(), null);
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        system.AddRegion(SampleRegion("ring", "Ring") with { IsHollow = true });
        return new SurroundRegionChange(ItemId.Parse("core"), ItemId.Parse("ring"), MapLevelKey.ForSystem(), Array.Empty<RegionPlace>());
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        return new AddSubRegionChange(SampleRegion("part", "Part") with { ParentId = ItemId.Parse("core") });
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        system.AddRegion(SampleRegion("part", "Part") with { ParentId = ItemId.Parse("core") });
        return new MakeSubRegionChange(ItemId.Parse("part"));
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        system.AddSubRegion(SampleRegion("part", "Part") with { ParentId = ItemId.Parse("core") });
        return new MoveSubRegionChange(ItemId.Parse("part"), null, MapLevelKey.ForSystem());
      },
      system =>
      {
        system.AddRegion(SampleRegion("core", "Core"));
        system.AddSubRegion(SampleRegion("part", "Part") with { ParentId = ItemId.Parse("core") });
        return new ShareRegionEquallyChange(ItemId.Parse("core"), null, MapLevelKey.ForSystem());
      },
      system => new RemoveItemsChange(new[] { VizArchitect.Core.Planning.PlanItemRef.ForComponent(system.Components[0].Id) }),
      system => new GenerateCodeChange(Array.Empty<PlannedBuildUnit>(), Array.Empty<ReadOutcome>(), Array.Empty<ExternalPackage>(), clock.Now),
      system => new StartPlanChange(ItemId.Parse("later"), "Later", null, Array.Empty<string>(), clock),
      system => new EditPlanChange(PlanPlace.InPlansFolderFor(PlanId), PlanId, "Next up", null, Array.Empty<string>(), clock),
      system => new DeletePlanChange(PlanPlace.InPlansFolderFor(PlanId)),
      system => new MovePlanChange(PlanPlace.InPlansFolderFor(PlanId), PlanPlace.AtFile("/archive/next.vap")),
      system => new SetPlanEntryChange(PlanPlace.InPlansFolderFor(PlanId), addShipping, clock),
      system =>
      {
        new SetPlanEntryChange(PlanPlace.InPlansFolderFor(PlanId), addShipping, clock).ApplyTo(system);
        return new RevertPlanItemChange(PlanPlace.InPlansFolderFor(PlanId), PlanItemRef.ForComponent(ItemId.Parse("shipping")), clock);
      },
    };
  }

  private static Region SampleRegion(string id, string name)
  {
    return new Region(ItemId.Parse(id), name, RegionColor.Parse("#F8BBD0"), MapLevelKey.ForSystem()) { Shape = RegionShape.Circle };
  }

  private static SoftwareSystem SampleSystem()
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, WebId, "Web", null, null);
    system.AddBuildUnit(OrdersId, DomainId, "Domain", null, null);
    system.AddExternalSystem(BankId, "Bank", null);
    system.AddPlan(PlanId, "Next", null, Array.Empty<string>(), FakeClock.AtTen().Now);
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "1.0.0", false, Array.Empty<CodeNode>()) });
    return system;
  }

  private static Integration WebToDomain()
  {
    return new Integration(
      LinkEnd.ForBuildUnit(OrdersId, WebId),
      IntegrationCatalog.PackageManagerId,
      LinkEnd.ForBuildUnit(OrdersId, DomainId),
      IntegrationCatalog.PackageId,
      IntegrationCatalog.PackageReferenceId);
  }

  private static IReadOnlyDictionary<string, string?> NameFields(string name)
  {
    return new Dictionary<string, string?> { [PlanFields.Name] = name, [PlanFields.Description] = null };
  }
}
