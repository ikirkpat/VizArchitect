using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class WorldViewTests
{
  private const string ShopKey = "shop";
  private const string PaymentsKey = "payments";

  [AvaloniaFact]
  public async Task ClickingWorld_ShowsTheOpenSystemAndItsExternalSystems()
  {
    // Given
    MainWindow window = await OpenShopWithPayments();
    MapCanvas canvas = CanvasOf(window);

    // When
    ClickWorldBreadcrumb(window);

    // Then
    Assert.IsType<WorldLevelViewModel>(canvas.Level);
    Assert.Equal(new[] { ShopKey, PaymentsKey }, canvas.LaidOutBoxes.Keys);
    Assert.Equal(new object?[] { MapText.World }, BreadcrumbButtons(window).Select(button => button.Content));
  }

  [AvaloniaFact]
  public async Task DoubleClickingTheOpenSystemBox_ShowsTheSystemLevel()
  {
    // Given
    MainWindow window = await OpenShopWithPayments();
    MapCanvas canvas = CanvasOf(window);
    ClickWorldBreadcrumb(window);
    Point shopCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[ShopKey].Center);

    // When
    DoubleClickAt(window, canvas, shopCenter);

    // Then
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
    Assert.Equal(new object?[] { MapText.World, "Shop" }, BreadcrumbButtons(window).Select(button => button.Content));
  }

  [AvaloniaFact]
  public async Task DoubleClickingAnExternalSystem_StaysOnTheWorldView()
  {
    // Given
    MainWindow window = await OpenShopWithPayments();
    MapCanvas canvas = CanvasOf(window);
    ClickWorldBreadcrumb(window);
    Point paymentsCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[PaymentsKey].Center);

    // When
    DoubleClickAt(window, canvas, paymentsCenter);

    // Then
    Assert.IsType<WorldLevelViewModel>(canvas.Level);
  }

  private static async Task<MainWindow> OpenShopWithPayments()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    ExternalSystemDto payments = new ExternalSystemDto(ItemId.Parse(PaymentsKey), "Payments", null);

    SystemDto saved = new SystemDto(
      ItemId.Parse(ShopKey),
      "Shop",
      null,
      null,
      null,
      Array.Empty<ComponentDto>(),
      Array.Empty<IntegrationDto>(),
      new[] { payments },
      Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(),
      CodeGrouping.Namespace);

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, new FakeOpenSystem(saved, folderPath, false));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystem.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static void ClickWorldBreadcrumb(MainWindow window)
  {
    Button worldCrumb = BreadcrumbButtons(window).First();
    worldCrumb.Command!.Execute(worldCrumb.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static List<Button> BreadcrumbButtons(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    return breadcrumbs.GetVisualDescendants().OfType<Button>().ToList();
  }

  private static void DoubleClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
