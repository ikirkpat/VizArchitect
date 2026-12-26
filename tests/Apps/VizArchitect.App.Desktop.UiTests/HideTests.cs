using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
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
  public void HidingAnOnionLayer_LeavesAGapAndHidingASubRegionFreesItsSpace()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders");
    MapCanvas canvas = CanvasOf(window);
    RegionLookDto partLook = new RegionLookDto(null, false, RegionBoxes.Color, new RegionArrangementDto(), 1, null);
    CodeBoxDto first = RegionBoxes.WithLook("first", partLook);
    CodeBoxDto second = RegionBoxes.WithLook("second", partLook with { SubRegionOrder = 2 });
    RegionLookDto dividedLook = new RegionLookDto(RegionShape.Rectangle, false, RegionBoxes.Color, new RegionArrangementDto(Width: 600, Height: 300), null, null);
    ShowRegions(
      viewModel,
      RegionBoxes.Circle("core"),
      RegionBoxes.WithLook("ring", RingAround("core")),
      RegionBoxes.WithLook("outer", RingAround("ring")),
      RegionBoxes.WithLook("divided", dividedLook, first, second));
    Rect coreBefore = canvas.LaidOutBoxes[RegionBoxes.KeyOf("core")];
    Rect outerBefore = canvas.LaidOutBoxes[RegionBoxes.KeyOf("outer")];
    Point firstSpot = canvas.LaidOutBoxes[RegionBoxes.KeyOf("first")].TopLeft;

    // When
    HideRegion(viewModel, "ring");
    HideRegion(viewModel, "first");

    // Then
    Assert.False(canvas.LaidOutBoxes.ContainsKey(RegionBoxes.KeyOf("ring")));
    Assert.Equal(coreBefore, canvas.LaidOutBoxes[RegionBoxes.KeyOf("core")]);
    Assert.Equal(outerBefore, canvas.LaidOutBoxes[RegionBoxes.KeyOf("outer")]);
    Assert.Equal(firstSpot, canvas.LaidOutBoxes[RegionBoxes.KeyOf("second")].TopLeft);
  }

  [AvaloniaFact]
  public void HidingAnOnionLayerInsideARegion_LeavesAGap()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders");
    MapCanvas canvas = CanvasOf(window);
    CodeBoxDto ring = RegionBoxes.WithLook("ring", RingAround("core"));
    ShowRegions(viewModel, RegionBoxes.Circle("around", RegionBoxes.Circle("core"), ring));
    Rect ringBefore = canvas.LaidOutBoxes[RegionBoxes.KeyOf("ring")];

    // When
    HideRegion(viewModel, "core");

    // Then
    Assert.False(canvas.LaidOutBoxes.ContainsKey(RegionBoxes.KeyOf("core")));
    Assert.Equal(ringBefore, canvas.LaidOutBoxes[RegionBoxes.KeyOf("ring")]);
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

  [AvaloniaFact]
  public void ShowHidden_WhileDiffsOnly_ListsBoxesDiffsOnlyHid()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders", "billing");
    OpenAPlanWithBillingOutsideTheDiffs(viewModel);
    viewModel.ToggleDiffsOnlyCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    bool isBillingHidden = !CanvasOf(window).LaidOutBoxes.ContainsKey("billing");
    ShowHiddenDialogViewModel dialogViewModel = new ShowHiddenDialogViewModel(viewModel.Map!.Level);
    ShowHiddenDialog dialog = new ShowHiddenDialog(dialogViewModel);
    dialog.Show(window);
    Dispatcher.UIThread.RunJobs();
    ListBox list = dialog.FindControl<ListBox>(ShowHiddenDialog.HiddenListName)!;
    HiddenBoxViewModel listed = Assert.Single(dialogViewModel.Matches);

    // When
    list.SelectedItem = listed;
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isBillingHidden);
    Assert.Equal("billing", listed.Key);
    Assert.True(CanvasOf(window).LaidOutBoxes.ContainsKey("billing"));
    Assert.True(viewModel.IsDiffsOnly);
  }

  [AvaloniaFact]
  public void ShowConnectedNodes_BringsBackAHiddenNeighbour()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel, "orders", "billing");
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
    CodeLineDto line = new CodeLineDto(orders, billing, "references code in", 1, null, IsRollUp: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { line }, Array.Empty<CodeCrumbDto>()));
    HideBox(viewModel, "billing");
    MapLevelViewModel level = viewModel.Map.Level;
    level.Selection.Replace(level.Boxes.Single(box => box.Key == "orders"));
    bool isBillingHidden = !CanvasOf(window).LaidOutBoxes.ContainsKey("billing");
    MapMenuItemViewModel showConnected = Assert.Single(level.BoxMenuItems, item => item.Header == MapText.ShowConnectedNodes);

    // When
    showConnected.Command.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isBillingHidden);
    Assert.True(CanvasOf(window).LaidOutBoxes.ContainsKey("billing"));
    Assert.Empty(level.HiddenBoxes);
  }

  [AvaloniaFact]
  public void ShowAllHidden_WhileShowRemovedOff_BringsBackRemovedBoxesAndChecksShowRemoved()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel);
    OpenAPlanRemovingEmailOnTheWorldLevel(viewModel);
    MapCanvas canvas = CanvasOf(window);
    MenuItem showRemoved = window.FindControl<MenuItem>(MainWindow.ShowRemovedMenuItemName)!;
    showRemoved.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    bool isEmailHidden = !canvas.LaidOutBoxes.ContainsKey("email");

    // When
    window.FindControl<MenuItem>(MainWindow.ShowAllHiddenMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isEmailHidden);
    Assert.True(canvas.LaidOutBoxes.ContainsKey("email"));
    Assert.True(showRemoved.IsChecked);
  }

  [AvaloniaFact]
  public void HideEverythingElse_FromATypesMenu_LeavesOnlyTheTypeAndTheBoxesHoldingIt()
  {
    // Given
    MainWindow window = ShowSystemLevel(out MainWindowViewModel viewModel);
    ShowShopCode(window, viewModel);
    MapCanvas canvas = CanvasOf(window);
    string orderKey = MapBoxViewModel.KeyOf(ShopNode("T:Shop.Order"));
    Point orderCenter = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[orderKey].Center), window)!.Value;

    // When
    window.MouseDown(orderCenter, MouseButton.Right);
    window.MouseUp(orderCenter, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
    MenuItem hideElse = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.HideEverythingElse));
    hideElse.Command!.Execute(hideElse.CommandParameter);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    string[] expected = { MapBoxViewModel.KeyOf(ShopNode("N:Shop")), orderKey };
    Assert.Equal(expected.Order(), canvas.LaidOutBoxes.Keys.Order());
  }

  private static readonly CodeOwnerRef ApiOwner = CodeOwnerRef.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));

  private static CodeBoxRef ShopNode(string key) => CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse(key));

  // Shows the Orders API build unit's level: the open Shop namespace holding the Order and Root
  // types, beside the Json package.
  private static void ShowShopCode(MainWindow window, MainWindowViewModel viewModel)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    ItemId ordersId = ItemId.Parse("orders");
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    CodeBoxDto order = CodeBox(ShopNode("T:Shop.Order"), "Order", "«class»", CodeNodeKind.Type);
    CodeBoxDto root = CodeBox(ShopNode("T:Shop.Root"), "Root", "«class»", CodeNodeKind.Type);
    CodeBoxDto shop = CodeBox(ShopNode("N:Shop"), "Shop", "«namespace»", CodeNodeKind.Namespace) with { IsExpanded = true, Children = new[] { order, root } };
    CodeBoxDto json = CodeBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage("json@1.0.0")), "Json", "«package»", null);
    CodeScopeRef apiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner));
    openSystem.ScriptCodeMap(apiScope, new CodeMapDto(new[] { shop, json }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", apiScope) }));
    viewModel.Map.OpenCode(apiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static CodeBoxDto CodeBox(CodeBoxRef box, string name, string kindLabel, CodeNodeKind? kind)
  {
    return new CodeBoxDto(box, name, kindLabel, kind, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  // Opens a plan that removes the Email external system, and shows the world level.
  private static void OpenAPlanRemovingEmailOnTheWorldLevel(MainWindowViewModel viewModel)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    PlanStatusDto removed = new PlanStatusDto(new[] { PlanStatus.Removed }, null);
    openSystem.StartWithExternalSystems(
      new ExternalSystemDto(ItemId.Parse("payments"), "Payments", null),
      new ExternalSystemDto(ItemId.Parse("email"), "Email", null, removed));
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    viewModel.Map.Navigator.Open(MapPlace.World, OpenWay.InPlace);
    Dispatcher.UIThread.RunJobs();
  }

  // Opens a plan under which Core gives the System level's boxes with billing marked outside the
  // plan's diffs.
  private static void OpenAPlanWithBillingOutsideTheDiffs(MainWindowViewModel viewModel)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("orders")));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(ItemId.Parse("billing")));
    CodeBoxDto ordersBox = new CodeBoxDto(orders, "orders", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    CodeBoxDto billingBox = new CodeBoxDto(billing, "billing", "«component»", null, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(new[] { ordersBox, billingBox }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>()));
    openSystem.OutsideDiffs.Add(billing);
    ItemId planId = ItemId.Parse("add-payments");
    openSystem.StartWithPlans(new PlanDto(planId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(planId), null));
    openSystem.OpenPlan(FakePlans.InPlansFolder(planId));
    Dispatcher.UIThread.RunJobs();
  }

  private static RegionLookDto RingAround(string middleId)
  {
    return new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(), null, ItemId.Parse(middleId));
  }

  private static void ShowRegions(MainWindowViewModel viewModel, params CodeBoxDto[] boxes)
  {
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), RegionBoxes.Map(boxes));
    viewModel.Map.Level.Refresh();
    Dispatcher.UIThread.RunJobs();
  }

  private static void HideRegion(MainWindowViewModel viewModel, string id)
  {
    MapLevelViewModel level = viewModel.Map!.Level;
    level.Selection.Replace(level.AllBoxes.Single(box => box.Key == RegionBoxes.KeyOf(id)));
    level.HideCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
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
    foreach (string componentId in componentIds)
    {
      openSystem.AddComponent(ItemId.Parse(componentId), componentId, null);
    }

    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }
}
