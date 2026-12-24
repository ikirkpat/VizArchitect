using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemCopyTests
{
  [Fact]
  public void Copy_IsIndependentOfTheOriginal()
  {
    // Given
    SoftwareSystem original = new SoftwareSystem(ItemId.Parse("shop"), "Shop", "Sells");
    original.AddComponent(ItemId.Parse("billing"), "Billing", null);
    original.AddExternalSystem(ItemId.Parse("bank"), "Bank", null);

    // When
    SoftwareSystem copy = original.Copy();
    copy.AddComponent(ItemId.Parse("orders"), "Orders", null);
    copy.EditDetails(ItemId.Parse("store"), "Store", null);

    // Then
    Assert.Equal("Shop", original.Name);
    Assert.Single(original.Components);
    Assert.Equal(2, copy.Components.Count);
    Assert.Single(copy.ExternalSystems);
  }

  [Fact]
  public void Copy_KeepsRegions()
  {
    // Given
    RegionColor pink = RegionColor.Parse("#F8BBD0");
    SoftwareSystem original = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    original.AddRegion(new Region(ItemId.Parse("domain"), "Domain", pink, MapLevelKey.ForSystem()));

    // When
    SoftwareSystem copy = original.Copy();
    copy.AddRegion(new Region(ItemId.Parse("data"), "Data", pink, MapLevelKey.ForSystem()));

    // Then
    Assert.Equal(2, copy.Regions.Count);
    Assert.Same(copy.Regions[0], Assert.Single(original.Regions));
  }

  [Fact]
  public void Snapshot_KeepsPlansAndIsUnchangedByLaterEdits()
  {
    // Given
    SoftwareSystem original = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    original.AddComponent(ItemId.Parse("billing"), "Billing", null);
    original.AddPlan(ItemId.Parse("next"), "Next", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch);

    // When
    SoftwareSystem snapshot = original.Snapshot();
    original.AddComponent(ItemId.Parse("orders"), "Orders", null);

    // Then
    Assert.Single(snapshot.Plans);
    Assert.Single(snapshot.Components);
  }

  [Fact]
  public void MarkRemoved_KeepsTheItemAndItsIdTaken()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(ItemId.Parse("billing"), "Billing", null);
    PlanItemRef billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));

    // When
    system.MarkRemoved(billing);

    // Then
    Assert.True(system.IsRemoved(billing));
    Assert.Single(system.Components);
    Assert.Throws<DomainRuleException>(() => system.AddComponent(ItemId.Parse("billing"), "Other", null));
    Assert.Throws<DomainRuleException>(() => system.MarkRemoved(PlanItemRef.ForComponent(ItemId.Parse("gone"))));
  }

  [Fact]
  public void Copy_KeepsPackageGroups()
  {
    // Given
    SoftwareSystem original = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ExternalPackage serilog = new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>());
    original.SetExternalPackages(new[] { serilog });
    original.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);

    // When
    SoftwareSystem copy = original.Copy();

    // Then
    PackageGroup group = Assert.Single(copy.PackageGroups);
    Assert.Equal(ItemId.Parse("logging"), group.Id);
  }
}
