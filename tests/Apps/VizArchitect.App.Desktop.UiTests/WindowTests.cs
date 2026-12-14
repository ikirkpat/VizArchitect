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
  [AvaloniaFact]
  public void CtrlShiftDoubleClickOnBox_OpensSecondaryWindowWithoutFileOrEdit()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = CanvasOf(window);

    // When
    DoubleClickBox(window, canvas, "orders", CommandKey() | RawInputModifiers.Shift);

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.True(opened.IsVisible);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.False(openedViewModel.IsPrimary);
    Assert.Equal(ItemId.Parse("orders"), Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level).ComponentId);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Map!.OpenComponent(ItemId.Parse("orders"));
    Dispatcher.UIThread.RunJobs();

    // When
    window.KeyPress(Key.N, CommandKey() | RawInputModifiers.Shift, PhysicalKey.N, "N");
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    MainWindowViewModel openedViewModel = (MainWindowViewModel)opened.DataContext!;
    Assert.Equal(ItemId.Parse("orders"), Assert.IsType<ComponentLevelViewModel>(openedViewModel.Map!.Level).ComponentId);
    Assert.Equal(2, viewModel.Session.Windows.Count);
  }

  [AvaloniaFact]
  public void ViewMenu_AddNewWindow_OpensWindow()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MenuItem addNewWindow = window.FindControl<MenuItem>(MainWindow.AddNewWindowMenuItemName)!;

    // When
    addNewWindow.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    Assert.Equal(WindowText.AddNewWindow, addNewWindow.Header);
    Assert.IsType<SystemLevelViewModel>(((MainWindowViewModel)opened.DataContext!).Map!.Level);
  }

  [AvaloniaFact]
  public void SecondaryWindow_CtrlS_Saves()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeSystemSessions sessions);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    dialogs.AnswerFolderToSave("/systems/shop");

    // When
    opened.KeyPress(Key.S, CommandKey(), PhysicalKey.S, "s");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal("/systems/shop", sessions.Created[0].SavedTo);
  }

  [AvaloniaFact]
  public void SplitToNewWindow_FromFind()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeSystemSessions sessions);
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
    window.KeyPress(Key.F, CommandKey(), PhysicalKey.F, "f");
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == "orders"));
    viewModel.Map.Level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    opened.UpdateLayout();

    // Then
    Assert.DoesNotContain("orders", CanvasOf(window).LaidOutBoxes.Keys);
    Assert.Contains("orders", CanvasOf(opened).LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsHiddenBoxesAndGrouping()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    viewModel.GroupByFolderCommand.Execute(null);
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == "orders"));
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
    Assert.Equal(new[] { "billing" }, CanvasOf(opened).LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void NewWindow_StartsWithSourceWindowsBoxPositions()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    MapCanvas canvas = CanvasOf(window);
    Rect orders = canvas.LaidOutBoxes["orders"];
    Point grab = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(orders.Center), window)!.Value;
    window.MouseDown(grab, MouseButton.Left);
    window.MouseMove(grab + new Vector(150, 120), RawInputModifiers.LeftMouseButton);
    window.MouseUp(grab + new Vector(150, 120), MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    Rect movedOrders = canvas.LaidOutBoxes["orders"];

    // When
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();

    // Then
    MainWindow opened = Assert.Single(window.OpenedWindows);
    opened.UpdateLayout();
    Assert.NotEqual(orders, movedOrders);
    Assert.Equal(movedOrders, CanvasOf(opened).LaidOutBoxes["orders"]);
  }

  [AvaloniaFact]
  public void SecondaryWindowCloseButton_ClosesOnlyIt_PrimaryAndSystemStayOpen()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    opened.KeyPress(Key.W, CommandKey() | RawInputModifiers.Shift, PhysicalKey.W, "W");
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    opened.KeyPress(Key.W, CommandKey(), PhysicalKey.W, "w");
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    dialogs.AnswerFolderToSave("/systems/shop");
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);

    // When
    AddComponent(viewModel, dialogs, "shipping");
    opened.UpdateLayout();

    // Then
    Assert.Contains("shipping", CanvasOf(opened).LaidOutBoxes.Keys);
  }

  [AvaloniaFact]
  public void OpenPlanFromPrimary_SecondaryShowsPlan()
  {
    // Given
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Session.OpenWindow(viewModel, MapPlace.SystemLevel);
    MainWindowViewModel secondary = viewModel.Session.Windows[^1];
    Dispatcher.UIThread.RunJobs();
    MainWindow opened = Assert.Single(window.OpenedWindows);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));

    // When
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(secondary.Map!.PlanChanges.IsShown);
    Assert.True(opened.FindControl<MenuItem>(MainWindow.DiffsOnlyMenuItemName)!.IsVisible);
  }

  [AvaloniaFact]
  public void ClosePlan_TurnsOffDiffsOnlyInEveryWindow()
  {
    // Given
    ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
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
    MainWindow window = ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out _);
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

  private static MainWindow ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel)
  {
    return ShowShopWithOrdersAndBilling(out viewModel, out _, out _);
  }

  private static MainWindow ShowShopWithOrdersAndBilling(
    out MainWindowViewModel viewModel,
    out ScriptedDialogService dialogs,
    out FakeSystemSessions sessions)
  {
    dialogs = new ScriptedDialogService();
    sessions = new FakeSystemSessions();
    ScriptedDialogService answers = dialogs;
    viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    answers.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    foreach (string componentId in new[] { "orders", "billing" })
    {
      answers.AnswerDialog(dialogViewModel =>
      {
        ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
        dialog.IdText = componentId;
        dialog.Name = componentId;
        return dialog.Confirm();
      });
      ((SystemLevelViewModel)viewModel.Map!.Level).AddComponentCommand.Execute(null);
      Dispatcher.UIThread.RunJobs();
    }

    window.UpdateLayout();
    return window;
  }

  private static RawInputModifiers CommandKey()
  {
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    return commandModifiers == KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;
  }

  private static void DoubleClickBox(MainWindow window, MapCanvas canvas, string key, RawInputModifiers modifiers)
  {
    Point canvasPoint = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);
    Point center = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    window.MouseDown(center, MouseButton.Left, modifiers);
    window.MouseUp(center, MouseButton.Left, modifiers);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
