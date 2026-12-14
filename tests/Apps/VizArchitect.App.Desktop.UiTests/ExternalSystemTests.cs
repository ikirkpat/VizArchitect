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

public class ExternalSystemTests
{
  private const string ShopKey = "shop";
  private const string PaymentsKey = "payments";
  private const string CardsKey = "cards";
  private const string ShopFolder = "/systems/shop";

  [AvaloniaFact]
  public void AddExternalSystem_FromTheWorldMenu_ShowsANewGrayBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemOnTheWorldView(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.IdText = PaymentsKey;
      dialog.Name = "Payments";
      return dialog.Confirm();
    });
    Point rightClickSpot = new Point(400, 300);

    // When
    RightClickAt(window, canvas, rightClickSpot);
    MenuItem addExternalSystem = Assert.Single(canvas.MapMenu!.GetRealizedContainers().OfType<MenuItem>());
    addExternalSystem.Command!.Execute(addExternalSystem.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Equal(MapText.AddExternalSystem, addExternalSystem.Header);
    Point expectedTopLeft = canvas.Viewport.ToMapPoint(rightClickSpot);
    Assert.Equal(expectedTopLeft, canvas.LaidOutBoxes[PaymentsKey].TopLeft);
    Assert.Same(MapCanvas.ExternalBoxFill, canvas.FillOf(PaymentsKey));
  }

  [AvaloniaFact]
  public async Task EditExternalSystem_FromItsMenu_ChangesTheBoxName()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments();
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ExternalSystemDialogViewModel dialog = (ExternalSystemDialogViewModel)dialogViewModel;
      dialog.Name = "Card payments";
      return dialog.Confirm();
    });

    // When
    List<MenuItem> menuItems = OpenBoxMenu(window, canvas, PaymentsKey);
    MenuItem edit = menuItems.Single(item => Equals(item.Header, MapText.EditExternalSystem));
    edit.Command!.Execute(edit.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    object?[] expected = { MapText.EditExternalSystem, MapText.RenameExternalSystem, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveExternalSystem };
    Assert.Equal(expected, menuItems.Select(item => item.Header));
    Assert.Equal("Card payments", canvas.Level!.Boxes.Single(box => box.Key == PaymentsKey).Name);
  }

  [AvaloniaFact]
  public async Task RenameExternalSystem_KeepsItsLinks()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments(ShopCallsPayments());
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Rect paymentsBefore = canvas.LaidOutBoxes[PaymentsKey];
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameExternalSystemDialogViewModel dialog = (RenameExternalSystemDialogViewModel)dialogViewModel;
      dialog.IdText = CardsKey;
      dialog.Name = "Cards";
      return dialog.Confirm();
    });

    // When
    List<MenuItem> menuItems = OpenBoxMenu(window, canvas, PaymentsKey);
    MenuItem rename = menuItems.Single(item => Equals(item.Header, MapText.RenameExternalSystem));
    rename.Command!.Execute(rename.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Equal(paymentsBefore, canvas.LaidOutBoxes[CardsKey]);
    DrawnLine line = Assert.Single(canvas.DrawnLines);
    Assert.Equal(ShopKey, line.Line.SourceKey);
    Assert.Equal(CardsKey, line.Line.TargetKey);
  }

  [AvaloniaFact]
  public async Task RemoveExternalSystem_AfterConfirming_RemovesItsBoxAndLines()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = NewShopWithPayments(ShopCallsPayments());
    MainWindow window = await OpenOnTheWorldView(openSystem, dialogs);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerConfirm(true);

    // When
    List<MenuItem> menuItems = OpenBoxMenu(window, canvas, PaymentsKey);
    MenuItem remove = menuItems.Single(item => Equals(item.Header, MapText.RemoveExternalSystem));
    remove.Command!.Execute(remove.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("calls out to: 1", question);
    Assert.Equal(new[] { ShopKey }, canvas.LaidOutBoxes.Keys);
    Assert.Empty(canvas.DrawnLines);
  }

  private static List<MenuItem> OpenBoxMenu(MainWindow window, MapCanvas canvas, string boxKey)
  {
    Point center = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[boxKey].Center);
    RightClickAt(window, canvas, center);
    return canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();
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
      CodeGrouping.Namespace);

    return new FakeOpenSystem(saved, folderPath, false);
  }

  private static async Task<MainWindow> OpenOnTheWorldView(FakeOpenSystem openSystem, ScriptedDialogService dialogs)
  {
    string folderPath = Path.GetFullPath(ShopFolder);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystemCommand = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystemCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    viewModel.Map!.GoToWorldCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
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

    return new IntegrationDto(link, "calls out to", false);
  }

  private static void StartSystemOnTheWorldView(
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

    viewModel.Map!.GoToWorldCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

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
}
