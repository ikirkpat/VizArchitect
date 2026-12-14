using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class OwnershipColorTests
{
  private const string ShopKey = "shop";
  private const string PaymentsKey = "payments";
  private const string OrdersKey = "orders";
  private const string ApiKey = "api";

  [AvaloniaFact]
  public async Task ExternalSystemBox_IsGray_AndTheOpenSystemBoxIsLightBlue()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    ShowLevel(window, () => viewModel.Map!.GoToWorldCommand.Execute(null));

    // Then
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(PaymentsKey));
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.FillOf(ShopKey));
  }

  [AvaloniaFact]
  public async Task ComponentAndBuildUnitBoxes_AreLightBlue()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    IBrush componentFill = canvas.FillOf(OrdersKey);

    // When
    ShowLevel(window, () => viewModel.Map!.OpenComponent(ItemId.Parse(OrdersKey)));

    // Then
    Assert.Same(MapCanvas.OwnedBoxFill, componentFill);
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.FillOf(ApiKey));
  }

  [AvaloniaFact]
  public async Task SelectedExternalBox_StaysGray_WithTheSelectedBorder()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    ShowLevel(window, () => viewModel.Map!.GoToWorldCommand.Execute(null));

    // When
    canvas.Level!.Selection.Replace(canvas.Level.Boxes.Single(box => box.Key == PaymentsKey));
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(PaymentsKey));
    Assert.Equal(BoxLook.Selected, canvas.LookOf(PaymentsKey));
  }

  [AvaloniaFact]
  public async Task OtherBuildUnitsBox_IsLighterThanTheViewedBuildUnitsBoxes()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse(OrdersKey), ItemId.Parse(ApiKey));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef order = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(ItemId.Parse(OrdersKey), ItemId.Parse("core")));
    ScriptApiLevel(viewModel, apiScope, Box(order, CodeOwnership.Viewed), Box(core, CodeOwnership.OtherOwned));

    // When
    ShowLevel(window, () => viewModel.Map!.OpenCode(apiScope));

    // Then
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.FillOf(MapBoxViewModel.KeyOf(order)));
    Assert.Same(MapCanvas.OtherOwnedBoxFill, canvas.FillOf(MapBoxViewModel.KeyOf(core)));
    Assert.Equal(Color.FromRgb(0x9D, 0xBC, 0xE6), ((ISolidColorBrush)MapCanvas.OwnedBoxFill).Color);
    Assert.Equal(Color.FromRgb(0xB8, 0xD0, 0xEE), ((ISolidColorBrush)MapCanvas.OtherOwnedBoxFill).Color);
  }

  [AvaloniaFact]
  public async Task PackageBox_IsGray()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ItemId.Parse(OrdersKey), ItemId.Parse(ApiKey));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeBoxRef json = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0"));
    ScriptApiLevel(viewModel, apiScope, Box(json, CodeOwnership.External));

    // When
    ShowLevel(window, () => viewModel.Map!.OpenCode(apiScope));

    // Then
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(MapBoxViewModel.KeyOf(json)));
  }

  private static void ScriptApiLevel(MainWindowViewModel viewModel, CodeScopeRef apiScope, params CodeBoxDto[] boxes)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeCrumbDto[] path = { new CodeCrumbDto("Orders API", apiScope) };
    openSystem.ScriptCodeMap(apiScope, new CodeMapDto(boxes, Array.Empty<CodeLineDto>(), path));
  }

  private static CodeBoxDto Box(CodeBoxRef box, CodeOwnership ownership)
  {
    return new CodeBoxDto(box, "Box", "«x»", null, ownership, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static MainWindowViewModel NewMainWindowViewModel()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    BuildUnitDto api = new BuildUnitDto(ItemId.Parse(ApiKey), "Orders API", null, null, ItemId.Parse(OrdersKey), null, false, null, null, false);
    ComponentDto orders = new ComponentDto(ItemId.Parse(OrdersKey), "Orders", null, new[] { api });
    ExternalSystemDto payments = new ExternalSystemDto(ItemId.Parse(PaymentsKey), "Payments", null);

    SystemDto saved = new SystemDto(
      ItemId.Parse(ShopKey),
      "Shop",
      null,
      null,
      null,
      new[] { orders },
      Array.Empty<IntegrationDto>(),
      new[] { payments },
      Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(),
      CodeGrouping.Namespace);

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, new FakeOpenSystem(saved, folderPath, false));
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

  private static void ShowLevel(MainWindow window, Action show)
  {
    show();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
