using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class FindTests
{
  [AvaloniaFact]
  public async Task CtrlDoubleClickResult_OpensNewTabAndSelects()
  {
    // Given
    MainWindow window = ShowSystemLevel(out _, out _, out FakeOpenSystem openSystem);
    FoundItemDto foundOrders = MapWindowDriver.FoundComponent(OrdersId.Value);
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(BillingId.Value);
    openSystem.ScriptFind(foundOrders, foundBilling);
    FindDialogViewModel dialogViewModel = new FindDialogViewModel(openSystem, null, CodeGrouping.Namespace);
    FindDialog dialog = new FindDialog(dialogViewModel);
    Task<bool> showing = dialog.ShowDialog<bool>(window);
    Dispatcher.UIThread.RunJobs();
    dialogViewModel.SearchText = "r";
    Dispatcher.UIThread.RunJobs();
    ListBox results = dialog.FindControl<ListBox>(FindDialog.ResultListName)!;
    Control billing = results.ContainerFromIndex(1)!;
    Point center = MapWindowDriver.CenterOf(billing, dialog);

    // When
    dialog.MouseDown(center, MouseButton.Left, RawInputModifiers.Control);
    dialog.MouseUp(center, MouseButton.Left, RawInputModifiers.Control);
    dialog.MouseDown(center, MouseButton.Left, RawInputModifiers.Control);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(await showing);
    string? pickedName = dialogViewModel.Picked?.Name;
    Assert.Equal(BillingId.Value, pickedName);
    Assert.Equal(OpenWay.NewTabInFront, dialogViewModel.PickedWay);
  }

  [AvaloniaFact]
  public void PickInNewTab_OpensNewTabAndSelectsThere()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeOpenSystem openSystem);
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(BillingId.Value);
    openSystem.ScriptFind(foundBilling);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "bill";
      find.Pick(find.Results[0], OpenWay.NewTabInFront);
      return true;
    });
    viewModel.Map!.Show(MapPlace.World);

    // When
    window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.F, "f");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(2, viewModel.Map!.Tabs.Tabs.Count);
    Assert.Same(viewModel.Map.Tabs.Tabs[1], viewModel.Map.Tabs.Active);
    string? selectedKey = viewModel.Map.Level.Selection.SingleBox?.Key;
    Assert.Equal(BillingId.Value, selectedKey);
  }

  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");

  [AvaloniaFact]
  public void CtrlF_OpensFind_AndPickingAnItemSelectsItAndCentersTheMapOnIt()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeOpenSystem openSystem);
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(BillingId.Value);
    openSystem.ScriptFind(foundBilling);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "bill";
      find.Pick(find.Results[0]);
      return true;
    });
    MapCanvas canvas = CanvasOf(window);
    MenuItem findItem = window.FindControl<MenuItem>(MainWindow.FindMenuItemName)!;

    // When
    window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.F, "f");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(WindowText.Find, findItem.Header);
    Assert.Equal(new KeyGesture(Key.F, KeyModifiers.Control), findItem.InputGesture);
    Assert.Equal("billing", viewModel.Map!.Level.Selection.SingleBox?.Key);
    Point billingOnScreen = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["billing"].Center);
    Point viewCenter = new Rect(canvas.Bounds.Size).Center;
    Assert.Equal(viewCenter.X, billingOnScreen.X, 3);
    Assert.Equal(viewCenter.Y, billingOnScreen.Y, 3);
  }

  [AvaloniaFact]
  public async Task FindDialog_TypeThenDownArrowThenEnter_PicksTheSecondItemAndCloses()
  {
    // Given
    MainWindow window = ShowSystemLevel(out _, out _, out FakeOpenSystem openSystem);
    FoundItemDto foundOrders = MapWindowDriver.FoundComponent(OrdersId.Value);
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(BillingId.Value);
    openSystem.ScriptFind(foundOrders, foundBilling);
    FindDialogViewModel dialogViewModel = new FindDialogViewModel(openSystem, null, CodeGrouping.Namespace);
    FindDialog dialog = new FindDialog(dialogViewModel);
    Task<bool> showing = dialog.ShowDialog<bool>(window);
    Dispatcher.UIThread.RunJobs();
    TextBox search = dialog.FindControl<TextBox>(FindDialog.SearchBoxName)!;
    CheckBox entireSystem = dialog.FindControl<CheckBox>(FindDialog.SearchEntireSystemBoxName)!;

    // When
    dialog.KeyTextInput("r");
    Dispatcher.UIThread.RunJobs();
    dialog.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
    dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal("r", search.Text);
    Assert.Equal(DialogText.SearchEntireSystem, entireSystem.Content);
    Assert.False(entireSystem.IsChecked);
    Assert.True(await showing);
    Assert.Equal("billing", dialogViewModel.Picked?.Name);
  }

  [AvaloniaFact]
  public async Task FindDialog_DoubleClickAnItem_PicksItAndCloses()
  {
    // Given
    MainWindow window = ShowSystemLevel(out _, out _, out FakeOpenSystem openSystem);
    FoundItemDto foundOrders = MapWindowDriver.FoundComponent(OrdersId.Value);
    FoundItemDto foundBilling = MapWindowDriver.FoundComponent(BillingId.Value);
    openSystem.ScriptFind(foundOrders, foundBilling);
    FindDialogViewModel dialogViewModel = new FindDialogViewModel(openSystem, null, CodeGrouping.Namespace);
    FindDialog dialog = new FindDialog(dialogViewModel);
    Task<bool> showing = dialog.ShowDialog<bool>(window);
    Dispatcher.UIThread.RunJobs();
    dialogViewModel.SearchText = "r";
    Dispatcher.UIThread.RunJobs();
    ListBox results = dialog.FindControl<ListBox>(FindDialog.ResultListName)!;
    Control billing = results.ContainerFromIndex(1)!;
    Point center = billing.TranslatePoint(new Point(billing.Bounds.Width / 2, billing.Bounds.Height / 2), dialog)!.Value;

    // When: the second press is the double-click, and the dialog closes on it
    dialog.MouseDown(center, MouseButton.Left);
    dialog.MouseUp(center, MouseButton.Left);
    dialog.MouseDown(center, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(await showing);
    Assert.Equal("billing", dialogViewModel.Picked?.Name);
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindow ShowSystemLevel(out MainWindowViewModel viewModel, out ScriptedDialogService dialogs, out FakeOpenSystem openSystem)
  {
    dialogs = new ScriptedDialogService();
    viewModel = TestWindows.NewPrimary(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "shop";
      dialog.Name = "Shop";
      return dialog.Confirm();
    });
    window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "orders", null);
    openSystem.AddComponent(BillingId, "billing", null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }
}
