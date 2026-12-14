using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class WindowTests
{
  private const string SystemFolder = "/systems/shop";
  private const string ShippingKey = "shipping";
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanRef PlanFile = FakePlans.InPlansFolder(PlanId);

  [AvaloniaFact]
  public void CtrlShiftDoubleClickOnBox_OpensSecondaryWindowWithoutFileOrEdit()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);

    // When
    RawInputModifiers newWindowKeys = MapWindowDriver.CommandKey() | RawInputModifiers.Shift;
    MapWindowDriver.DoubleClickBox(window, canvas, MapWindowDriver.OrdersId.Value, newWindowKeys);

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.True(opened.IsVisible);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.False(openedViewModel.IsPrimary);
    ComponentLevelViewModel openedLevel = Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level);
    Assert.Equal(MapWindowDriver.OrdersId, openedLevel.ComponentId);
    MenuItem openedFileMenu = opened.FindControl<MenuItem>(MainWindow.FileMenuName)!;
    MenuItem openedEditMenu = opened.FindControl<MenuItem>(MainWindow.EditMenuName)!;
    MenuItem primaryFileMenu = window.FindControl<MenuItem>(MainWindow.FileMenuName)!;
    Assert.False(openedFileMenu.IsVisible);
    Assert.False(openedEditMenu.IsVisible);
    Assert.True(primaryFileMenu.IsVisible);
    Assert.IsType<SystemLevelViewModel>(viewModel.Map!.Level);
    Assert.Single(viewModel.Map.Tabs.Tabs);
  }

  [AvaloniaFact]
  public void CtrlShiftN_WithNothingSelected_OpensWindowOnCurrentPlace()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.OpenComponent(MapWindowDriver.OrdersId);
    Dispatcher.UIThread.RunJobs();

    // When
    RawInputModifiers newWindowKeys = MapWindowDriver.CommandKey() | RawInputModifiers.Shift;
    window.KeyPress(Key.N, newWindowKeys, PhysicalKey.N, "N");
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    ComponentLevelViewModel openedLevel = Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level);
    Assert.Equal(MapWindowDriver.OrdersId, openedLevel.ComponentId);
    Assert.Equal(2, viewModel.Session.Windows.Count);
  }

  [AvaloniaFact]
  public void ViewMenu_AddNewWindow_OpensWindow()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MenuItem addNewWindow = window.FindControl<MenuItem>(MainWindow.AddNewWindowMenuItemName)!;

    // When
    addNewWindow.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.Equal(WindowText.AddNewWindow, addNewWindow.Header);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.IsType<SystemLevelViewModel>(openedViewModel.Map!.Level);
  }

  [AvaloniaFact]
  public void SecondaryWindow_CtrlS_Saves()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeSystemSessions sessions);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    dialogs.AnswerFolderToSave(SystemFolder);
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    opened.KeyPress(Key.S, commandKey, PhysicalKey.S, "s");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(SystemFolder, sessions.Created[0].SavedTo);
  }

  [AvaloniaFact]
  public void SplitToNewWindow_FromFind()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(MapWindowDriver.BillingId.Value);
    openSystem.ScriptFind(foundBilling);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "bill";
      find.Pick(find.Results[0], OpenWay.NewWindow);
      return true;
    });
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    window.KeyPress(Key.F, commandKey, PhysicalKey.F, "f");
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MapLevelViewModel level = ((MainWindowViewModel)opened.DataContext!).Map!.Level;
    Assert.IsType<SystemLevelViewModel>(level);
    string? selectedKey = level.Selection.SingleBox?.Key;
    Assert.Equal(MapWindowDriver.BillingId.Value, selectedKey);
    Assert.Single(viewModel.Map.Tabs.Tabs);
  }

  [AvaloniaFact]
  public void HideInOneWindow_DoesNotHideInTheOther()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    MapBoxViewModel orders = viewModel.Map!.Level.Boxes.Single(box => box.Key == MapWindowDriver.OrdersId.Value);

    // When
    viewModel.Map.Level.Selection.Replace(orders);
    viewModel.Map.Level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    opened.UpdateLayout();

    // Then
    IEnumerable<string> sourceKeys = MapWindowDriver.CanvasOf(window).LaidOutBoxes.Keys;
    IEnumerable<string> openedKeys = MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys;
    Assert.DoesNotContain(MapWindowDriver.OrdersId.Value, sourceKeys);
    Assert.Contains(MapWindowDriver.OrdersId.Value, openedKeys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.GroupByFolderCommand.Execute(null);
    MapBoxViewModel orders = viewModel.Map!.Level.Boxes.Single(box => box.Key == MapWindowDriver.OrdersId.Value);
    viewModel.Map.Level.Selection.Replace(orders);
    viewModel.Map.Level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    opened.UpdateLayout();
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.True(openedViewModel.IsGroupedByFolder);
    IEnumerable<string> openedKeys = MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys;
    Assert.Equal(new[] { MapWindowDriver.BillingId.Value }, openedKeys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsBoxPositions()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    Rect orders = canvas.LaidOutBoxes[MapWindowDriver.OrdersId.Value];
    Point ordersOnScreen = canvas.Viewport.ToScreenPoint(orders.Center);
    Point grab = canvas.TranslatePoint(ordersOnScreen, window)!.Value;
    window.MouseDown(grab, MouseButton.Left);
    Point drop = grab + new Vector(150, 120);
    window.MouseMove(drop, RawInputModifiers.LeftMouseButton);
    window.MouseUp(drop, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    Rect movedOrders = canvas.LaidOutBoxes[MapWindowDriver.OrdersId.Value];

    // When
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    opened.UpdateLayout();
    Assert.NotEqual(orders, movedOrders);
    Rect openedOrders = MapWindowDriver.CanvasOf(opened).LaidOutBoxes[MapWindowDriver.OrdersId.Value];
    Assert.Equal(movedOrders, openedOrders);
  }

  [AvaloniaFact]
  public void SecondaryWindowCloseButton_ClosesOnlyIt_PrimaryAndSystemStayOpen()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    opened.Close();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(opened.IsVisible);
    Assert.True(window.IsVisible);
    Assert.Empty(window.OpenedWindows);
    Assert.Equal(new[] { viewModel }, viewModel.Session.Windows);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
    Assert.False(openSystem.IsClosed);
    Assert.NotNull(viewModel.Map);
  }

  [AvaloniaFact]
  public void CtrlShiftW_InSecondary_ClosesOnlyIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    RawInputModifiers closeWindowKeys = MapWindowDriver.CommandKey() | RawInputModifiers.Shift;
    opened.KeyPress(Key.W, closeWindowKeys, PhysicalKey.W, "W");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(opened.IsVisible);
    Assert.True(window.IsVisible);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [AvaloniaFact]
  public void ClosingSecondarysLastTab_ClosesIt()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    RawInputModifiers commandKey = MapWindowDriver.CommandKey();

    // When
    opened.KeyPress(Key.W, commandKey, PhysicalKey.W, "w");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(opened.IsVisible);
    Assert.True(window.IsVisible);
    Assert.Equal(0, dialogs.UnsavedQuestionsAsked);
  }

  [AvaloniaFact]
  public void PrimaryClose_WithUnsavedWork_AsksThenClosesAll()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);

    // When
    window.Close();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.False(window.IsVisible);
    Assert.False(opened.IsVisible);
    Assert.True(openSystem.IsClosed);
  }

  [AvaloniaFact]
  public void PrimaryClose_Cancel_KeepsAllOpen()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    dialogs.AnswerUnsaved(UnsavedChoice.Cancel);

    // When
    window.Close();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.True(window.IsVisible);
    Assert.True(opened.IsVisible);
  }

  [AvaloniaFact]
  public void ChangeInSecondary_BothTitlesShowStar()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    dialogs.AnswerFolderToSave(SystemFolder);
    viewModel.Session.SaveCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Session.Windows[^1];
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    bool wasSaved = !window.Title!.StartsWith(WindowText.UnsavedMark, StringComparison.Ordinal);

    // When
    MapWindowDriver.AddComponent(secondary, dialogs, ShippingKey);

    // Then
    Assert.True(wasSaved);
    Assert.StartsWith(WindowText.UnsavedMark, window.Title);
    Assert.StartsWith(WindowText.UnsavedMark, opened.Title);
  }

  [AvaloniaFact]
  public void AddComponentInOneWindow_ShowsInTheOther()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    MapWindowDriver.AddComponent(viewModel, dialogs, ShippingKey);
    opened.UpdateLayout();

    // Then
    IEnumerable<string> openedKeys = MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys;
    Assert.Contains(ShippingKey, openedKeys);
  }

  [AvaloniaFact]
  public void OpenPlanFromPrimary_SecondaryShowsPlan()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Session.Windows[^1];
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    StartWithAddPaymentsPlan(openSystem);

    // When
    openSystem.OpenPlan(PlanFile);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(secondary.Map!.PlanChanges.IsShown);
    MenuItem diffsOnly = opened.FindControl<MenuItem>(MainWindow.DiffsOnlyMenuItemName)!;
    Assert.True(diffsOnly.IsVisible);
  }

  [AvaloniaFact]
  public void ClosePlan_TurnsOffDiffsOnlyInEveryWindow()
  {
    // Given
    MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    StartWithAddPaymentsPlan(openSystem);
    openSystem.OpenPlan(PlanFile);
    Dispatcher.UIThread.RunJobs();
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Session.Windows[^1];
    Dispatcher.UIThread.RunJobs();
    viewModel.Map.ToggleDiffsOnly();
    secondary.Map!.ToggleDiffsOnly();

    // When
    openSystem.ClosePlan();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(viewModel.IsDiffsOnly);
    Assert.False(secondary.IsDiffsOnly);
  }

  [AvaloniaFact]
  public void OpenAnotherSystem_ClosesSecondaryWindows()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "warehouse";
      dialog.Name = "Warehouse";
      return dialog.Confirm();
    });

    // When
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(opened.IsVisible);
    Assert.True(window.IsVisible);
    Assert.Empty(window.OpenedWindows);
    Assert.Single(viewModel.Map!.Tabs.Tabs);
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
  }

  private static void StartWithAddPaymentsPlan(FakeOpenSystem openSystem)
  {
    PlanDto plan = new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, PlanFile, null);
    openSystem.StartWithPlans(plan);
  }
}
