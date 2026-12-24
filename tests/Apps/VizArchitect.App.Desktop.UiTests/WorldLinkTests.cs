using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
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

public class WorldLinkTests
{
  private const string ShopKey = "shop";
  private const string PaymentsKey = "payments";
  private const string BankKey = "bank";
  private const string ShopFolder = "/systems/shop";
  private const string CallsOutTo = "calls out to";

  [AvaloniaFact]
  public async Task HoveringASystemBox_ShowsTheSystemDependencyArrowIcon()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments();
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);

    // When
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[ShopKey].Center));
    IReadOnlyList<ShownIcon> icons = canvas.ShownIcons;

    // Then
    ShownIcon icon = Assert.Single(icons);
    Assert.Equal("system dependency", icon.Point.Name);
    Assert.Equal(IntegrationIcon.Arrow, icon.Point.Icon);
  }

  [AvaloniaFact]
  public async Task DraggingFromTheOpenSystemToAnExternalSystem_LinksThem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments();
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, ShopKey);
    Point payments = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[PaymentsKey].Center);

    // When
    MoveTo(window, canvas, payments, RawInputModifiers.LeftMouseButton);
    ReleaseAt(window, canvas, payments);

    // Then
    IntegrationDto integration = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(LinkEndRef.ForSystem(ItemId.Parse(ShopKey)), integration.Link.Source);
    Assert.Equal(LinkEndRef.ForExternalSystem(ItemId.Parse(PaymentsKey)), integration.Link.Target);
    Assert.Equal(CallsOutTo, integration.PatternName);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public async Task ActivatingOnEmptySpace_AddsAnExternalSystemAndLinksToIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments();
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, ShopKey);
    Point emptySpace = new Point(canvas.Bounds.Width - 60, canvas.Bounds.Height - 60);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.IdText = BankKey;
      dialog.Name = "Bank";
      return dialog.Confirm();
    });

    // When
    MoveTo(window, canvas, emptySpace, RawInputModifiers.LeftMouseButton);
    ReleaseAt(window, canvas, emptySpace);
    window.UpdateLayout();

    // Then
    Assert.Equal(canvas.Viewport.ToMapPoint(emptySpace), canvas.LaidOutBoxes[BankKey].TopLeft);
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(BankKey));
    IntegrationDto integration = Assert.Single(openSystem.Current.Integrations);
    Assert.Equal(LinkEndRef.ForExternalSystem(ItemId.Parse(BankKey)), integration.Link.Target);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public async Task ALinkBetweenSystems_IsDrawnFromCallerToCalled_LabeledCallsOutTo()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments(ShopCallsPayments());

    // When
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);

    // Then
    DrawnLine line = Assert.Single(CanvasOf(window).DrawnLines);
    Assert.Equal(ShopKey, line.Line.SourceKey);
    Assert.Equal(PaymentsKey, line.Line.TargetKey);
    Assert.Equal(CallsOutTo, line.Line.Label);
  }

  [AvaloniaFact]
  public async Task RemovingALinkFromItsMenu_RemovesTheLine()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments(ShopCallsPayments());
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point middle = canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));

    // When
    RightClickAt(window, canvas, middle);
    MenuItem remove = canvas.LineMenu!.GetRealizedContainers().OfType<MenuItem>().Single();
    remove.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Equal(MapText.RemoveIntegration, remove.Header);
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Empty(canvas.DrawnLines);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
  }

  [AvaloniaFact]
  public async Task TwoSystemsLinkedBothWays_DrawTwoLinesThatCanEachBeClicked()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments(ShopCallsPayments(), PaymentsCallsShop());
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    MapLevelViewModel level = ((MainWindowViewModel)window.DataContext!).Map!.Level;
    DrawnLine there = canvas.DrawnLines.Single(line => line.Line.SourceKey == ShopKey);
    DrawnLine back = canvas.DrawnLines.Single(line => line.Line.SourceKey == PaymentsKey);

    // When
    ClickAt(window, canvas, canvas.Viewport.ToScreenPoint(there.LabelSpot));
    MapLineViewModel? pickedFirst = level.Selection.SingleLine;
    ClickAt(window, canvas, canvas.Viewport.ToScreenPoint(back.LabelSpot));
    MapLineViewModel? pickedSecond = level.Selection.SingleLine;

    // Then
    Assert.NotEqual(there.Ends.Start, back.Ends.End);
    Assert.Equal(ShopKey, pickedFirst?.SourceKey);
    Assert.Equal(PaymentsKey, pickedSecond?.SourceKey);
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

    return new IntegrationDto(link, CallsOutTo, false);
  }

  private static IntegrationDto PaymentsCallsShop()
  {
    LinkEndRef payments = LinkEndRef.ForExternalSystem(ItemId.Parse(PaymentsKey));
    LinkEndRef shop = LinkEndRef.ForSystem(ItemId.Parse(ShopKey));

    IntegrationRef link = new IntegrationRef(
      payments,
      ItemId.Parse("system-dependency"),
      shop,
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    return new IntegrationDto(link, CallsOutTo, false);
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    PressAt(window, canvas, canvasPoint);
    ReleaseAt(window, canvas, canvasPoint);
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static FakeOpenSystem NewShopWithPayments(params IntegrationDto[] links)
  {
    string folderPath = Path.GetFullPath(ShopFolder);
    ExternalSystemDto payments = new ExternalSystemDto(ItemId.Parse(PaymentsKey), "Payments", null);

    SystemDto saved = new SystemDto(
      ItemId.Parse(ShopKey),
      "Shop",
      null,
      null,
      null,
      Array.Empty<ComponentDto>(),
      links,
      new[] { payments },
      Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(),
      Array.Empty<RegionDto>(),
      CodeGrouping.Namespace);

    return new FakeOpenSystem(saved, folderPath, false);
  }

  private static async Task<MainWindow> OpenOnTheWorldView(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    string folderPath = Path.GetFullPath(ShopFolder);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath + "/shop.vas", openSystem);
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystemCommand = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenMenuItemName)!.Command!;
    await openSystemCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    viewModel.Map!.GoToWorldCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  // Hovers the box and presses its system dependency icon, leaving the button held: drag mode.
  private static void StartLinkingFrom(MainWindow window, MapCanvas canvas, string boxKey)
  {
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[boxKey].Center));
    ShownIcon icon = canvas.ShownIcons[0];
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    PressAt(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
  }

  private static void PressAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void ReleaseAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void MoveTo(
    MainWindow window,
    MapCanvas canvas,
    Point canvasPoint,
    RawInputModifiers buttons = RawInputModifiers.None)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseMove(windowPoint, buttons);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
