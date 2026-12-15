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

public class ExpandDiffsTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Shop = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Shop"));
  private static readonly CodeBoxRef Order = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Order"));
  private static readonly CodeBoxRef Save = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Order.Save"));
  private static readonly CodeBoxRef Root = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Root"));
  private static readonly CodeBoxRef Run = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Root.Run"));
  private static readonly CodeBoxRef Invoice = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Invoice"));
  private static readonly CodeBoxRef Send = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Invoice.Send"));
  private static readonly PlanStatusDto Modified = new PlanStatusDto(new[] { PlanStatus.Modified }, null);

  [AvaloniaFact]
  public void ViewDiffsExpandDiffs_OnACodeLevelUnderAPlan_OpensTheChangedBoxes()
  {
    // Given
    MainWindow window = ShowWindowWithAPlan(out MainWindowViewModel viewModel);
    ShowApiLevel(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    MenuItem expandDiffs = window.FindControl<MenuItem>(MainWindow.ExpandDiffsMenuItemName)!;

    // When
    expandDiffs.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Rect order = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Order)];
    Rect save = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Save)];
    Assert.True(order.Contains(save));
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Run)));
  }

  [AvaloniaFact]
  public void ExpandDiffsFromHere_OnAMember_OpensOnlyTheChangedBoxesLinkedToIt()
  {
    // Given
    MainWindow window = ShowWindowWithAPlan(out MainWindowViewModel viewModel);
    ShowApiLevel(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    MapLevelViewModel level = viewModel.Map!.Level;
    level.ExpandCommand.Execute(level.Boxes.Single(box => box.Node == Shop));
    Dispatcher.UIThread.RunJobs();
    level.ExpandCommand.Execute(level.AllBoxes.Single(box => box.Node == Root));
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // When
    RightClick(window, canvas, MapBoxViewModel.KeyOf(Run));
    MenuItem fromHere = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.ExpandDiffsFromHere));
    fromHere.Command!.Execute(fromHere.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Send)));
  }

  [AvaloniaFact]
  public void HideEverythingElse_ThenExpandDiffsFromHere_OpensOnlyTheChangedBoxesInTheSelection()
  {
    // Given
    MainWindow window = ShowWindowWithAPlan(out MainWindowViewModel viewModel);
    ShowApiLevel(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    MapLevelViewModel level = viewModel.Map!.Level;
    level.ExpandCommand.Execute(level.Boxes.Single(box => box.Node == Shop));
    Dispatcher.UIThread.RunJobs();
    level.ExpandCommand.Execute(level.AllBoxes.Single(box => box.Node == Root));
    Dispatcher.UIThread.RunJobs();
    level.Selection.Replace(new[] { MapBoxViewModel.KeyOf(Run), MapBoxViewModel.KeyOf(Order) }, Array.Empty<MapLineViewModel>());
    level.HideEverythingElseCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Invoice)));
    Assert.Contains(level.HiddenBoxes, box => box.Key == MapBoxViewModel.KeyOf(Invoice));
  }

  [AvaloniaFact]
  public void HideEverythingElse_OnAMember_ThenExpandDiffsFromHere_BringsBackTheChangedBoxesOnItsCallStack()
  {
    // Given
    MainWindow window = ShowWindowWithAPlan(out MainWindowViewModel viewModel);
    ShowApiLevel(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    MapLevelViewModel level = viewModel.Map!.Level;
    level.ExpandCommand.Execute(level.Boxes.Single(box => box.Node == Shop));
    Dispatcher.UIThread.RunJobs();
    level.ExpandCommand.Execute(level.AllBoxes.Single(box => box.Node == Root));
    Dispatcher.UIThread.RunJobs();
    level.Selection.Replace(new[] { MapBoxViewModel.KeyOf(Run) }, Array.Empty<MapLineViewModel>());
    level.HideEverythingElseCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // When
    level.ExpandDiffsFromHereCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Order)));
    Assert.True(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Save)));
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Invoice)));
    Assert.Contains(level.HiddenBoxes, box => box.Key == MapBoxViewModel.KeyOf(Invoice));
  }

  [AvaloniaFact]
  public void ExpandDiffsMenuItem_OnTheSystemLevel_IsGreyedOut()
  {
    // Given
    MainWindow window = ShowWindowWithAPlan(out _);

    // When
    MenuItem expandDiffs = window.FindControl<MenuItem>(MainWindow.ExpandDiffsMenuItemName)!;

    // Then
    Assert.False(expandDiffs.Command!.CanExecute(null));
  }

  // A new Shop system with an Orders component holding the Orders API build unit, under an open
  // plan, on the System level.
  private static MainWindow ShowWindowWithAPlan(out MainWindowViewModel viewModel)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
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

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AnswerCodeMap(MapFor);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static void ShowApiLevel(MainWindow window, MainWindowViewModel viewModel)
  {
    viewModel.Map!.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void RightClick(MainWindow window, MapCanvas canvas, string key)
  {
    Point center = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[key].Center);
    Point windowPoint = canvas.TranslatePoint(center, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  // The Api level holds the Shop namespace, with the Order and Invoice types (whose Save() and
  // Send() the plan changes) and the unchanged Root type, whose Run() calls Save(). Each opens once
  // it's expanded. Asked to open every diff, Core opens Shop, Order and Invoice; asked to open the
  // diffs from Run(), only Order, the one holding what Run() reaches; from Order as well, Invoice
  // too, as Order's Save() calls Send().
  private static CodeMapDto MapFor(CodeMapRequest request)
  {
    IReadOnlyList<CodeBoxRef> opened = OpenedFor(request.OpenDiffs);
    CodeBoxDto save = Member(Save, "Save()", Modified);
    CodeBoxDto send = Member(Send, "Send()", Modified);
    CodeBoxDto run = Member(Run, "Run()", null);
    CodeBoxDto order = Holder(Order, "Order", "«class»", CodeNodeKind.Type, Modified, IsOpen(request, opened, Order), save);
    CodeBoxDto invoice = Holder(Invoice, "Invoice", "«class»", CodeNodeKind.Type, Modified, IsOpen(request, opened, Invoice), send);
    CodeBoxDto root = Holder(Root, "Root", "«class»", CodeNodeKind.Type, null, IsOpen(request, opened, Root), run);
    CodeBoxDto shop = Holder(Shop, "Shop", "«namespace»", CodeNodeKind.Namespace, Modified, IsOpen(request, opened, Shop), order, invoice, root);
    CodeBoxRef[]? openedDiffs = request.OpenDiffs is null ? null : opened.ToArray();
    IReadOnlyList<CodeBoxRef>? callStack = CallStackFor(request.OpenDiffs);
    return new CodeMapDto(new[] { shop }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) }, openedDiffs, callStack);
  }

  // From Run, the call stack runs through Root and Shop to Save in Order; Invoice is off it.
  private static IReadOnlyList<CodeBoxRef>? CallStackFor(DiffOpeningRequest? openDiffs)
  {
    if (openDiffs is null)
    {
      return null;
    }

    if (openDiffs.StartingBoxes.Contains(Run))
    {
      return new[] { Shop, Root, Run, Order, Save };
    }

    return Array.Empty<CodeBoxRef>();
  }

  private static IReadOnlyList<CodeBoxRef> OpenedFor(DiffOpeningRequest? openDiffs)
  {
    if (openDiffs is null)
    {
      return Array.Empty<CodeBoxRef>();
    }

    if (openDiffs.StartingBoxes.Contains(Order))
    {
      return new[] { Order, Invoice };
    }

    if (openDiffs.StartingBoxes.Contains(Run))
    {
      return new[] { Order };
    }

    return new[] { Shop, Order, Invoice };
  }

  private static bool IsOpen(CodeMapRequest request, IReadOnlyList<CodeBoxRef> opened, CodeBoxRef box) => opened.Contains(box) || request.Expanded.Contains(box);

  private static CodeBoxDto Holder(CodeBoxRef box, string name, string kindLabel, CodeNodeKind kind, PlanStatusDto? status, bool isOpen, params CodeBoxDto[] children)
  {
    IReadOnlyList<CodeBoxDto> shown = isOpen ? children : Array.Empty<CodeBoxDto>();
    return new CodeBoxDto(box, name, kindLabel, kind, CodeOwnership.Viewed, true, isOpen, false, shown, null, null, false, PlanStatus: status);
  }

  private static CodeBoxDto Member(CodeBoxRef box, string name, PlanStatusDto? status)
  {
    return new CodeBoxDto(box, name, "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: status);
  }
}
