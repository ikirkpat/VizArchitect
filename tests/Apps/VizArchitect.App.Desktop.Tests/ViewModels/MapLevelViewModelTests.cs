using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class MapLevelViewModelTests
{
  private const string FolderPath = "/systems/shop";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");

  [Fact]
  public void BoxMenu_ChangedBoxUnderAPlan_HasRevertChange()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { });

    // When
    level.SelectedBox = level.Boxes.Single(box => box.Key == OrdersId.Value);

    // Then
    MapMenuItemViewModel revert = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
    revert.Command.Execute(null);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { PlanItemRef.ForComponent(OrdersId) }, write.Arguments);
  }

  [Fact]
  public void BoxMenu_UnchangedBox_HasNoRevertChange()
  {
    // Given
    FakeOpenSystem openSystem = ShopWithAPlanOpen();
    SystemLevelViewModel level = new SystemLevelViewModel(openSystem, new ScriptedDialogService(), componentId => { });

    // When
    level.SelectedBox = level.Boxes.Single(box => box.Key == BillingId.Value);

    // Then
    Assert.DoesNotContain(level.BoxMenuItems, item => item.Header == MapText.RevertChange);
  }

  private static FakeOpenSystem ShopWithAPlanOpen()
  {
    PlanStatusDto renamed = new PlanStatusDto(new[] { PlanStatus.Renamed }, null);
    PlanStatusDto unchanged = new PlanStatusDto(new[] { PlanStatus.Unchanged }, null);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), renamed);
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>(), unchanged);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, billing } };
    FakeOpenSystem openSystem = new FakeOpenSystem(shop, FolderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch));
    openSystem.OpenPlan(PlanId);
    openSystem.PlanChanges = new[]
    {
      new PlanChangeDto(PlanItemRef.ForComponent(OrdersId), "Orders", "«component»", renamed, null, null, null, Array.Empty<PlanChangeDto>()),
    };
    return openSystem;
  }
}
