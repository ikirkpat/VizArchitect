using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class LoadingBarTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void SlowMapAction_ShowsTheLoadingBarAfterTheDelay_AndHidesItWhenDone()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, runner);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrders(window, viewModel, dialogs);
    LoadingStrip loadingBar = LoadingBarOf(window);

    // When
    Settle(window, () => viewModel.Map!.OpenComponent(OrdersId));
    bool isShownBeforeTheDelay = loadingBar.IsVisible;
    Settle(window, runner.EndDelays);
    bool isShownAfterTheDelay = loadingBar.IsVisible;
    Settle(window, runner.FinishWork);

    // Then
    Assert.False(isShownBeforeTheDelay);
    Assert.True(isShownAfterTheDelay);
    Assert.False(loadingBar.IsVisible);
  }

  [AvaloniaFact]
  public void Save_ShowsTheLoadingBarAtOnce_AndHidesItWhenDone()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, runner);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrders(window, viewModel, dialogs);
    Settle(window, runner.FinishWork);
    dialogs.AnswerFolderToSave("/systems/shop");
    LoadingStrip loadingBar = LoadingBarOf(window);

    // When
    Settle(window, () => window.FindControl<MenuItem>(MainWindow.SaveMenuItemName)!.Command!.Execute(null));
    bool isShownWhileSaving = loadingBar.IsVisible;
    Settle(window, runner.FinishWork);

    // Then
    Assert.True(isShownWhileSaving);
    Assert.False(loadingBar.IsVisible);
    Assert.False(viewModel.Map!.OpenSystem.HasUnsavedChanges);
  }

  [AvaloniaFact]
  public void LoadingBar_HasASolidTrack_SoItShowsBeforeItsStripSlidesIn()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, new HeldBackgroundRunner());
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrders(window, viewModel, dialogs);

    // When
    LoadingStrip loadingBar = LoadingBarOf(window);

    // Then
    ISolidColorBrush track = Assert.IsAssignableFrom<ISolidColorBrush>(loadingBar.Background);
    Assert.Equal(byte.MaxValue, track.Color.A);
    Assert.Equal(1, track.Opacity);
  }

  [AvaloniaFact]
  public void LoadingBar_WhileShown_SlidesItsStripOnTheRenderThread_AndStopsWhenHidden()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, runner);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrders(window, viewModel, dialogs);
    LoadingStrip loadingBar = LoadingBarOf(window);

    // When
    Settle(window, () => viewModel.Map!.OpenComponent(OrdersId));
    Settle(window, runner.EndDelays);
    bool isSlidingWhileShown = loadingBar.IsSliding;
    Settle(window, runner.FinishWork);

    // Then
    Assert.True(isSlidingWhileShown);
    Assert.False(loadingBar.IsSliding);
  }

  [AvaloniaFact]
  public void WhileBusy_PanStillWorks_AndAClickOnABoxDoesNothing()
  {
    // Given
    HeldBackgroundRunner runner = new HeldBackgroundRunner();
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, runner);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithOrders(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    Point emptySpace = new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20);
    _ = viewModel.Map!.Activity.RunInBackground(() => 0);
    Vector panBefore = canvas.Viewport.Pan;

    // When
    DragFrom(window, canvas, emptySpace, new Vector(0, -30));
    Point ordersCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[OrdersId.Value].Center);
    ClickAt(window, canvas, ordersCenter);

    // Then
    Assert.NotEqual(panBefore, canvas.Viewport.Pan);
    Assert.Null(canvas.Level!.Selection.SingleBox);
    Assert.IsType<SystemLevelViewModel>(canvas.Level);
  }

  private static LoadingStrip LoadingBarOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<LoadingStrip>(SystemMapView.LoadingBarName)!;
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void Settle(MainWindow window, Action act)
  {
    act();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvasPoint, window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    window.UpdateLayout();
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs, HeldBackgroundRunner runner)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), runner).Primary;
  }

  private static void StartSystemWithOrders(MainWindow window, MainWindowViewModel viewModel, ScriptedDialogService dialogs)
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
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
