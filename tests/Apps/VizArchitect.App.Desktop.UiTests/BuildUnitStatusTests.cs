using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class BuildUnitStatusTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");

  [AvaloniaFact]
  public void BuildUnitBox_ShowsNeverGenerated()
  {
    // When
    MapCanvas canvas = ShowOrders(openSystem => { }, out _);

    // Then
    Assert.Equal(MapText.NeverGenerated, canvas.StatusTextOf(ApiId.Value));
    Assert.Empty(canvas.BadgesOf(ApiId.Value));
  }

  [AvaloniaFact]
  public void BuildUnitBox_CodeNotFound_ShowsBadgeWithReason()
  {
    // Given
    BuildUnitRef api = new BuildUnitRef(OrdersId, ApiId);
    MapCanvas canvas = ShowOrders(
      openSystem =>
      {
        openSystem.FailGenerateWith(api, "Not restored.");
        openSystem.GenerateCode(new[] { api }, new RecordingProgress<GenerationProgressDto>()).GetAwaiter().GetResult();
      },
      out MainWindow window);

    // When
    ShownBadge badge = Assert.Single(canvas.BadgesOf(ApiId.Value));
    Point spot = canvas.Viewport.ToScreenPoint(badge.Spot.Center);
    window.MouseMove(canvas.TranslatePoint(spot, window)!.Value);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(MapText.CodeNotFound, badge.Text);
    Assert.Equal("Not restored.", badge.Tooltip);
    Assert.Equal("Not restored.", ToolTip.GetTip(canvas));
  }

  [AvaloniaFact]
  public void BuildUnitBox_MarkedNew_ShowsNewBadge()
  {
    // When
    MapCanvas canvas = ShowOrders(openSystem => openSystem.MarkNew(new BuildUnitRef(OrdersId, ApiId)), out _);

    // Then
    ShownBadge badge = Assert.Single(canvas.BadgesOf(ApiId.Value));
    Assert.Equal(MapText.New, badge.Text);
    Assert.Null(badge.Tooltip);
  }

  private static MapCanvas ShowOrders(Action<FakeOpenSystem> prepare, out MainWindow window)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    prepare(openSystem);
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
