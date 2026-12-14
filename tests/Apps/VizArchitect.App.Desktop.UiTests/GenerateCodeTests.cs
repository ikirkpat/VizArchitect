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
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    await StartSystemInOrdersWithItsApi(window, viewModel, dialogs);
    FakeOpenSystem openSystem = sessions.Created[0];
    openSystem.GenerateGate = new TaskCompletionSource();
    openSystem.GenerateReports = new[] { new GenerationProgressDto("Orders API", 1, 2, GenerationStage.ReadingMethodFlows, "Service.Place", 3, 8) };
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;

    // When
    Task run = viewModel.Map!.GenerateCode(new[] { new BuildUnitRef(OrdersId, ApiId) });
    Dispatcher.UIThread.RunJobs();
    string buildUnitShown = mapView.FindControl<TextBlock>(SystemMapView.ProgressBuildUnitTextName)!.Text!;
    string stageShown = mapView.FindControl<TextBlock>(SystemMapView.ProgressStageTextName)!.Text!;
    TextBlock member = mapView.FindControl<TextBlock>(SystemMapView.ProgressMemberTextName)!;
    string memberShown = member.Text!;
    bool isMemberShown = member.IsVisible;
    openSystem.GenerateGate.SetResult();
    Dispatcher.UIThread.RunJobs();
    await run;

    // Then
    Assert.Equal("Orders API · build unit 1 of 2", buildUnitShown);
    Assert.Equal("Reading method flows · member 3 of 8", stageShown);
    Assert.Equal("Service.Place", memberShown);
    Assert.True(isMemberShown);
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
