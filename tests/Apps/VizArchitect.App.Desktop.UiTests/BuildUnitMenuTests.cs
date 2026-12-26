using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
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

public class BuildUnitMenuTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");

  [AvaloniaFact]
  public async Task RightClickABuildUnit_ShowsOpenEditRenameEditCodeGenerateExpandHideRemove()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center));
    List<object?> headers = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Select(item => item.Header).ToList();

    // Then
    Assert.True(canvas.BoxMenu.IsOpen);
    Assert.Equal("api", canvas.Level!.Selection.SingleBox?.Key);
    Assert.Equal(new object?[] { MapText.Open, MapText.OpenInNewTab, MapText.SplitToNewWindow, MapText.EditBuildUnit, MapText.RenameBuildUnit, MapText.EditCode, MapText.GenerateCode, MapText.Expand, MapText.Hide, MapText.HideEverythingElse, MapText.ShowConnectionsTo, MapText.ShowConnectionsFrom, MapText.MoveToComponent, MapText.RemoveBuildUnit, MapText.MoveToRegion }, headers);
  }

  [AvaloniaFact]
  public async Task ClickHide_HidesTheBuildUnitAndClosesTheMenu()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center));
    MenuItem hide = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Hide));

    // When
    ClickMenuItem(hide);

    // Then
    Assert.DoesNotContain("api", canvas.LaidOutBoxes.Keys);
    Assert.False(canvas.BoxMenu.IsOpen);
  }

  [AvaloniaFact]
  public async Task EditCode_ChangesTheCodePath()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, scriptedDialogs);
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    BuildUnitDto api = openSystem.Current.Components[0].BuildUnits[0];
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    CodePathDialogViewModel dialogViewModel = new CodePathDialogViewModel(openSystem, api, dialogs);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(window.OwnedWindows);
    List<TextBox> boxes = dialog.GetVisualDescendants().OfType<TextBox>().ToList();
    TextBox codePathBox = Assert.Single(boxes);
    codePathBox.Text = Path.Combine(CodeLocation, "src", "Orders.Web");
    ClickOk(dialog);

    // Then
    Assert.IsType<CodePathDialog>(dialog);
    Assert.Equal(DialogText.EditCodeTitle, dialog.Title);
    Assert.True(await showing);
    BuildUnitDto edited = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("src/Orders.Web", edited.CodePath?.Value);
    Assert.Equal("Orders API", edited.Name);
  }

  [AvaloniaFact]
  public async Task Rename_UsesTheRenameDialog()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, scriptedDialogs);
    IOpenSystem openSystem = viewModel.Map!.OpenSystem;
    BuildUnitDto api = openSystem.Current.Components[0].BuildUnits[0];
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    RenameBuildUnitDialogViewModel dialogViewModel = new RenameBuildUnitDialogViewModel(openSystem, api);

    // When
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(window.OwnedWindows);
    List<TextBox> boxes = dialog.GetVisualDescendants().OfType<TextBox>().ToList();
    boxes[0].Text = "web-api";
    boxes[1].Text = "Web API";
    ClickOk(dialog);

    // Then
    Assert.IsType<RenameDialog>(dialog);
    Assert.Equal(DialogText.RenameBuildUnitTitle, dialog.Title);
    Assert.Equal(2, boxes.Count);
    Assert.True(await showing);
    BuildUnitDto renamed = Assert.Single(openSystem.Current.Components[0].BuildUnits);
    Assert.Equal("web-api", renamed.Id.Value);
    Assert.Equal("src/Api", renamed.CodePath?.Value);
  }

  [AvaloniaFact]
  public async Task Remove_AsksThenRemovesTheBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerConfirm(true);

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center));
    MenuItem remove = canvas.BoxMenu!
      .GetRealizedContainers()
      .OfType<MenuItem>()
      .Single(item => Equals(item.Header, MapText.RemoveBuildUnit));

    remove.Command!.Execute(remove.CommandParameter);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(canvas.Level!.Boxes);
    Assert.True(viewModel.Map!.OpenSystem.HasUnsavedChanges);
  }

  [AvaloniaFact]
  public async Task MoveToComponent_PicksAComponent_MovesTheBuildUnit()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.ScriptFind(new FoundItemDto("Billing", "«component»", Array.Empty<string>(), FoundPlace.ElsewhereInSystem, null, billingId, null));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      MoveToComponentDialogViewModel dialog = (MoveToComponentDialogViewModel)dialogViewModel;
      dialog.SearchText = "bill";
      return dialog.Confirm();
    });
    MapCanvas canvas = CanvasOf(window);
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center));
    MenuItem move = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.MoveToComponent));

    // When
    ClickMenuItem(move);

    // Then
    BuildUnitMove moved = Assert.Single(openSystem.BuildUnitMoves);
    Assert.Equal(new[] { new BuildUnitRef(OrdersId, ItemId.Parse("api")) }, moved.BuildUnits);
    Assert.Equal(billingId, moved.ToComponentId);
    Assert.Empty(canvas.Level!.Boxes);
  }

  [AvaloniaFact]
  public async Task MoveToComponentDialog_TypeAndPressEnter_MovesTheBuildUnit()
  {
    // Given
    ScriptedDialogService scriptedDialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(scriptedDialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, scriptedDialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId billingId = ItemId.Parse("billing");
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.ScriptFind(new FoundItemDto("Billing", "«component»", Array.Empty<string>(), FoundPlace.ElsewhereInSystem, null, billingId, null));
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => window);
    BuildUnitRef api = new BuildUnitRef(OrdersId, ItemId.Parse("api"));
    MoveToComponentDialogViewModel dialogViewModel = new MoveToComponentDialogViewModel(openSystem, new[] { api });
    Task<bool> showing = dialogs.ShowDialog(dialogViewModel);
    Dispatcher.UIThread.RunJobs();
    Window dialog = Assert.Single(window.OwnedWindows);
    TextBox search = dialog.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == MoveToComponentDialog.SearchBoxName);

    // When
    search.Text = "bill";
    dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<MoveToComponentDialog>(dialog);
    Assert.Equal(DialogText.MoveToComponentTitle, dialog.Title);
    Assert.True(await showing);
    Assert.Equal(billingId, Assert.Single(openSystem.BuildUnitMoves).ToComponentId);
  }

  [AvaloniaFact]
  public async Task Remove_OnAVisitingBuildUnit_IsEnabledAndRemovesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId billingId = ItemId.Parse("billing");
    ItemId sharedId = ItemId.Parse("shared");
    CodeOwnerRef shared = CodeOwnerRef.ForBuildUnit(billingId, sharedId);
    CodeBoxDto sharedBox = new CodeBoxDto(CodeBoxRef.ForOwner(shared), "Shared", "«build unit»", null, CodeOwnership.OtherOwned, true, false, true, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(new[] { sharedBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.AddComponent(billingId, "Billing", null);
    openSystem.AddBuildUnit(billingId, sharedId, "Shared", null, null, null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    string sharedKey = MapBoxViewModel.KeyOf(CodeBoxRef.ForOwner(shared));
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[sharedKey].Center));
    MenuItem remove = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.RemoveBuildUnit));
    bool isEnabled = remove.IsEffectivelyEnabled;
    dialogs.AnswerConfirm(true);

    // When
    ClickMenuItem(remove);

    // Then
    Assert.True(isEnabled);
    Assert.Empty(openSystem.Current.Components.Single(component => component.Id == billingId).BuildUnits);
  }

  private static void ClickOk(Window dialog)
  {
    Button ok = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, DialogText.Ok));
    ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
  }

  // Clicks a menu item with the mouse, in the popup that shows it, the way a user does.
  private static void ClickMenuItem(MenuItem item)
  {
    TopLevel popup = TopLevel.GetTopLevel(item)!;
    Point center = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), popup)!.Value;
    popup.MouseDown(center, MouseButton.Left);
    popup.MouseUp(center, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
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

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return TestWindows.NewPrimary(dialogs, sessions);
  }

  private static async Task StartSystemInOrdersWithItsApi(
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
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, CodePath.Parse("src/Api"), null);
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
