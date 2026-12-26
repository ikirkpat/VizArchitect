using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class PlanPaletteTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeBoxRef Cart = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Cart"));

  [AvaloniaFact]
  public async Task DragClassOntoBuildUnitLevel_FillDetails_Apply_ShowsAGreenClass()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    Settle(window, () => viewModel.Map!.OpenCode(ApiScope));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    PalettePanel palette = mapView.FindControl<PalettePanel>(SystemMapView.PaletteName)!;
    PlanItemDetailsPanel details = mapView.FindControl<PlanItemDetailsPanel>(SystemMapView.DetailsName)!;
    PaletteItemViewModel classItem = viewModel.Map!.Palette.Items.Single(item => item.Label == "«class»");

    // When
    Settle(window, () => canvas.DropPaletteItem(classItem, new Point(200, 150)));
    bool isDetailsShownForTheDraft = details.IsVisible;
    details.FindControl<TextBox>(PlanItemDetailsPanel.NameBoxName)!.Text = "Cart";
    Button apply = details.FindControl<Button>(PlanItemDetailsPanel.ApplyButtonName)!;
    Settle(window, () => apply.Command!.Execute(null));

    // Then
    Assert.True(palette.IsVisible);
    Assert.True(isDetailsShownForTheDraft);
    Assert.False(details.IsVisible);
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddCodeNode), write.Method);
    Assert.Equal("Cart", write.Arguments[4]);
    Assert.Same(PlanBrushes.NewFill, canvas.FillOf(MapBoxViewModel.KeyOf(Cart)));
  }

  [AvaloniaFact]
  public async Task ChangeOnAClassLevel_ThenBackToTheComponent_ShowsTheChange()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));
    Settle(window, () => viewModel.Map!.OpenComponent(OrdersId));
    Settle(window, () => viewModel.Map!.OpenCode(ApiScope));
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    PlanItemDetailsPanel details = mapView.FindControl<PlanItemDetailsPanel>(SystemMapView.DetailsName)!;
    PaletteItemViewModel classItem = viewModel.Map!.Palette.Items.Single(item => item.Label == "«class»");
    Settle(window, () => canvas.DropPaletteItem(classItem, new Point(200, 150)));
    details.FindControl<TextBox>(PlanItemDetailsPanel.NameBoxName)!.Text = "Cart";
    Settle(window, () => details.FindControl<Button>(PlanItemDetailsPanel.ApplyButtonName)!.Command!.Execute(null));

    // When
    ItemsControl breadcrumbs = mapView.FindControl<ItemsControl>(SystemMapView.BreadcrumbsName)!;
    Button componentCrumb = breadcrumbs.GetVisualDescendants().OfType<Button>().ToList()[2];
    Settle(window, () => componentCrumb.Command!.Execute(componentCrumb.CommandParameter));

    // Then
    Assert.IsType<ComponentLevelViewModel>(canvas.Level);
    Assert.Same(PlanBrushes.NewFill, canvas.FillOf(MapBoxViewModel.KeyOf(Cart)));
  }

  [AvaloniaFact]
  public async Task ManyPaletteItems_InANarrowWindow_WrapOntoMoreRowsInsideThePalette()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    string[] labels = { "«class»", "«interface»", "«record»", "«struct»", "«enum»", "«delegate»", "«method»", "«property»", "«field»", "«event»" };
    openSystem.PlanningHelp = new PlanningHelpDto(new[]
    {
      new PlanningKindDto(CodeNodeKind.Type, labels, Array.Empty<PlanningDetailDto>()),
    });
    MainWindow window = await OpenShop(viewModel);
    window.Width = 400;
    openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId));

    // When
    Settle(window, () => viewModel.Map!.OpenCode(ApiScope));

    // Then
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PalettePanel palette = mapView.FindControl<PalettePanel>(SystemMapView.PaletteName)!;
    List<Border> items = palette.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains(PalettePanel.PaletteItemClass)).ToList();
    int regionEntry = 1;
    Assert.Equal(labels.Length + regionEntry, items.Count);
    double paletteRight = palette.Bounds.Width;
    List<Rect> itemBounds = items.Select(item => new Rect(item.TranslatePoint(new Point(0, 0), palette)!.Value, item.Bounds.Size)).ToList();
    Assert.True(itemBounds.Select(bounds => bounds.Y).Distinct().Count() > 1, "The items are all on one row.");
    Assert.All(itemBounds, bounds => Assert.True(bounds.Right <= paletteRight, $"An item ends at {bounds.Right}, past the palette's edge at {paletteRight}."));
  }

  [AvaloniaFact]
  public async Task DraggingRegionFromThePalette_AddsItInThePlan()
  {
    // Given
    (MainWindowViewModel viewModel, FakeOpenSystem openSystem) = NewShopWithApi();
    MainWindow window = await OpenShop(viewModel);
    Settle(window, () => openSystem.OpenPlan(FakePlans.InPlansFolder(PlanId)));
    RegionLookDto ring = new RegionLookDto(RegionShape.Circle, true, RegionBoxes.Color, new RegionArrangementDto(X: 200, Y: 200, Width: 240, Height: 240), null, null);
    openSystem.AnswerCodeMap(request => RegionBoxes.Map(RegionBoxes.WithLook("ring", ring)));
    Settle(window, () => viewModel.Map!.Level.Refresh());
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    PlanItemDetailsPanel details = mapView.FindControl<PlanItemDetailsPanel>(SystemMapView.DetailsName)!;
    PaletteItemViewModel regionItem = viewModel.Map!.Palette.Items.Single(item => item.Label == MapText.PaletteRegion);
    Point ringMiddle = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[RegionBoxes.KeyOf("ring")].Center);

    // When
    Settle(window, () => canvas.DropPaletteItem(regionItem, ringMiddle));
    details.FindControl<TextBox>("IdBox")!.Text = "core";
    details.FindControl<TextBox>(PlanItemDetailsPanel.NameBoxName)!.Text = "Core";
    ComboBox shapes = details.GetVisualDescendants().OfType<ComboBox>().Single(box => box.Name == "ShapeBox");
    shapes.SelectedIndex = 1;
    CheckBox hollow = details.GetVisualDescendants().OfType<CheckBox>().Single(box => box.Name == "HollowBox");
    hollow.IsChecked = true;
    bool isColorShown = details.GetVisualDescendants().OfType<RegionColorField>().Any();
    Settle(window, () => details.FindControl<Button>(PlanItemDetailsPanel.ApplyButtonName)!.Command!.Execute(null));

    // Then
    RegionDto core = Assert.Single(openSystem.Current.Regions);
    Assert.Equal(("Core", RegionShape.Circle, true), (core.Name, core.Shape, core.IsHollow));
    Assert.Equal(ItemId.Parse("ring"), core.SurroundedById);
    Assert.True(isColorShown);
    Assert.False(details.IsVisible);
  }

  private static (MainWindowViewModel ViewModel, FakeOpenSystem OpenSystem) NewShopWithApi()
  {
    string folderPath = Path.GetFullPath("/systems/shop");
    FakeOpenSystem openSystem = new FakeOpenSystem(FakeOpenSystem.NewSystem().Current, folderPath, false);
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null, null);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    openSystem.PlanningHelp = new PlanningHelpDto(new[]
    {
      new PlanningKindDto(CodeNodeKind.Type, new[] { "«class»" }, Array.Empty<PlanningDetailDto>()),
    });

    // Like Core, the class shows, as new, once the plan adds it.
    openSystem.AnswerCodeMap(request => MapOf(openSystem.PlanWrites.Any(write => write.Method == nameof(IOpenSystem.AddCodeNode))));

    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath + "/shop.vas", openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemOrPlanFileToOpen(folderPath + "/shop.vas");
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, sessions);
    return (viewModel, openSystem);
  }

  private static CodeMapDto MapOf(bool hasCart)
  {
    CodeCrumbDto[] path = { new CodeCrumbDto("Orders API", ApiScope) };
    if (!hasCart)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), path);
    }

    PlanStatusDto isNew = new PlanStatusDto(new[] { PlanStatus.New }, null);
    CodeBoxDto cart = new CodeBoxDto(Cart, "Cart", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false, PlanStatus: isNew);
    return new CodeMapDto(new[] { cart }, Array.Empty<CodeLineDto>(), path);
  }

  private static async Task<MainWindow> OpenShop(MainWindowViewModel viewModel)
  {
    MainWindow window = new MainWindow(viewModel);
    window.Show();

    IAsyncRelayCommand openSystem = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenMenuItemName)!.Command!;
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
