using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class MethodFlowPlanTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeBoxRef Place = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Place"));

  [AvaloniaFact]
  public async Task DropDecisionFromPalette_ShowsAGreenDecision()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => viewModel.Map!.OpenFlowLevel(Place));
    MapCanvas canvas = CanvasOf(window);
    PaletteItemViewModel decision = viewModel.Map!.Palette.Items.Single(item => item.Kind == PaletteItemKind.Decision);
    Point exitCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["0.0.1"].Center);

    // When
    Settle(window, () => canvas.DropPaletteItem(decision, exitCenter));

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddFlowStep), write.Method);
    FlowStepDraft draft = Assert.IsType<FlowStepDraft>(write.Arguments[0]);
    Assert.Equal(FlowNodeKind.Decision, draft.Kind);
    Assert.Equal(new FlowPlace(null, 0, "1"), draft.Place);
    Assert.Equal(BoxShape.Decision, canvas.ShapeOf("0.0.2"));
    Assert.Same(PlanBrushes.NewFill, canvas.FillOf("0.0.2"));
  }

  [AvaloniaFact]
  public async Task DragStepOntoAnotherNode_MovesIt()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopUnderAPlan();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => viewModel.Map!.OpenFlowLevel(Place));
    MapCanvas canvas = CanvasOf(window);
    Point validPoint = WindowPointOf(window, canvas, "0.0.0");
    Point exitPoint = WindowPointOf(window, canvas, "0.0.1");

    // When
    window.MouseDown(validPoint, MouseButton.Left);
    window.MouseMove(exitPoint, RawInputModifiers.LeftMouseButton);
    window.MouseUp(exitPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveFlowStep), write.Method);
    Assert.Equal(new FlowStepRef(Place, "0"), write.Arguments[0]);
    Assert.Equal(new FlowPlace(null, 0, "1"), write.Arguments[1]);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopUnderAPlan()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));

    // Like Core, a decision the plan adds shows, as new, at the end of the flow.
    openSystem.AnswerMethodFlow(_ => PlaceFlow(openSystem.PlanWrites.Any(write => write.Method == nameof(IOpenSystem.AddFlowStep))));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    return (viewModel, openSystem);
  }

  // Place() decides whether the order is valid, then returns; with the plan's decision after that.
  private static MethodFlowDto PlaceFlow(bool hasPlannedDecision)
  {
    List<FlowNodeDto> steps = new List<FlowNodeDto>
    {
      Step("0.0.0", "0", FlowNodeKind.Decision, "valid"),
      Step("0.0.1", "1", FlowNodeKind.Exit, "return"),
    };
    if (hasPlannedDecision)
    {
      PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
      steps.Add(Step("0.0.2", "plan-1", FlowNodeKind.Decision, "condition") with { PlanStatus = isNew });
    }

    FlowNodeDto root = new FlowNodeDto("0", "member:place", FlowNodeKind.Method, "Place()", null, Place, null, new[] { new FlowBranchDto(null, steps) }, null, false, true, null, null, null);
    return new MethodFlowDto(root, Array.Empty<FlowClassBoxDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static FlowNodeDto Step(string path, string key, FlowNodeKind kind, string text)
  {
    return new FlowNodeDto(path, "step:" + path, kind, text, text, null, null, Array.Empty<FlowBranchDto>(), null, false, false, null, null, new FlowStepRef(Place, key));
  }

  private static Point WindowPointOf(MainWindow window, MapCanvas canvas, string boxKey)
  {
    Point screenPoint = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[boxKey].Center);
    return canvas.TranslatePoint(screenPoint, window)!.Value;
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static async Task<MainWindow> OpenShop(MainWindowViewModel viewModel)
  {
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystem.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static void Settle(MainWindow window, Action act)
  {
    act();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }
}
