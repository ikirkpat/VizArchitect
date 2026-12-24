using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class BuildUnitTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");

  [AvaloniaFact]
  public async Task RightClickEmptySpace_AddBuildUnit_PutsTheBoxWhereYouClicked()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      dialog.IdText = "api";
      dialog.Name = "Orders API";
      dialog.CodePath.Text = "src/Orders.Api";
      return dialog.Confirm();
    });
    dialogs.AnswerConfirm(false);
    Point rightClickSpot = new Point(300, 200);

    // When
    RightClickAt(window, canvas, rightClickSpot);
    List<MenuItem> menuItems = canvas.MapMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem addBuildUnit = Assert.Single(menuItems, item => Equals(item.Header, MapText.AddBuildUnit));
    addBuildUnit.Command!.Execute(addBuildUnit.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Equal(MapText.AddBuildUnit, addBuildUnit.Header);
    Point expectedTopLeft = canvas.Viewport.ToMapPoint(rightClickSpot);
    Assert.Equal(expectedTopLeft, canvas.LaidOutBoxes["api"].TopLeft);
    BuildUnitDto buildUnit = Assert.Single(viewModel.Map!.OpenSystem.Current.Components[0].BuildUnits);
    Assert.Equal("src/Orders.Api", buildUnit.CodePath?.Value);
  }

  [AvaloniaFact]
  public async Task BuildUnitDialog_TypeTheDetailsAndOk_AddsTheBuildUnit()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, scriptedDialogs);
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    BuildUnitDialogViewModel dialogViewModel = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, dialogs);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(window.OwnedWindows);
    List<TextBox> boxes = dialog.GetVisualDescendants().OfType<TextBox>().ToList();
    BoxNamed(boxes, BuildUnitDialog.IdBoxName).Text = "api";
    BoxNamed(boxes, BuildUnitDialog.NameBoxName).Text = "Orders API";
    BoxNamed(boxes, CodePathField.CodePathBoxName).Text = Path.Combine(CodeLocation, "src", "Orders.Api", "Orders.Api.csproj");
    Button ok = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, DialogText.Ok));
    ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<BuildUnitDialog>(dialog);
    Assert.Equal(DialogText.AddBuildUnitTitle, dialog.Title);
    Assert.Equal(4, boxes.Count(box => box.TemplatedParent is null));
    Assert.True(showing.IsCompleted);
    Assert.True(await showing);
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("src/Orders.Api/Orders.Api.csproj", buildUnit.CodePath?.Value);
  }

  [AvaloniaFact]
  public async Task EditDialog_WithNoPlan_ShowsComponentPicker()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, scriptedDialogs);
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    BuildUnitDialogViewModel dialogViewModel = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, dialogs);

    // When
    _ = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();

    // Then
    Window dialog = Assert.Single(window.OwnedWindows);
    ComboBox componentBox = dialog.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == BuildUnitDialog.ComponentBoxName);
    Assert.True(componentBox.IsVisible);
    dialog.Close();
  }

  [AvaloniaFact]
  public async Task InAComponent_EditSystemAndSystemCodeLocationWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, dialogs);
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    string newCodeLocation = Path.GetFullPath("/code/other-shop");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = newCodeLocation;
      return dialog.Confirm();
    });
    dialogs.AnswerDialog(dialogViewModel =>
    {
      SystemDetailsDialogViewModel dialog = (SystemDetailsDialogViewModel)dialogViewModel;
      dialog.Name = "Store";
      return dialog.Confirm();
    });
    bool? canBrowseAfter = null;
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      canBrowseAfter = dialog.CodePath.CanBrowse;
      return false;
    });

    // When
    await ((IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.EditSystemCodeLocationMenuItemName)!.Command!).ExecuteAsync(null);
    await ((IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.EditSystemMenuItemName)!.Command!).ExecuteAsync(null);
    await ((ComponentLevelViewModel)viewModel.Map!.Level).AddBuildUnitCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
    Assert.Equal(newCodeLocation, viewModel.Map.OpenSystem.CodeLocation);
    Assert.Equal("Store", viewModel.Map.OpenSystem.Current.Name);
    Assert.Equal("Store", viewModel.Map.Breadcrumbs[1].Text);
    Assert.True(canBrowseAfter);
  }

  private static IAsyncRelayCommand ButtonCommand(SystemMapView mapView, string buttonName)
  {
    return (IAsyncRelayCommand)mapView.FindControl<Button>(buttonName)!.Command!;
  }

  private static TextBox BoxNamed(List<TextBox> boxes, string name) => boxes.Single(box => box.Name == name);

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return TestWindows.NewPrimary(dialogs, sessions);
  }

  [AvaloniaFact]
  public async Task DragVisitingBuildUnitOntoTheLevel_MovesItIntoTheViewedComponent()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, dialogs);
    FakeOpenSystem openSystem = ShowVisitingShared(viewModel, window);
    MapCanvas canvas = CanvasOf(window);
    Rect sharedSpot = canvas.LaidOutBoxes[VisitingSharedKey];
    Rect everything = canvas.LaidOutBoxes.Values.Aggregate((all, spot) => all.Union(spot));
    Point emptySpace = everything.BottomRight + new Vector(200, 200);

    // When
    DragFrom(window, canvas, sharedSpot.Center, emptySpace);

    // Then
    BuildUnitMove move = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { new BuildUnitRef(BillingId, SharedId) }, move.BuildUnits);
    Assert.Equal(OrdersId, move.ToComponentId);
  }

  [AvaloniaFact]
  public async Task DragOntoARefusingComponent_ShowsNotAllowed()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, dialogs);
    FakeOpenSystem openSystem = ShowVisitingShared(viewModel, window);
    openSystem.MoveRefusedReasons = new Dictionary<ItemId, string?> { [PaymentsId] = "Name taken." };
    MapCanvas canvas = CanvasOf(window);
    Rect sharedSpot = canvas.LaidOutBoxes[VisitingSharedKey];
    Rect paymentsSpot = canvas.LaidOutBoxes[PaymentsKey];

    // When
    DragOverWithoutLettingGo(window, canvas, sharedSpot.Center, paymentsSpot.Center);

    // Then
    Assert.Equal(BoxLook.NotAllowed, canvas.LookOf(PaymentsKey));
    Assert.Empty(openSystem.BuildUnitMoves);
  }

  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId PaymentsId = ItemId.Parse("payments");
  private static readonly ItemId SharedId = ItemId.Parse("shared");
  private static readonly string VisitingSharedKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(BillingId, SharedId)));
  private static readonly string PaymentsKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(PaymentsId)));

  // Orders' level shows Billing's box holding its Shared build unit, and Payments' empty box.
  private static FakeOpenSystem ShowVisitingShared(MainWindowViewModel viewModel, MainWindow window)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(BillingId, SharedId);
    CodeBoxDto sharedBox = new CodeBoxDto(CodeBoxRef.ForOwner(shared), "Shared", "«build unit»", null, CodeOwnership.OtherOwned, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(BillingId)), "Billing", "«component»", null, CodeOwnership.OtherOwned, true, true, true, new[] { sharedBox }, null, null, false);
    CodeBoxDto paymentsBox = new CodeBoxDto(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(PaymentsId)), "Payments", "«component»", null, CodeOwnership.OtherOwned, false, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { billingBox, paymentsBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.AddComponent(BillingId, "Billing", null);
    openSystem.AddComponent(PaymentsId, "Payments", null);
    openSystem.AddBuildUnit(BillingId, SharedId, "Shared", null, null, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return openSystem;
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point mapStart, Point mapEnd)
  {
    DragOverWithoutLettingGo(window, canvas, mapStart, mapEnd);
    Point end = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapEnd), window)!.Value;
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void DragOverWithoutLettingGo(MainWindow window, MapCanvas canvas, Point mapStart, Point mapEnd)
  {
    Point start = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapStart), window)!.Value;
    Point end = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapEnd), window)!.Value;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + ((end - start) / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    Dispatcher.UIThread.RunJobs();
  }

  private static async Task StartSystemInOrders(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    await openSystem.SetMachineCodeLocation(CodeLocation);
    openSystem.AddComponent(OrdersId, "Orders", null);
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  [AvaloniaFact]
  public async Task AddBuildUnit_PickingCSharp_KeepsTheAdapter()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, scriptedDialogs);
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    BuildUnitDialogViewModel dialogViewModel = BuildUnitDialogViewModel.ForAdd(openSystem, OrdersId, dialogs);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(window.OwnedWindows);
    List<TextBox> boxes = dialog.GetVisualDescendants().OfType<TextBox>().ToList();
    BoxNamed(boxes, BuildUnitDialog.IdBoxName).Text = "api";
    BoxNamed(boxes, BuildUnitDialog.NameBoxName).Text = "Orders API";
    ComboBox adapterBox = dialog.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == BuildUnitDialog.LanguageAdapterBoxName);
    adapterBox.SelectedIndex = 0;
    adapterBox.SelectedIndex = 1;
    Button ok = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, DialogText.Ok));
    ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(await showing);
    BuildUnitDto buildUnit = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal(ItemId.Parse("csharp"), buildUnit.LanguageAdapterId);
  }

  [AvaloniaFact]
  public async Task AddBuildUnit_ConfirmGenerate_Yes_Generates()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrders(window, viewModel, scriptedDialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    ComponentLevelViewModel level = new ComponentLevelViewModel(
      openSystem,
      OrdersId,
      dialogs,
      viewModel.Map.GenerateCode,
      scope => { },
      () => CodeShowOptions.Default,
      NoCodeEditor.Open,
      new MapActivity(new InlineBackgroundRunner()));

    // When
    Task adding = level.AddBuildUnitCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    Window buildUnitDialog = Assert.Single(window.OwnedWindows);
    List<TextBox> boxes = buildUnitDialog.GetVisualDescendants().OfType<TextBox>().ToList();
    BoxNamed(boxes, BuildUnitDialog.IdBoxName).Text = "api";
    BoxNamed(boxes, BuildUnitDialog.NameBoxName).Text = "Orders API";
    BoxNamed(boxes, CodePathField.CodePathBoxName).Text = "src/Orders.Api/Orders.Api.csproj";
    ClickButton(buildUnitDialog, DialogText.Ok);
    Window confirm = Assert.Single(window.OwnedWindows);
    string? confirmTitle = confirm.Title;
    ClickButton(confirm, DialogText.Generate);
    await adding;

    // Then
    Assert.Equal(DialogText.GenerateNowTitle, confirmTitle);
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("api")) }, Assert.Single(openSystem.GenerateCodeRequests));
    Assert.Empty(window.OwnedWindows);
  }

  private static void ClickButton(Window dialog, string content)
  {
    Button button = dialog.GetVisualDescendants().OfType<Button>().Single(candidate => Equals(candidate.Content, content));
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
  }
}
