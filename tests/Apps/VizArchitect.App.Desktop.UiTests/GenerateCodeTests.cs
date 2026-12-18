using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class GenerateCodeTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");

  [AvaloniaFact]
  public async Task GenerateCode_FromBuildUnitMenu_ShowsBusyOverlayThenProblem()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    openSystem.GenerateGate = new TaskCompletionSource();
    openSystem.FailGenerateWith(new BuildUnitRef(OrdersId, ApiId), "It isn't restored.");
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Control overlay = mapView.FindControl<Control>(SystemMapView.BusyOverlayName)!;
    bool isOverlayShownBefore = overlay.IsVisible;

    // When
    Point boxCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["api"].Center);
    window.MouseDown(canvas.TranslatePoint(boxCenter, window)!.Value, MouseButton.Right);
    window.MouseUp(canvas.TranslatePoint(boxCenter, window)!.Value, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
    MenuItem generate = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.GenerateCode));
    generate.Command!.Execute(generate.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    bool isOverlayShownDuring = overlay.IsVisible;
    openSystem.GenerateGate.SetResult();
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(isOverlayShownBefore);
    Assert.True(isOverlayShownDuring);
    Assert.False(overlay.IsVisible);
    string error = Assert.Single(dialogs.ErrorsShown);
    Assert.Contains("It isn't restored.", error);
  }

  [AvaloniaFact]
  public async Task GenerateCode_WhileRunning_OverlayShowsTheBuildUnitStageAndMember()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    openSystem.GenerateGate = new TaskCompletionSource();
    openSystem.GenerateReports = new[] { new GenerationProgressDto("Orders API", 1, 0, 2, GenerationStage.ReadingMethodFlows, "Service.Place", 3, 8) };
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;

    // When
    Task run = viewModel.Map!.GenerateCode(new[] { new BuildUnitRef(OrdersId, ApiId) });
    Dispatcher.UIThread.RunJobs();
    List<string?> shown = OverlayTextsOf(mapView);
    openSystem.GenerateGate.SetResult();
    Dispatcher.UIThread.RunJobs();
    await run;

    // Then
    Assert.Contains("Orders API", shown);
    Assert.Contains("Reading method flows · member 3 of 8", shown);
    Assert.Contains("Service.Place", shown);
  }

  [AvaloniaFact]
  public async Task GenerateCode_WhileTwoBuildUnitsAreRead_ShowsALineForEachAndTheDoneCount()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    openSystem.GenerateGate = new TaskCompletionSource();

    openSystem.GenerateReports = new[]
    {
      new GenerationProgressDto("Orders API", 1, 1, 3, GenerationStage.ReadingMembers, "Service.Place", 3, 8),
      new GenerationProgressDto("Orders.Core", 2, 1, 3, GenerationStage.LoadingProject, null, 0, 0),
    };

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;

    // When
    Task run = viewModel.Map!.GenerateCode(new[] { new BuildUnitRef(OrdersId, ApiId) });
    Dispatcher.UIThread.RunJobs();
    List<string?> shown = OverlayTextsOf(mapView);
    string overall = mapView.FindControl<TextBlock>(SystemMapView.ProgressOverallTextName)!.Text!;
    openSystem.GenerateGate.SetResult();
    Dispatcher.UIThread.RunJobs();
    await run;

    // Then
    Assert.Equal("1 of 3 build units done", overall);
    Assert.Contains("Orders API", shown);
    Assert.Contains("Service.Place", shown);
    Assert.Contains("Orders.Core", shown);
    Assert.Contains("Loading project…", shown);
  }

  // Every text shown on the busy overlay right now, after laying the window out.
  private static List<string?> OverlayTextsOf(SystemMapView mapView)
  {
    Border overlay = mapView.FindControl<Border>(SystemMapView.BusyOverlayName)!;
    overlay.UpdateLayout();

    return overlay.GetVisualDescendants()
      .OfType<TextBlock>()
      .Where(text => text.IsEffectivelyVisible)
      .Select(text => text.Text)
      .ToList();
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
    await openSystem.SetMachineCodeLocation(Path.GetFullPath("/code/shop"));
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, CodePath.Parse("src/Api/Api.csproj"), ItemId.Parse("csharp"));
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
