using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanColorTests
{
  private const string ShopKey = "shop";
  private const string PaymentsKey = "payments";
  private const string OrdersKey = "orders";
  private const string BillingKey = "billing";
  private const string ShippingKey = "shipping";

  [AvaloniaFact]
  public async Task OpenPlan_NewRemovedAndChangedBoxes_AreGreenRedYellow()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();

    // When
    MainWindow window = await OpenShop(viewModel);

    // Then
    MapCanvas canvas = CanvasOf(window);
    Assert.Same(PlanBrushes.NewFill, canvas.FillOf(OrdersKey));
    Assert.Same(PlanBrushes.RemovedFill, canvas.FillOf(BillingKey));
    Assert.Same(PlanBrushes.ChangedFill, canvas.FillOf(ShippingKey));
  }

  [AvaloniaFact]
  public async Task OpenPlan_ChangedExternalSystem_KeepsGrayFillWithAColoredBorder()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    ShowLevel(window, () => viewModel.Map!.GoToWorldCommand.Execute(null));

    // Then
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(PaymentsKey));
    Assert.Same(PlanBrushes.ChangedBorder, canvas.BorderOf(PaymentsKey));
  }

  [AvaloniaFact]
  public async Task OpenPlan_AChangedLine_IsColored()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    ShowLevel(window, () => viewModel.Map!.GoToWorldCommand.Execute(null));

    // Then
    MapLineViewModel line = Assert.Single(canvas.Level!.Lines);
    Assert.Same(PlanBrushes.NewLine, canvas.StrokeOf(line));
  }

  [AvaloniaFact]
  public async Task Find_UnderAPlan_ShowsEachResultsStatus()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptFind(
      new FoundItemDto("Orders", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, ItemId.Parse(OrdersKey), null, StatusOf(PlanStatus.New)),
      new FoundItemDto("Billing", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, ItemId.Parse(BillingKey), null, StatusOf(PlanStatus.Unchanged)));
    FindDialogViewModel dialogViewModel = new FindDialogViewModel(openSystem, null, CodeGrouping.Namespace);
    FindDialog dialog = new FindDialog(dialogViewModel);
    _ = dialog.ShowDialog<bool>(window);
    Dispatcher.UIThread.RunJobs();

    // When
    dialogViewModel.SearchText = "r";
    Dispatcher.UIThread.RunJobs();

    // Then
    ListBox results = dialog.FindControl<ListBox>(FindDialog.ResultListName)!;
    Border ordersSwatch = Named<Border>(results.ContainerFromIndex(0)!, FindDialog.PlanSwatchName);
    TextBlock ordersLabel = Named<TextBlock>(results.ContainerFromIndex(0)!, FindDialog.PlanStatusLabelName);
    Border billingSwatch = Named<Border>(results.ContainerFromIndex(1)!, FindDialog.PlanSwatchName);
    Assert.Same(PlanBrushes.NewFill, ordersSwatch.Background);
    Assert.True(ordersSwatch.IsVisible);
    Assert.Equal("New", ordersLabel.Text);
    Assert.False(billingSwatch.IsVisible);
    dialog.Close();
  }

  [AvaloniaFact]
  public async Task AModifiedRegion_KeepsItsFillAndGetsADashedPlanBorder()
  {
    // Given
    MainWindowViewModel viewModel = NewMainWindowViewModel();
    MainWindow window = await OpenShop(viewModel);
    MapCanvas canvas = CanvasOf(window);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxDto domain = RegionBoxes.Circle("domain") with { PlanStatus = StatusOf(PlanStatus.Modified) };
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(domain));

    // When
    ShowLevel(window, () => viewModel.Map!.Level.Refresh());

    // Then
    string key = RegionBoxes.KeyOf("domain");
    Assert.Equal(RegionTones.FillOf(RegionBoxes.Color), ((Avalonia.Media.ISolidColorBrush)canvas.ContentFillOf(key)).Color);
    Assert.Same(PlanBrushes.ChangedBorder, canvas.BorderOf(key));
    Assert.NotNull(canvas.BorderDashesOf(key));
  }

  private static T Named<T>(Control container, string name)
    where T : Control
  {
    return container.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);
  }

  private static MainWindowViewModel NewMainWindowViewModel()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    ComponentDto orders = new ComponentDto(ItemId.Parse(OrdersKey), "Orders", null, Array.Empty<BuildUnitDto>(), StatusOf(PlanStatus.New));
    ComponentDto billing = new ComponentDto(ItemId.Parse(BillingKey), "Billing", null, Array.Empty<BuildUnitDto>(), StatusOf(PlanStatus.Removed));
    ComponentDto shipping = new ComponentDto(ItemId.Parse(ShippingKey), "Shipping", null, Array.Empty<BuildUnitDto>(), StatusOf(PlanStatus.Renamed));
    ExternalSystemDto payments = new ExternalSystemDto(ItemId.Parse(PaymentsKey), "Payments", null, StatusOf(PlanStatus.Modified));

    SystemDto saved = new SystemDto(
      ItemId.Parse(ShopKey),
      "Shop",
      null,
      null,
      null,
      new[] { orders, billing, shipping },
      new[] { ShopCallsPayments() },
      new[] { payments },
      Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(),
      Array.Empty<RegionDto>(),
      CodeGrouping.Namespace,
      StatusOf(PlanStatus.Modified));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath + "/shop.vas", new FakeOpenSystem(saved, folderPath, false));
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");
    return TestWindows.NewPrimary(dialogs, sessions);
  }

  private static IntegrationDto ShopCallsPayments()
  {
    LinkEndRef shop = LinkEndRef.ForSystem(ItemId.Parse(ShopKey));
    LinkEndRef payments = LinkEndRef.ForExternalSystem(ItemId.Parse(PaymentsKey));

    IntegrationRef link = new IntegrationRef(
      shop,
      ItemId.Parse("system-dependency"),
      payments,
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    return new IntegrationDto(link, "calls out to", false, StatusOf(PlanStatus.New));
  }

  private static PlanStatusDto StatusOf(PlanStatus status) => new PlanStatusDto(new[] { status }, null);

  private static async Task<MainWindow> OpenShop(MainWindowViewModel viewModel)
  {
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenMenuItemName)!.Command!;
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
