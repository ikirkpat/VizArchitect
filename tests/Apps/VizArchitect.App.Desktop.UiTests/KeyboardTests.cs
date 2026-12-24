using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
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

public class KeyboardTests
{
  [AvaloniaTheory]
  [InlineData(Key.Delete, PhysicalKey.Delete)]
  [InlineData(Key.Back, PhysicalKey.Backspace)]
  public void RemoveKey_OnASelectedBox_AsksThenRemovesIt(Key key, PhysicalKey physicalKey)
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, canvas.LaidOutBoxes["orders"].Center);
    dialogs.AnswerConfirm(true);

    // When
    window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("orders", question);
    Assert.Empty(canvas.Level!.Boxes);
  }

  [AvaloniaTheory]
  [InlineData(Key.Delete, PhysicalKey.Delete)]
  [InlineData(Key.Back, PhysicalKey.Backspace)]
  public void RemoveKey_OnASelectedBuildUnit_AsksThenRemovesIt(Key key, PhysicalKey physicalKey)
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, canvas.LaidOutBoxes["api"].Center);
    dialogs.AnswerConfirm(true);

    // When
    window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("Orders API", question);
    Assert.Empty(canvas.Level!.Boxes);
  }

  [AvaloniaFact]
  public void BackspaceWithNothingSelectedInAComponent_DoesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20));

    // When
    window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Single(canvas.Level!.Boxes);
  }

  [AvaloniaFact]
  public void DeleteKey_WithNothingSelected_DoesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, new Point(canvas.Bounds.Width - 20, canvas.Bounds.Height - 20));

    // When
    window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Single(canvas.Level!.Boxes);
  }

  [AvaloniaFact]
  public void CommandS_SavesLikeFileSave()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    dialogs.AnswerFolderToSave("/systems/shop");

    // When
    PressCommandKey(window, Key.S, PhysicalKey.S);

    // Then
    Assert.Equal("/systems/shop", sessions.Created[0].SavedTo);
    Assert.DoesNotContain(WindowText.UnsavedMark, window.Title);
  }

  [AvaloniaFact]
  public void CommandS_WithNothingToSave_DoesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    // When
    PressCommandKey(window, Key.S, PhysicalKey.S);

    // Then
    Assert.Empty(sessions.Created);
  }

  [AvaloniaFact]
  public void CommandAltS_WithAPlanOpen_SavesThePlanAs()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeOpenSystem openSystem = PlanTests.SavedShop();
    ItemId planId = ItemId.Parse("add-payments");
    DateTimeOffset startedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), startedAt, startedAt, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlanId = planId;
    MainWindow window = PlanTests.OpenWindowOn(openSystem, dialogs);
    dialogs.AnswerPlanFileToSave("/archive/payments.vap");

    // When
    PressCommandKey(window, Key.S, PhysicalKey.S, RawInputModifiers.Alt);

    // Then
    Assert.Equal("/archive/payments.vap", openSystem.SavedPlanAs);
  }

  [AvaloniaFact]
  public void CommandO_OpensLikeFileOpen()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = "/systems/billing";
    SystemDto billing = new SystemDto(ItemId.Parse("billing"), "Billing", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), Array.Empty<RegionDto>(), CodeGrouping.Namespace);
    sessions.PutSystem(folderPath + "/shop.vas", new FakeOpenSystem(billing, folderPath, false));
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs, sessions);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");

    // When
    PressCommandKey(window, Key.O, PhysicalKey.O);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal("Billing", viewModel.Map!.OpenSystem.Current.Name);
  }

  [AvaloniaFact]
  public void CommandN_StartsANewSystemLikeFileNew()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    dialogs.AnswerUnsaved(UnsavedChoice.Discard);
    string newName = "Billing";
    dialogs.AnswerDialog(dialogViewModel =>
    {
      NewSystemDialogViewModel dialog = (NewSystemDialogViewModel)dialogViewModel;
      dialog.IdText = "billing";
      dialog.Name = newName;
      return dialog.Confirm();
    });

    // When
    PressCommandKey(window, Key.N, PhysicalKey.N);

    // Then
    Assert.Equal(1, dialogs.UnsavedQuestionsAsked);
    Assert.Equal(newName, viewModel.Map!.OpenSystem.Current.Name);
  }

  [AvaloniaFact]
  public void CommandM_OnASelectedBuildUnit_OpensMoveToComponent()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, canvas.LaidOutBoxes["api"].Center);
    List<object> shown = new List<object>();
    dialogs.AnswerDialog(dialog =>
    {
      shown.Add(dialog);
      return false;
    });

    // When
    PressCommandKey(window, Key.M, PhysicalKey.M);

    // Then
    MoveToComponentDialogViewModel opened = Assert.IsType<MoveToComponentDialogViewModel>(Assert.Single(shown));
    Assert.Equal(new[] { new BuildUnitRef(ordersId, ItemId.Parse("api")) }, opened.BuildUnits);
  }

  [AvaloniaFact]
  public void CommandShiftL_OpensTheSystemCodeLocationDialog()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    string codePath = Path.GetFullPath("/code/shop");
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      return dialog.Confirm();
    });

    // When
    PressCommandKey(window, Key.L, PhysicalKey.L, RawInputModifiers.Shift);

    // Then
    Assert.Equal(codePath, viewModel.Map!.OpenSystem.CodeLocation);
  }

  [AvaloniaFact]
  public void Command0_FitsTheLevelInView()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);

    // When
    PressCommandKey(window, Key.D0, PhysicalKey.Digit0);

    // Then
    Assert.Equal(new[] { MapViewRequest.FitToView }, requests);
  }

  [AvaloniaFact]
  public void CommandL_AsksThenResetsTheLayout()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    List<MapViewRequest> requests = new List<MapViewRequest>();
    viewModel.Map!.Level.ViewRequested += (sender, request) => requests.Add(request);
    dialogs.AnswerConfirm(true);

    // When
    PressCommandKey(window, Key.L, PhysicalKey.L);

    // Then
    Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Equal(new[] { MapViewRequest.ResetLayout }, requests);
  }

  [AvaloniaFact]
  public void CtrlG_OnASelectedType_OpensItInTheEditor()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeMachineSettings settings = new FakeMachineSettings();
    settings.Editor = new CodeEditorDto("vscode", null);
    ScriptedCodeEditorLauncher launcher = new ScriptedCodeEditorLauncher();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, settings, launcher, new InlineBackgroundRunner()).Primary;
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

    ItemId ordersId = ItemId.Parse("orders");
    CodeOwnerRef api = CodeOwnerRef.ForBuildUnit(ordersId, ItemId.Parse("api"));
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(api));
    CodeSpotDto spot = new CodeSpotDto(Path.GetFullPath("/code/shop/src/Order.cs"), CodePath.Parse("src/Order.cs"), 12, null);
    CodeBoxRef orderRef = CodeBoxRef.ForNode(api, CodeKey.Parse("T:Shop.Order"));
    CodeBoxDto order = new CodeBoxDto(orderRef, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false, Spot: spot);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.ScriptCodeMap(apiScope, new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    viewModel.Map.Level.Selection.Replace(viewModel.Map.Level.Boxes[0]);
    CanvasOf(window).Focus();

    // When
    PressCommandKey(window, Key.G, PhysicalKey.G);

    // Then
    Assert.Equal(spot, Assert.Single(launcher.Opened).Spot);
  }

  [AvaloniaFact]
  public void AltLeft_GoesBack_AltRight_GoesForward()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    ItemId ordersId = ItemId.Parse("orders");
    viewModel.Map!.OpenSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    viewModel.Map.OpenComponent(ordersId);
    Dispatcher.UIThread.RunJobs();
    CanvasOf(window).Focus();

    // When
    window.KeyPress(Key.Left, RawInputModifiers.Alt, PhysicalKey.ArrowLeft, null);
    Dispatcher.UIThread.RunJobs();
    MapLevelViewModel afterBack = viewModel.Map.Level;
    window.KeyPress(Key.Right, RawInputModifiers.Alt, PhysicalKey.ArrowRight, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.IsType<SystemLevelViewModel>(afterBack);
    Assert.IsType<ComponentLevelViewModel>(viewModel.Map.Level);
  }

  [AvaloniaFact]
  public void Delete_WithThreeSelected_RemovesThemWithNoQuestion()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemWithComponent(window, viewModel, dialogs, "orders");
    viewModel.Map!.OpenSystem.AddComponent(ItemId.Parse("billing"), "billing", null);
    viewModel.Map.OpenSystem.AddComponent(ItemId.Parse("shipping"), "shipping", null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    ClickAt(window, canvas, canvas.LaidOutBoxes["orders"].Center);
    canvas.Level!.Selection.Replace(new[] { "orders", "billing", "shipping" }, Array.Empty<MapLineViewModel>());

    // When
    window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
    Assert.Empty(canvas.Level.Boxes);
  }

  private static void PressCommandKey(
    MainWindow window,
    Key key,
    PhysicalKey physicalKey,
    RawInputModifiers extraModifiers = RawInputModifiers.None)
  {
    KeyModifiers commandModifiers = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
    RawInputModifiers rawModifiers = (RawInputModifiers)commandModifiers | extraModifiers;
    window.KeyPress(key, rawModifiers, physicalKey, null);
    Dispatcher.UIThread.RunJobs();
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs, FakeSystemSessions sessions)
  {
    return TestWindows.NewPrimary(dialogs, sessions);
  }

  private static MainWindowViewModel NewMainWindowViewModel(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return TestWindows.NewPrimary(dialogs, sessions);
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

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }
}
