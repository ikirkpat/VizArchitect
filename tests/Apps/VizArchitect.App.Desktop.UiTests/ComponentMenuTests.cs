using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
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

public class ComponentMenuTests
{
  [AvaloniaFact]
  public void RightClickABox_Rename_ChangesIdAndNameAndKeepsItsSpot()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    DragFrom(window, canvas, canvas.LaidOutBoxes["orders"].Center, new Vector(120, 60));
    Rect draggedTo = canvas.LaidOutBoxes["orders"];
    string newId = "orders-api";
    string newName = "Orders API";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      RenameComponentDialogViewModel dialog = (RenameComponentDialogViewModel)dialogViewModel;
      dialog.IdText = newId;
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, draggedTo.Center);
    ContextMenu menu = canvas.BoxMenu!;
    bool isMenuOpen = menu.IsOpen;
    string? selectedKey = viewModel.Map!.Level.Selection.SingleBox?.Key;
    List<object?> headers = menu.GetRealizedContainers().OfType<MenuItem>().Select(item => item.Header).ToList();
    Execute(menu, MapText.RenameComponent);

    // Then
    Assert.True(isMenuOpen);
    Assert.Equal("orders", selectedKey);
    Assert.Equal(new object?[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.EditComponent, MapText.RenameComponent, MapText.Hide, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.RemoveComponent }, headers);
    MapBoxViewModel box = Assert.Single(canvas.Level!.Boxes);
    Assert.Equal(newId, box.Key);
    Assert.Equal(newName, box.Name);
    Assert.Equal(draggedTo.TopLeft, canvas.LaidOutBoxes[newId].TopLeft);
    Assert.StartsWith(WindowText.UnsavedMark, window.Title);
  }

  [AvaloniaFact]
  public void RightClickABox_Edit_OpensTheEditDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    string newDescription = "Takes orders";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      ComponentDialogViewModel dialog = (ComponentDialogViewModel)dialogViewModel;
      dialog.Description = newDescription;
      return dialog.Confirm();
    });

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes["orders"].Center);
    Execute(canvas.BoxMenu!, MapText.EditComponent);

    // Then
    ComponentDto component = Assert.Single(viewModel.Map!.OpenSystem.Current.Components);
    Assert.Equal(newDescription, component.Description);
  }

  [AvaloniaFact]
  public void RightClickABox_Remove_AsksThenRemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerConfirm(true);

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes["orders"].Center);
    Execute(canvas.BoxMenu!, MapText.RemoveComponent);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(canvas.Level!.Boxes);
  }

  [AvaloniaFact]
  public void RenameDialog_ShowsOnlyIdAndName()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, scriptedDialogs, "orders");
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    ComponentDto component = Assert.Single(openSystem.Current.Components);
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    RenameComponentDialogViewModel dialogViewModel = new RenameComponentDialogViewModel(openSystem, component);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();

    // Then
    Window dialog = Assert.Single(window.OwnedWindows);
    Assert.IsType<RenameDialog>(dialog);
    Assert.Equal(DialogText.RenameComponentTitle, dialog.Title);
    Assert.Equal(2, dialog.GetVisualDescendants().OfType<TextBox>().Count());
    dialog.Close(false);
    Dispatcher.UIThread.RunJobs();
    Assert.True(showing.IsCompleted);
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
  }

  private static void StartSystemWithComponent(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs,
    string componentId)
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

    ItemId id = ItemId.Parse(componentId);
    viewModel.Map!.OpenSystem.AddComponent(id, componentId, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static void Execute(ContextMenu menu, string header)
  {
    MenuItem item = menu.GetRealizedContainers().OfType<MenuItem>().Single(menuItem => Equals(menuItem.Header, header));
    item.Command!.Execute(item.CommandParameter);
    Dispatcher.UIThread.RunJobs();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point canvasPoint = canvas.Viewport.ToScreenPoint(mapPoint);
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point mapPoint, Vector distance)
  {
    Point canvasPoint = canvas.Viewport.ToScreenPoint(mapPoint);
    Point start = canvas.TranslatePoint(canvasPoint, window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    window.UpdateLayout();
  }
}
