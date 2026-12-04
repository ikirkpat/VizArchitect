using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class HideTests
{
  [AvaloniaFact]
  public void CtrlH_HidesTheSelectedBox()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders", "billing");
    MapCanvas canvas = CanvasOf(window);
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == "orders"));
    canvas.Focus();

    // When
    window.KeyPress(Key.H, RawInputModifiers.Control, PhysicalKey.H, "h");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(canvas.LaidOutBoxes.ContainsKey("orders"));
    Assert.True(canvas.LaidOutBoxes.ContainsKey("billing"));
  }

  [AvaloniaFact]
  public void ShowHiddenMenuItems_AreDisabled_UntilABoxIsHidden()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders");
    MenuItem showHidden = window.FindControl<MenuItem>(MainWindow.ShowHiddenMenuItemName)!;
    MenuItem showAllHidden = window.FindControl<MenuItem>(MainWindow.ShowAllHiddenMenuItemName)!;
    bool couldShowBefore = showHidden.Command!.CanExecute(null) || showAllHidden.Command!.CanExecute(null);

    // When
    HideBox(viewModel, "orders");

    // Then
    Assert.False(couldShowBefore);
    Assert.True(showHidden.Command!.CanExecute(null));
    Assert.True(showAllHidden.Command!.CanExecute(null));
  }

  [AvaloniaFact]
  public void ShowAllHidden_PutsTheBoxBackWhereItWas_WithoutMovingTheView()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders", "billing");
    MapCanvas canvas = CanvasOf(window);
    Rect ordersBefore = canvas.LaidOutBoxes["orders"];
    Rect billingBefore = canvas.LaidOutBoxes["billing"];
    canvas.Viewport.PanBy(new Vector(-120, 45));
    Vector panBefore = canvas.Viewport.Pan;
    double zoomBefore = canvas.Viewport.Zoom;
    HideBox(viewModel, "orders");
    bool isHidden = !canvas.LaidOutBoxes.ContainsKey("orders");

    // When
    window.FindControl<MenuItem>(MainWindow.ShowAllHiddenMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isHidden);
    Assert.Equal(ordersBefore, canvas.LaidOutBoxes["orders"]);
    Assert.Equal(billingBefore, canvas.LaidOutBoxes["billing"]);
    Assert.Equal(panBefore, canvas.Viewport.Pan);
    Assert.Equal(zoomBefore, canvas.Viewport.Zoom);
  }

  [AvaloniaFact]
  public void ShowHiddenDialog_PickingABox_ShowsItRightAway()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders", "billing");
    HideBox(viewModel, "orders");
    HideBox(viewModel, "billing");
    ShowHiddenDialogViewModel dialogViewModel = new ShowHiddenDialogViewModel(viewModel.Map!.Level);
    ShowHiddenDialog dialog = new ShowHiddenDialog(dialogViewModel);
    dialog.Show(window);
    dialog.FindControl<TextBox>(ShowHiddenDialog.SearchBoxName)!.Text = "bill";
    Dispatcher.UIThread.RunJobs();
    ListBox list = dialog.FindControl<ListBox>(ShowHiddenDialog.HiddenListName)!;

    // When
    list.SelectedItem = Assert.Single(dialogViewModel.Matches);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(CanvasOf(window).LaidOutBoxes.ContainsKey("billing"));
    Assert.False(CanvasOf(window).LaidOutBoxes.ContainsKey("orders"));
    Assert.Empty(dialogViewModel.Matches);
  }

  private static void HideBox(MainWindowViewModel viewModel, string key)
  {
    MapLevelViewModel level = viewModel.Map!.Level;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == key));
    level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static MainWindow ShowSystemLevel(out MainWindowViewModel viewModel, params string[] componentIds)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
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

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    foreach (string componentId in componentIds)
    {
      openSystem.AddComponent(ItemId.Parse(componentId), componentId, null);
    }

    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }
}
