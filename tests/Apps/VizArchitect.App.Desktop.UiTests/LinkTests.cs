using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class LinkTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");

  [AvaloniaFact]
  public void ComponentLevel_WithALink_DrawsALineFromSourceToTargetThatFollowsADraggedBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    DrawnLine before = Assert.Single(canvas.DrawnLines);

    // When
    Rect domainBefore = canvas.LaidOutBoxes["domain"];
    DragFrom(window, canvas, canvas.Viewport.ToScreenPoint(domainBefore.Center), new Vector(0, 120));

    // Then
    Assert.Equal("web", before.Line.SourceKey);
    Assert.Equal("domain", before.Line.TargetKey);
    Assert.Equal("package reference", before.Line.Label);
    DrawnLine after = Assert.Single(canvas.DrawnLines);
    Rect domainAfter = canvas.LaidOutBoxes["domain"].Inflate(0.5);
    Assert.NotEqual(before.Ends.End, after.Ends.End);
    Assert.True(domainAfter.Contains(after.Ends.End), $"{after.Ends.End} isn't on {domainAfter}");
  }

  [AvaloniaFact]
  public void ClickABox_HighlightsTheLinesToAndFromIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    IntegrationDto[] links = { PackageLink("web", "domain"), PackageLink("domain", "data"), PackageLink("web", "data") };
    StartSystemInOrders(window, viewModel, dialogs, links, "web", "domain", "data");
    MapCanvas canvas = CanvasOf(window);
    Point domainCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center);

    // When
    PressAt(window, canvas, domainCenter);
    ReleaseAt(window, canvas, domainCenter);

    // Then
    Dictionary<string, LineLook> looks = canvas.DrawnLines.ToDictionary(
      drawn => drawn.Line.SourceKey + ">" + drawn.Line.TargetKey,
      drawn => canvas.LineLookOf(drawn.Line));
    Assert.Equal(LineLook.Connected, looks["web>domain"]);
    Assert.Equal(LineLook.Connected, looks["domain>data"]);
    Assert.Equal(LineLook.Normal, looks["web>data"]);
  }

  [AvaloniaFact]
  public void HoverBuildUnit_ShowsTwoIconsWithNames_PressingOneSelectsItAndStartsAnArrow()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain");
    MapCanvas canvas = CanvasOf(window);

    // When
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["web"].Center));
    IReadOnlyList<ShownIcon> icons = canvas.ShownIcons;
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(icons[1].Spot.Center));
    object? tooltip = ToolTip.GetTip(canvas);
    PressAt(window, canvas, canvas.Viewport.ToScreenPoint(icons[0].Spot.Center));
    Point pointer = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center) + new Vector(0, 200);
    MoveTo(window, canvas, pointer, RawInputModifiers.LeftMouseButton);

    // Then
    Assert.Equal(new[] { "package manager", "source reference" }, icons.Select(icon => icon.Point.Name));
    Assert.Equal("source reference", tooltip);
    Assert.Equal("web", canvas.Level!.Selection.SingleBox?.Key);
    Assert.True(canvas.IsLinking);
    Assert.Equal(canvas.Viewport.ToMapPoint(pointer), canvas.ArrowEnd);
  }

  [AvaloniaFact]
  public void HoverIcons_StayWhileThePointerCrossesTheGapToThem_EvenOverANeighbouringBox()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain", "data");
    MapCanvas canvas = CanvasOf(window);
    string leftmost = canvas.LaidOutBoxes.OrderBy(box => box.Value.X).First().Key;
    Rect box = canvas.LaidOutBoxes[leftmost];
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(box.Center));
    IReadOnlyList<ShownIcon> icons = canvas.ShownIcons;
    Point inTheGap = new Point((box.Right + icons[0].Spot.Left) / 2, icons[0].Spot.Center.Y);

    // When
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(inTheGap));
    IReadOnlyList<ShownIcon> iconsInTheGap = canvas.ShownIcons;
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(icons[1].Spot.Center));

    // Then
    Assert.Equal(icons, iconsInTheGap);
    Assert.Equal(icons, canvas.ShownIcons);
    Assert.Equal("source reference", ToolTip.GetTip(canvas));
  }

  [AvaloniaFact]
  public void WhileLinking_ValidBuildUnitShowsTargetLook_RefusedOneShowsNotAllowedWithReason()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    FakeOpenSystem openSystem = StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain", "data");
    openSystem.RefuseAsTarget(ItemId.Parse("data"), "This would make a loop.");
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, "web");

    // When
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center), RawInputModifiers.LeftMouseButton);
    BoxLook domainLook = canvas.LookOf("domain");
    BoxLook dataLookBefore = canvas.LookOf("data");
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["data"].Center), RawInputModifiers.LeftMouseButton);

    // Then
    Assert.Equal(BoxLook.Target, domainLook);
    Assert.Equal(BoxLook.Normal, dataLookBefore);
    Assert.Equal(BoxLook.NotAllowed, canvas.LookOf("data"));
    Assert.Equal(BoxLook.Normal, canvas.LookOf("domain"));
    Assert.Equal("This would make a loop.", canvas.ShownReason);
    Assert.Equal(BoxLook.Selected, canvas.LookOf("web"));
  }

  [AvaloniaFact]
  public void DragFromIconToAnotherBuildUnit_DrawsTheLinkAndMarksUnsavedWork()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    FakeOpenSystem openSystem = StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain");
    viewModel.Map!.OpenSystem.Save("/systems/shop").GetAwaiter().GetResult();
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, "web");
    Point domain = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center);

    // When
    MoveTo(window, canvas, domain, RawInputModifiers.LeftMouseButton);
    ReleaseAt(window, canvas, domain);

    // Then
    DrawnLine line = Assert.Single(canvas.DrawnLines);
    Assert.Equal("web", line.Line.SourceKey);
    Assert.Equal("domain", line.Line.TargetKey);
    Assert.True(openSystem.HasUnsavedChanges);
    Assert.StartsWith("* ", window.Title);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public void ClickIconThenClickAnotherBuildUnit_DrawsTheLink()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    ShownIcon icon = StartLinkingFrom(window, canvas, "web");
    ReleaseAt(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    Point domain = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center);

    // When
    MoveTo(window, canvas, domain);
    bool isLinkingBeforeClick = canvas.IsLinking;
    PressAt(window, canvas, domain);
    ReleaseAt(window, canvas, domain);

    // Then
    Assert.True(isLinkingBeforeClick);
    DrawnLine line = Assert.Single(canvas.DrawnLines);
    Assert.Equal("domain", line.Line.TargetKey);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public void DragFromIconToEmptySpace_AddBuildUnitOk_AddsTheBoxThereAndLinksIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web");
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, "web");
    Point emptySpace = new Point(canvas.Bounds.Width - 60, canvas.Bounds.Height - 60);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      BuildUnitDialogViewModel dialog = (BuildUnitDialogViewModel)dialogViewModel;
      dialog.IdText = "data";
      dialog.Name = "Data";
      return dialog.Confirm();
    });

    // When
    MoveTo(window, canvas, emptySpace, RawInputModifiers.LeftMouseButton);
    ReleaseAt(window, canvas, emptySpace);
    window.UpdateLayout();

    // Then
    Rect data = canvas.LaidOutBoxes["data"];
    Assert.Equal(canvas.Viewport.ToMapPoint(emptySpace), data.TopLeft);
    DrawnLine line = Assert.Single(canvas.DrawnLines);
    Assert.Equal("data", line.Line.TargetKey);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public void DragFromIconToEmptySpace_AddBuildUnitCancel_AddsNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web");
    MapCanvas canvas = CanvasOf(window);
    StartLinkingFrom(window, canvas, "web");
    Point emptySpace = new Point(canvas.Bounds.Width - 60, canvas.Bounds.Height - 60);
    dialogs.AnswerDialog(dialogViewModel => false);

    // When
    MoveTo(window, canvas, emptySpace, RawInputModifiers.LeftMouseButton);
    ReleaseAt(window, canvas, emptySpace);
    window.UpdateLayout();

    // Then
    Assert.Equal(new[] { "web" }, canvas.LaidOutBoxes.Keys);
    Assert.Empty(canvas.DrawnLines);
    Assert.False(canvas.IsLinking);
  }

  [AvaloniaFact]
  public void WhileLinking_EscapeOrRightClick_RemovesTheArrowAndMakesNothing()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    FakeOpenSystem openSystem = StartSystemInOrders(window, viewModel, dialogs, Array.Empty<IntegrationDto>(), "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Point domain = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center);

    // When
    ShownIcon icon = StartLinkingFrom(window, canvas, "web");
    ReleaseAt(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    MoveTo(window, canvas, domain);
    window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
    Dispatcher.UIThread.RunJobs();
    bool isLinkingAfterEscape = canvas.IsLinking;

    StartLinkingFrom(window, canvas, "web");
    ReleaseAt(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    RightClickAt(window, canvas, domain);
    bool isLinkingAfterRightClick = canvas.IsLinking;

    // Then
    Assert.False(isLinkingAfterEscape);
    Assert.False(isLinkingAfterRightClick);
    Assert.False(canvas.BoxMenu!.IsOpen);
    Assert.Null(canvas.ArrowEnd);
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Equal("web", canvas.Level!.Selection.SingleBox?.Key);
  }

  [AvaloniaFact]
  public void ClickALineThenDelete_RemovesItWithoutAQuestion()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    FakeOpenSystem openSystem = StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Point middle = canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));

    // When
    PressAt(window, canvas, middle);
    ReleaseAt(window, canvas, middle);
    MapLineViewModel? selected = canvas.Level!.Selection.SingleLine;
    window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.NotNull(selected);
    Assert.Empty(openSystem.Current.Integrations);
    Assert.Empty(canvas.DrawnLines);
    Assert.Empty(dialogs.ConfirmQuestionsAsked);
  }

  [AvaloniaFact]
  public void RightClickALine_Remove_RemovesIt()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    FakeOpenSystem openSystem = StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Point middle = canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));

    // When
    RightClickAt(window, canvas, middle);
    MenuItem remove = canvas.LineMenu!.GetRealizedContainers().OfType<MenuItem>().Single();
    object? header = remove.Header;
    remove.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(MapText.RemoveIntegration, header);
    Assert.Empty(openSystem.Current.Integrations);
  }

  [AvaloniaFact]
  public void RemoveBuildUnitWithLinks_QuestionListsThemByPattern_ConfirmRemovesTheLines()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    StartSystemInOrders(window, viewModel, dialogs, new[] { PackageLink("web", "domain") }, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    dialogs.AnswerConfirm(true);

    // When
    RightClickAt(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes["domain"].Center));
    MenuItem remove = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Single(item => Equals(item.Header, MapText.RemoveBuildUnit));
    remove.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    string question = Assert.Single(dialogs.ConfirmQuestionsAsked);
    Assert.Contains("Its integrations will be removed too.", question);
    Assert.Contains("package reference: 1", question);
    Assert.Empty(canvas.DrawnLines);
    Assert.Equal(new[] { "web" }, canvas.LaidOutBoxes.Keys);
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  // Hovers the box and presses its first source point icon (package manager), leaving the button
  // held: drag mode.
  private static ShownIcon StartLinkingFrom(MainWindow window, MapCanvas canvas, string boxKey)
  {
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[boxKey].Center));
    ShownIcon icon = canvas.ShownIcons[0];
    MoveTo(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    PressAt(window, canvas, canvas.Viewport.ToScreenPoint(icon.Spot.Center));
    return icon;
  }

  private static void MoveTo(
    MainWindow window,
    MapCanvas canvas,
    Point canvasPoint,
    RawInputModifiers buttons = RawInputModifiers.None)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseMove(windowPoint, buttons);
    Dispatcher.UIThread.RunJobs();
  }

  private static void PressAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void ReleaseAt(MainWindow window, MapCanvas canvas, Point canvasPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvasPoint, window)!.Value;
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  [AvaloniaFact]
  public void ComponentLevel_SavedLinkAndRollUp_DrawOneLabeledLineWithACount()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    IntegrationDto saved = PackageLink("web", "domain");
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    CodeLineDto shared = new CodeLineDto(web, domain, "package reference", 3, null, IsRollUp: true, Link: saved.Link);
    CodeMapDto map = new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { shared }, Array.Empty<CodeCrumbDto>());

    // When
    StartSystemInOrders(window, viewModel, dialogs, new[] { saved }, map, "web", "domain");

    // Then
    DrawnLine drawn = Assert.Single(CanvasOf(window).DrawnLines);
    Assert.Equal("package reference (3)", drawn.LabelText);
    Assert.True(drawn.IsLabelShown);
    Assert.Equal(saved.Link, drawn.Line.Link);
  }

  [AvaloniaFact]
  public void ComponentLevel_ShowBreakdownOnASharedLine_ShowsTheSavedLinkAndNestedCounts()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    IntegrationDto saved = PackageLink("web", "domain");
    CodeBoxRef web = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("web")));
    CodeBoxRef domain = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("domain")));
    PatternCountDto[] found = { new PatternCountDto("calls", 2) };
    PatternCountDto[] breakdown = { new PatternCountDto("references", 2, found) };
    LinkPointNamesDto points = new LinkPointNamesDto("package manager", "package");
    CodeLineDto shared = new CodeLineDto(web, domain, "package reference", 2, null, ArrowHeadStyle.Open, breakdown, IsRollUp: true, Link: saved.Link, LinkPoints: points);
    CodeMapDto map = new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { shared }, Array.Empty<CodeCrumbDto>());
    StartSystemInOrders(window, viewModel, dialogs, new[] { saved }, map, "web", "domain");
    MapCanvas canvas = CanvasOf(window);
    Point middle = canvas.Viewport.ToScreenPoint(LinkGeometry.LabelSpot(canvas.DrawnLines[0].Ends));

    // When
    RightClickAt(window, canvas, middle);
    List<MenuItem> items = canvas.LineMenu!.GetRealizedContainers().OfType<MenuItem>().ToList();
    MenuItem showBreakdown = items.Single(item => Equals(item.Header, MapText.ShowBreakdown));
    showBreakdown.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(new object?[] { MapText.RemoveIntegration, MapText.ShowBreakdown }, items.Select(item => item.Header));
    string expected = string.Join(
      Environment.NewLine,
      "2 links from \"web\" to \"domain\":",
      "package manager → package (saved)",
      "references: 2 (calls: 2)");

    Assert.Equal(expected, Assert.Single(dialogs.InfoShown).Message);
  }

  [AvaloniaFact]
  public void SystemLevel_DrawsAReferencesCodeInLineBetweenComponents_WithItsCount()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = NewMainWindowViewModel(dialogs);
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
    ItemId billingId = ItemId.Parse("billing");
    CodeBoxRef orders = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId));
    CodeBoxRef billing = CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(billingId));
    CodeLineDto line = new CodeLineDto(orders, billing, "references code in", 2, null, IsRollUp: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForSystem(), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { line }, Array.Empty<CodeCrumbDto>()));

    // When
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddComponent(billingId, "Billing", null);
    Dispatcher.UIThread.RunJobs();

    // Then
    DrawnLine drawn = Assert.Single(CanvasOf(window).DrawnLines);
    Assert.Equal("references code in (2)", drawn.LabelText);
    Assert.Equal(("orders", "billing"), (drawn.Line.SourceKey, drawn.Line.TargetKey));
  }

  [AvaloniaFact]
  public void DraggingFromARegionsIcon_ConnectsTwoRegions()
  {
    // Given
    MainWindow window = MapWindowDriver.ShowShopWithOrdersAndBilling(out MainWindowViewModel viewModel, out _, out _);
    MapCanvas canvas = CanvasOf(window);
    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AnswerCodeMap(request => RegionBoxes.ConnectedMap(openSystem, RegionBoxes.Circle("ui"), RegionBoxes.Circle("domain")));
    foreach (string regionId in new[] { "ui", "domain" })
    {
      openSystem.AddRegion(ItemId.Parse(regionId), regionId, null, RegionShape.Circle, false, null, null, null, CodeScopeRef.ForSystem(), null);
    }

    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    Point uiCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[RegionBoxes.KeyOf("ui")].Center);
    Point domainCenter = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[RegionBoxes.KeyOf("domain")].Center);

    // When
    MoveTo(window, canvas, uiCenter);
    IReadOnlyList<ShownIcon> icons = canvas.ShownIcons;
    Point icon = canvas.Viewport.ToScreenPoint(icons[0].Spot.Center);
    MoveTo(window, canvas, icon);
    DragFrom(window, canvas, icon, domainCenter - icon);

    // Then
    Assert.Equal(new[] { "dependent region", "calling region" }, icons.Select(shown => shown.Point.Name));
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.Equal("depends on", drawn.Line.Label);
    Assert.Equal((RegionBoxes.KeyOf("ui"), RegionBoxes.KeyOf("domain")), (drawn.Line.SourceKey, drawn.Line.TargetKey));
  }

  private static IntegrationDto PackageLink(string sourceId, string targetId)
  {
    LinkEndRef source = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(sourceId));
    LinkEndRef target = LinkEndRef.ForBuildUnit(OrdersId, ItemId.Parse(targetId));
    IntegrationRef link = new IntegrationRef(
      source,
      ItemId.Parse("package-manager"),
      target,
      ItemId.Parse("package"),
      ItemId.Parse("package-reference"));

    return new IntegrationDto(link, "package reference", false);
  }

  private static void DragFrom(MainWindow window, MapCanvas canvas, Point canvasPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvasPoint, window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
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

  private static FakeOpenSystem StartSystemInOrders(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs,
    IntegrationDto[] links,
    params string[] buildUnitIds)
  {
    return StartSystemInOrders(window, viewModel, dialogs, links, null, buildUnitIds);
  }

  // Starts a system with the Orders component and these build units and links, and shows the
  // component's level; with a map, the level shows it as Core's answer.
  private static FakeOpenSystem StartSystemInOrders(
    MainWindow window,
    MainWindowViewModel viewModel,
    ScriptedDialogService dialogs,
    IntegrationDto[] links,
    CodeMapDto? componentMap,
    params string[] buildUnitIds)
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

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    foreach (string buildUnitId in buildUnitIds)
    {
      openSystem.AddBuildUnit(OrdersId, ItemId.Parse(buildUnitId), buildUnitId, null, null, null);
    }

    openSystem.StartWithIntegrations(links);
    if (componentMap is not null)
    {
      openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), componentMap);
    }

    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return openSystem;
  }
}
