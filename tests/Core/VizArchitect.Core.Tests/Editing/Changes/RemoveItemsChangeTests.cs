using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class RemoveItemsChangeTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");

  [Fact]
  public void ApplyTo_RemovesEveryItemSkipsGoneOnesAndMergesFiles()
  {
    // Given
    SoftwareSystem system = Shop();
    RemoveItemsChange change = new RemoveItemsChange(new[]
    {
      PlanItemRef.ForComponent(OrdersId),
      PlanItemRef.ForBuildUnit(OrdersId, ApiId),
      PlanItemRef.ForExternalSystem(PaymentsId),
    });

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(BillingId, Assert.Single(system.Components).Id);
    Assert.Empty(system.ExternalSystems);
    Assert.Empty(change.Refused);
    Assert.Contains(ItemRef.ForComponent(OrdersId), change.FilesToDelete);
    Assert.Contains(ItemRef.ForExternalSystem(PaymentsId), change.FilesToDelete);
    Assert.Empty(change.FilesToWrite.Intersect(change.FilesToDelete));
    ChangeSummary summary = change.Summary!;
    Assert.Equal(ChangeAction.Removed, summary.Action);
    Assert.Null(summary.ItemKind);
    Assert.Equal(new[] { "Orders", "Payments" }, summary.ItemNames);
    Assert.Equal(2, summary.Count);
    Assert.Equal(0, summary.RefusedCount);
  }

  [Fact]
  public void ApplyTo_WithARefusedItem_RemovesTheRestAndCountsTheRefused()
  {
    // Given
    SoftwareSystem system = Shop();
    system.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    RemoveItemsChange change = new RemoveItemsChange(new[]
    {
      PlanItemRef.ForExternalSystem(PaymentsId),
      PlanItemRef.ForPackage(system.ExternalPackages[0].Key),
    });

    // When
    change.ApplyTo(system);

    // Then
    Assert.Empty(system.ExternalSystems);
    Assert.Single(system.ExternalPackages);
    string refused = Assert.Single(change.Refused);
    Assert.Contains("Serilog", refused);
    Assert.Equal(1, change.Summary!.Count);
    Assert.Equal(1, change.Summary.RefusedCount);
    Assert.Equal(ItemKind.ExternalSystem, change.Summary.ItemKind);
  }

  private static SoftwareSystem Shop()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddComponent(BillingId, "Billing", null);
    system.AddBuildUnit(OrdersId, ApiId, "API", null, null);
    system.AddExternalSystem(PaymentsId, "Payments", null);
    return system;
  }
}
