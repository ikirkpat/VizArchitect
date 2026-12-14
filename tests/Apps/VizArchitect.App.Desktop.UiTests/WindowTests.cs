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
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanRef PlanFile = FakePlans.InPlansFolder(PlanId);

  [AvaloniaFact]
  public void CtrlShiftDoubleClickOnBox_OpensSecondaryWindowWithoutFileOrEdit()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);

    // When
    MapWindowDriver.DoubleClickBox(window, canvas, OrdersId.Value, MapWindowDriver.CommandKey() | RawInputModifiers.Shift);

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.True(opened.IsVisible);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.False(openedViewModel.IsPrimary);
    ComponentLevelViewModel openedLevel = Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level);
    Assert.Equal(OrdersId, openedLevel.ComponentId);
    Assert.False(opened.FindControl<MenuItem>(MainWindow.FileMenuName)!.IsVisible);
    Assert.False(opened.FindControl<MenuItem>(MainWindow.EditMenuName)!.IsVisible);
    Assert.True(window.FindControl<MenuItem>(MainWindow.FileMenuName)!.IsVisible);
    Assert.IsType<SystemLevelViewModel>(viewModel.Map!.Level);
    Assert.Single(viewModel.Map.Tabs.Tabs);
  }

  [AvaloniaFact]
  public void CtrlShiftN_WithNothingSelected_OpensWindowOnCurrentPlace()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();

    // When
    window.KeyPress(Key.N, MapWindowDriver.CommandKey() | RawInputModifiers.Shift, PhysicalKey.N, "N");
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    ComponentLevelViewModel openedLevel = Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level);
    Assert.Equal(OrdersId, openedLevel.ComponentId);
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

    // When
    opened.KeyPress(Key.S, MapWindowDriver.CommandKey(), PhysicalKey.S, "s");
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
    openSystem.ScriptFind(new FoundItemDto("billing", "«component»", Array.Empty<string>(), FoundPlace.CurrentLevel, null, ItemId.Parse("billing"), null));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "bill";
      find.Pick(find.Results[0], OpenWay.NewWindow);
      return true;
    });

    // When
    window.KeyPress(Key.F, MapWindowDriver.CommandKey(), PhysicalKey.F, "f");
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MapLevelViewModel level = ((MainWindowViewModel)opened.DataContext!).Map!.Level;
    Assert.IsType<SystemLevelViewModel>(level);
    Assert.Equal("billing", level.Selection.SingleBox?.Key);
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

    MapBoxViewModel orders = viewModel.Map!.Level.Boxes.Single(box => box.Key == OrdersId.Value);

    // When
    viewModel.Map.Level.Selection.Replace(orders);
    viewModel.Map.Level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    opened.UpdateLayout();

    // Then
    Assert.DoesNotContain(OrdersId.Value, MapWindowDriver.CanvasOf(window).LaidOutBoxes.Keys);
    Assert.Contains(OrdersId.Value, MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.GroupByFolderCommand.Execute(null);
    MapBoxViewModel orders = viewModel.Map!.Level.Boxes.Single(box => box.Key == OrdersId.Value);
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
    Assert.Equal(new[] { "billing" }, MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsBoxPositions()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = MapWindowDriver.CanvasOf(window);
    Rect orders = canvas.LaidOutBoxes[OrdersId.Value];
    Point ordersOnScreen = canvas.Viewport.ToScreenPoint(orders.Center);
    Point grab = canvas.TranslatePoint(ordersOnScreen, window)!.Value;
    window.MouseDown(grab, MouseButton.Left);
    window.MouseMove(grab + new Vector(150, 120), RawInputModifiers.LeftMouseButton);
    window.MouseUp(grab + new Vector(150, 120), MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    Rect movedOrders = canvas.LaidOutBoxes[OrdersId.Value];

    // When
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    opened.UpdateLayout();
    Assert.NotEqual(orders, movedOrders);
    Assert.Equal(movedOrders, MapWindowDriver.CanvasOf(opened).LaidOutBoxes[OrdersId.Value]);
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
    opened.KeyPress(Key.W, MapWindowDriver.CommandKey() | RawInputModifiers.Shift, PhysicalKey.W, "W");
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

    // When
    opened.KeyPress(Key.W, MapWindowDriver.CommandKey(), PhysicalKey.W, "w");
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
    AddComponent(secondary, dialogs, "shipping");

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
    AddComponent(viewModel, dialogs, "shipping");
    opened.UpdateLayout();

    // Then
    Assert.Contains("shipping", MapWindowDriver.CanvasOf(opened).LaidOutBoxes.Keys);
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
    Assert.True(opened.FindControl<MenuItem>(MainWindow.DiffsOnlyMenuItemName)!.IsVisible);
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

  private static void AddComponent(MainWindowViewModel window, ScriptedDialogService dialogs, string componentId)
  {
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.IdText = componentId;
      dialog.Name = componentId;
      return dialog.Confirm();
    });
    ((SystemLevelViewModel)window.Map!.Level).AddComponentCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
  }
}
