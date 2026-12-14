using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeMoveTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly string OrderKey = MapBoxViewModel.KeyOf(Order);
  private static readonly CodeBoxRef Billing = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Billing"));
  private static readonly string BillingKey = MapBoxViewModel.KeyOf(Billing);
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Cart"));
  private static readonly string CartKey = MapBoxViewModel.KeyOf(Cart);

  private readonly InlineBackgroundRunner runner = new InlineBackgroundRunner();

  [AvaloniaFact]
  public void RightClickACodeBoxUnderAPlan_ShowsCut()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, isPlanOpen: true);

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes[OrderKey].Center);

    // Then
    MenuItem cut = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Cut));
    Assert.True(cut.Command!.CanExecute(cut.CommandParameter));
  }

  [AvaloniaFact]
  public void CtrlX_DrawsTheBoxFadedWithADashedOutline()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == OrderKey));
    canvas.Focus();

    // When
    window.KeyPress(Key.X, RawInputModifiers.Control, PhysicalKey.X, "x");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(Order, viewModel.Map.Cut?.Node);
    Assert.Equal(MapCanvas.CutBoxOpacity, canvas.OpacityOf(OrderKey));
    Assert.Same(DashStyle.Dash, canvas.BorderDashesOf(OrderKey));
  }

  [AvaloniaFact]
  public void WithNoPlanOpen_CutIsGrayedOut()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, isPlanOpen: false);

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes[OrderKey].Center);

    // Then
    MenuItem cut = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Cut));
    Assert.False(cut.Command!.CanExecute(cut.CommandParameter));
  }

  [AvaloniaFact]
  public void Esc_ClearsTheCut()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    viewModel.Map!.CutCode(Order, "Order");
    canvas.Focus();

    // When
    window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Null(viewModel.Map.Cut);
    Assert.Equal(1, canvas.OpacityOf(OrderKey));
    Assert.Null(canvas.BorderDashesOf(OrderKey));
  }

  [AvaloniaFact]
  public void PasteFromTheBoxMenu_MovesTheCutItem()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptMoveTargets(new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?> { [Billing] = null }));
    viewModel.Map.CutCode(Order, "Order");

    // When
    RightClickAt(window, canvas, canvas.LaidOutBoxes[BillingKey].Center);
    MenuItem paste = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.Paste));
    paste.Command!.Execute(paste.CommandParameter);
    FinishMoving();

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, Billing, false }, write.Arguments);
    Assert.Null(viewModel.Map.Cut);
  }

  [AvaloniaFact]
  public void CtrlV_WithNothingSelected_PastesIntoTheLevelsScope()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Map.CutCode(Order, "Order");
    viewModel.Map.Level.Selection.Clear();
    canvas.Focus();

    // When
    window.KeyPress(Key.V, RawInputModifiers.Control, PhysicalKey.V, "v");
    FinishMoving();

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, CodeBoxRef.ForOwner(Api), false }, write.Arguments);
  }

  [AvaloniaFact]
  public void CtrlV_WhereRefused_ShowsAnErrorWindow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    string reason = "There's already a class named \"Order\" there.";
    openSystem.ScriptMoveTargets(new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?> { [Billing] = reason }));
    viewModel.Map.CutCode(Order, "Order");
    viewModel.Map.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == BillingKey));
    canvas.Focus();

    // When
    window.KeyPress(Key.V, RawInputModifiers.Control, PhysicalKey.V, "v");
    FinishMoving();

    // Then
    Assert.Equal(new[] { reason }, dialogs.ErrorsShown);
    Assert.Empty(openSystem.PlanWrites);
  }

  [AvaloniaFact]
  public void Paste_ThatLeavesALinkUnused_AsksTheQuestion()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true, dialogs);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    LinkEndRef web = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("web"));
    LinkEndRef api = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
    IntegrationRef link = new IntegrationRef(web, ItemId.Parse("source-reference"), api, ItemId.Parse("source-code"), ItemId.Parse("package-reference"));
    CodeMoveLinkDto unused = new CodeMoveLinkDto(new IntegrationDto(link, "package reference", false), "Web", "Orders API");
    openSystem.ScriptMoveCheck(Billing, new CodeMoveCheckDto(null, "Orders API", Array.Empty<CodeMoveLinkDto>(), new[] { unused }));
    openSystem.ScriptMoveTargets(new CodeMoveTargetsDto(new Dictionary<CodeBoxRef, string?> { [Billing] = null }));
    viewModel.Map.CutCode(Order, "Order");
    viewModel.Map.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == BillingKey));
    dialogs.AnswerConfirm(true);
    canvas.Focus();

    // When
    window.KeyPress(Key.V, RawInputModifiers.Control, PhysicalKey.V, "v");
    FinishMoving();

    // Then
    string question = string.Format(System.Globalization.CultureInfo.CurrentCulture, DialogText.RemoveUnusedReferenceQuestionFormat, "Web", "Orders API");
    Assert.Equal(new[] { question }, dialogs.ConfirmQuestionsAsked);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(new object?[] { Order, Billing, true }, write.Arguments);
  }

  [AvaloniaFact]
  public void CtrlX_InTheDetailsNameBox_LeavesTheBoxUncut()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Boxes.Single(box => box.Key == OrderKey));
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    TextBox nameBox = window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == PlanItemDetailsPanel.NameBoxName);
    nameBox.Focus();
    nameBox.SelectAll();

    // When
    window.KeyPress(Key.X, RawInputModifiers.Control, PhysicalKey.X, "x");
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Null(viewModel.Map.Cut);
  }

  [AvaloniaFact]
  public void DragAClassOntoANamespace_UnderAPlan_MovesItThere()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;

    // When
    DragFrom(window, canvas, canvas.LaidOutBoxes[OrderKey].Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.MoveCodeNode), write.Method);
    Assert.Equal(new object?[] { Order, Billing, false }, write.Arguments);
  }

  [AvaloniaFact]
  public void DragAClassOntoAnotherClass_UnderAPlan_DrawsItInsideThatClass()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxDto cartInside = new CodeBoxDto(Cart, "Cart", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto orderHolding = new CodeBoxDto(Order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, true, false, new[] { cartInside }, null, null, false);
    CodeBoxDto billing = new CodeBoxDto(Billing, "Billing", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeMapDto afterMove = new CodeMapDto(new[] { orderHolding, billing }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
    CodeBoxDto order = new CodeBoxDto(Order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto cart = new CodeBoxDto(Cart, "Cart", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeMapDto beforeMove = new CodeMapDto(new[] { order, cart, billing }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
    CodeBoxDto orderClosed = orderHolding with { IsExpanded = false, Children = Array.Empty<CodeBoxDto>() };
    CodeMapDto afterMoveClosed = afterMove with { Boxes = new[] { orderClosed, billing } };
    openSystem.AnswerCodeMap(request => openSystem.PlanWrites.Count == 0 ? beforeMove : request.Expanded.Contains(Order) ? afterMove : afterMoveClosed);

    // When
    DragFrom(window, canvas, canvas.LaidOutBoxes[CartKey].Center, canvas.LaidOutBoxes[OrderKey].Center);

    // Then
    Rect orderSpot = canvas.LaidOutBoxes[OrderKey];
    Rect cartSpot = canvas.LaidOutBoxes[CartKey];
    Assert.True(orderSpot.Contains(cartSpot), $"Cart {cartSpot} isn't inside Order {orderSpot}.");
  }

  [AvaloniaFact]
  public void DragSeveralSelectedClassesOntoANamespace_UnderAPlan_MovesEachThere()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: true);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    viewModel.Map.Level.Selection.Replace(new[] { OrderKey, CartKey }, Array.Empty<MapLineViewModel>());

    // When
    DragFrom(window, canvas, canvas.LaidOutBoxes[OrderKey].Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    IEnumerable<object?[]> moves = openSystem.PlanWrites.Select(write => write.Arguments.ToArray());
    Assert.Equal(new[] { new object?[] { Order, Billing, false }, new object?[] { Cart, Billing, false } }, moves);
  }

  [AvaloniaFact]
  public void DragAClassOntoANamespace_WithNoPlanOpen_OnlyMovesTheBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, isPlanOpen: false);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    Rect orderBefore = canvas.LaidOutBoxes[OrderKey];

    // When
    DragFrom(window, canvas, orderBefore.Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    Assert.Empty(openSystem.PlanWrites);
    Assert.NotEqual(orderBefore, canvas.LaidOutBoxes[OrderKey]);
  }

  [AvaloniaFact]
  public void DraggingAClassOverANamespace_UnderAPlan_OutlinesTheNamespaceInBlue()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, isPlanOpen: true);

    // When
    DragOverWithoutLettingGo(window, canvas, canvas.LaidOutBoxes[OrderKey].Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    Assert.Equal(BoxLook.DropTarget, canvas.LookOf(BillingKey));
  }

  [AvaloniaFact]
  public void DroppingAClassOnANamespace_UnderAPlan_ClearsTheBlueOutline()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, isPlanOpen: true);

    // When
    DragFrom(window, canvas, canvas.LaidOutBoxes[OrderKey].Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    Assert.NotEqual(BoxLook.DropTarget, canvas.LookOf(BillingKey));
  }

  [AvaloniaFact]
  public void DraggingAClassOverANamespace_WithNoPlanOpen_LeavesItsOutlineAsIs()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, isPlanOpen: false);

    // When
    DragOverWithoutLettingGo(window, canvas, canvas.LaidOutBoxes[OrderKey].Center, canvas.LaidOutBoxes[BillingKey].Center);

    // Then
    Assert.Equal(BoxLook.Normal, canvas.LookOf(BillingKey));
  }

  private static void DragOverWithoutLettingGo(MainWindow window, MapCanvas canvas, Point mapStart, Point mapEnd)
  {
    Point start = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapStart), window)!.Value;
    Point end = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapEnd), window)!.Value;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + ((end - start) / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    Dispatcher.UIThread.RunJobs();
  }

  private void DragFrom(MainWindow window, MapCanvas canvas, Point mapStart, Point mapEnd)
  {
    Point start = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapStart), window)!.Value;
    Point end = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapEnd), window)!.Value;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + ((end - start) / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    FinishMoving();
    window.UpdateLayout();
  }

  // A move waits a frame for the loading bar to show; the test's runner ends that wait.
  private void FinishMoving()
  {
    Dispatcher.UIThread.RunJobs();
    runner.EndDelays();
    Dispatcher.UIThread.RunJobs();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private MapCanvas ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, bool isPlanOpen, ScriptedDialogService? dialogService = null)
  {
    ScriptedDialogService dialogs = dialogService ?? new ScriptedDialogService();
    viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), runner).Primary;
    window = new MainWindow(viewModel);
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
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    CodeBoxDto order = new CodeBoxDto(Order, "Order", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto cart = new CodeBoxDto(Cart, "Cart", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billing = new CodeBoxDto(Billing, "Billing", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.AnswerCodeMap(request => new CodeMapDto(new[] { order, cart, billing }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) }));
    if (isPlanOpen)
    {
      openSystem.StartPlan(ItemId.Parse("move-code"), "Move code", null, Array.Empty<string>());
    }

    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
