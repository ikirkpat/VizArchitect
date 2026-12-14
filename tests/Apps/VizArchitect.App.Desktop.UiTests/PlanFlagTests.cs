using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanFlagTests
{
  private const string Reason = "There's already a component named Billing.";
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");

  [AvaloniaFact]
  public async Task OpenPlan_AChangeWhoseItemIsGone_ShowsAWarningBadge()
  {
    // Given
    MainWindowViewModel viewModel = NewShopWithAFlaggedRename(out FakeOpenSystem openSystem);
    MainWindow window = await OpenShop(viewModel);

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    ShownBadge badge = Assert.Single(canvas.BadgesOf(OrdersId.Value));
    Assert.Equal(MapText.PlanProblemBadge, badge.Text);
    Assert.Equal(Reason, badge.Tooltip);
  }

  private static MainWindowViewModel NewShopWithAFlaggedRename(out FakeOpenSystem openSystem)
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    PlanStatusDto flagged = new PlanStatusDto(new[] { PlanStatus.Renamed }, Reason);
    ComponentDto orders = new ComponentDto(OrdersId, "Orders", null, Array.Empty<BuildUnitDto>(), flagged);
    SystemDto shop = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders } };
    openSystem = new FakeOpenSystem(shop, folderPath, false);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
  }

  private static async Task<MainWindow> OpenShop(MainWindowViewModel viewModel)
  {
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystem.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }
}
