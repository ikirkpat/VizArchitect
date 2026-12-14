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

public class FoldTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeBoxRef ApiBox = CodeBoxRef.ForOwner(Api);
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(ApiBox);
  private const string ApiKey = "api";
  private static readonly CodeBoxRef Core = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Core"));
  private static readonly CodeBoxRef MiRead = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Core.MiRead"));
  private static readonly CodeBoxRef Storage = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Core.MiRead.Storage"));
  private static readonly CodeBoxRef Context = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Core.MiRead.Storage.MiReadContext"));
  private static readonly CodeBoxRef User = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Core.MiRead.Storage.User"));
  private static readonly CodeBoxRef Data = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Core.MiRead.Storage.Data"));
  private static readonly CodeBoxRef Outer = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Outer"));
  private static readonly CodeBoxRef Inner = CodeBoxRef.ForNode(Api, CodeKey.Parse("T:Shop.Outer.Inner"));
  private static readonly CodeBoxRef InnerSave = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Outer.Inner.Save"));
  private static readonly CodeBoxRef InnerLoad = CodeBoxRef.ForNode(Api, CodeKey.Parse("M:Shop.Outer.Inner.Load"));

  [AvaloniaFact]
  public void CodeLevel_ChainOfSingleOpenBoxes_IsLaidOutAsOneBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request));

    // When
    IReadOnlyDictionary<string, Rect> spots = canvas.LaidOutBoxes;

    // Then
    Rect storage = spots[MapBoxViewModel.KeyOf(Storage)];
    Rect core = spots[MapBoxViewModel.KeyOf(Core)];
    Assert.True(storage.Contains(core));
    Assert.True(storage.Contains(spots[MapBoxViewModel.KeyOf(MiRead)]));
    Assert.Equal(NestedBoxLayout.LabelLineHeight, core.Height);
  }

  [AvaloniaFact]
  public void ComponentLevel_OpenBuildUnitWithOneOpenChild_FoldsWithItsCode()
  {
    // Given
    MapCanvas canvas = ShowComponentLevel(out _);

    // When
    IReadOnlyDictionary<string, Rect> spots = canvas.LaidOutBoxes;

    // Then
    Rect storage = spots[MapBoxViewModel.KeyOf(Storage)];
    Rect apiLine = canvas.LabelLineSpotOf(ApiKey)!.Value;
    Rect coreLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Core))!.Value;
    Assert.Equal(storage.TopLeft, apiLine.TopLeft);
    Assert.Equal(apiLine.Bottom, coreLine.Top);
  }

  [AvaloniaFact]
  public void ComponentLevel_FoldedBuildUnit_ShowsItsStatusOnItsTallerLine()
  {
    // Given
    MapCanvas canvas = ShowComponentLevel(out _);

    // When
    Rect apiLine = canvas.LabelLineSpotOf(ApiKey)!.Value;
    Rect status = canvas.LabelLineStatusSpotOf(ApiKey)!.Value;

    // Then
    Assert.Equal(NestedBoxLayout.LabelLineHeight + NestedBoxLayout.StatusLineHeight, apiLine.Height);
    Assert.True(apiLine.Contains(status));
    Assert.True(status.Top >= apiLine.Top + NestedBoxLayout.LabelLineHeight);
  }

  [AvaloniaFact]
  public void ComponentLevel_HoverOverAFoldedBuildUnitsLine_ShowsItsIcons()
  {
    // Given
    MapCanvas canvas = ShowComponentLevel(out MainWindow window);
    Rect apiLine = canvas.LabelLineSpotOf(ApiKey)!.Value;

    // When
    MoveTo(window, canvas, apiLine.Center);

    // Then
    Assert.NotEmpty(canvas.ShownIcons);
  }

  [AvaloniaFact]
  public void FoldedBox_DrawsEachLevelAboveTheLastAsAnIndentedLabelLine()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request));
    string coreKey = MapBoxViewModel.KeyOf(Core);
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    string storageKey = MapBoxViewModel.KeyOf(Storage);

    // When
    Rect? coreLine = canvas.LabelLineSpotOf(coreKey);
    Rect? storageLine = canvas.LabelLineSpotOf(storageKey);
    Point coreText = canvas.LabelLineTextOriginOf(coreKey)!.Value;
    Point miReadText = canvas.LabelLineTextOriginOf(miReadKey)!.Value;

    // Then
    Rect box = canvas.LaidOutBoxes[storageKey];
    Assert.NotNull(coreLine);
    Assert.NotNull(canvas.LabelLineSpotOf(miReadKey));
    Assert.Equal(box.Top + (2 * NestedBoxLayout.LabelLineHeight), storageLine!.Value.Top);
    Assert.Equal(coreText.X + NestedBoxLayout.LabelIndent, miReadText.X);
    Assert.Null(canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Context)));
  }

  [AvaloniaFact]
  public void FoldedBox_UnderAPlan_EachLabelLineKeepsItsLevelsFill()
  {
    // Given
    Dictionary<CodeBoxRef, PlanStatus> statuses = new Dictionary<CodeBoxRef, PlanStatus>
    {
      { MiRead, PlanStatus.Modified },
      { Storage, PlanStatus.New },
    };

    // When
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request, statuses));

    // Then
    Assert.Same(PlanBrushes.FillOf(PlanLook.Changed, true), canvas.LabelLineFillOf(MapBoxViewModel.KeyOf(MiRead)));
    Assert.Same(PlanBrushes.FillOf(PlanLook.New, true), canvas.LabelLineFillOf(MapBoxViewModel.KeyOf(Storage)));
    Assert.Same(MapCanvas.OwnedBoxFill, canvas.LabelLineFillOf(MapBoxViewModel.KeyOf(Core)));
  }

  [AvaloniaFact]
  public void FoldedBox_EachLevelHasItsToggleOnItsOwnLine()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request));
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    string storageKey = MapBoxViewModel.KeyOf(Storage);

    // When
    Rect miReadToggle = canvas.ToggleSpotOf(miReadKey)!.Value;
    Rect storageToggle = canvas.ToggleSpotOf(storageKey)!.Value;

    // Then
    Assert.True(canvas.LabelLineSpotOf(miReadKey)!.Value.Contains(miReadToggle));
    Assert.True(canvas.LabelLineSpotOf(storageKey)!.Value.Contains(storageToggle));
  }

  [AvaloniaFact]
  public void HoverOverALabelLine_ShowsNoIcons()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, request => NestedTypeMap());
    Rect outerLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Outer))!.Value;

    // When
    MoveTo(window, canvas, outerLine.Center);

    // Then
    Assert.Empty(canvas.ShownIcons);
  }

  [AvaloniaFact]
  public void HideAllConnections_FoldsTheLevelALineEndedAt()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out MainWindowViewModel viewModel, request => CoreChainMapWithLineToMiRead(request));
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    Rect? lineBefore = canvas.LabelLineSpotOf(miReadKey);

    // When
    viewModel.Map!.Level.HideAllConnectionsCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Null(lineBefore);
    Assert.NotNull(canvas.LabelLineSpotOf(miReadKey));
  }

  [AvaloniaFact]
  public void ShowAllConnections_UnfoldsTheLevelTheLineEndsAt()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out MainWindowViewModel viewModel, request => CoreChainMapWithLineToMiRead(request));
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    viewModel.Map!.Level.HideAllConnectionsCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();
    Rect? lineWhileHidden = canvas.LabelLineSpotOf(miReadKey);

    // When
    viewModel.Map.Level.ShowAllConnectionsCommand.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Rect miRead = canvas.LaidOutBoxes[miReadKey];
    Assert.NotNull(lineWhileHidden);
    Assert.Null(canvas.LabelLineSpotOf(miReadKey));
    Assert.True(miRead.Contains(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Storage)]));
  }

  [AvaloniaFact]
  public void LineToAMiddleLevel_KeepsItApartAndFoldsTheLevelsBelow()
  {
    // Given
    CodeLineDto toMiRead = new CodeLineDto(Context, MiRead, "references", 1, null);

    // When
    MapCanvas canvas = ShowApiLevel(out _, out _, request => FourLevelMap(request, toMiRead));

    // Then
    Rect core = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Core)];
    Rect miRead = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(MiRead)];
    Rect data = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Data)];
    Assert.Null(canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Core)));
    Assert.Null(canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead)));
    Assert.NotNull(canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Storage)));
    Assert.True(core.Contains(miRead));
    Assert.True(miRead.Contains(data));
  }

  [AvaloniaFact]
  public void RightClickALabelLine_OpensThatLevelsMenu()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, request => CoreChainMap(request));
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;

    // When
    RightClickAt(window, canvas, miReadLine.Center);

    // Then
    List<object?> headers = canvas.BoxMenu!.GetRealizedContainers().OfType<MenuItem>().Select(item => item.Header).ToList();
    Assert.Equal(MapBoxViewModel.KeyOf(MiRead), viewModel.Map!.Level.Selection.SingleBox?.Key);
    Assert.Contains(MapText.Collapse, headers);
  }

  [AvaloniaFact]
  public void DoubleClickALabelLine_OpensThatLevel()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, request => CoreChainMap(request));
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;

    // When
    DoubleClickAt(window, canvas, miReadLine.Center);

    // Then
    Assert.Equal(CodeScopeRef.ForBox(MiRead), Assert.IsType<CodeLevelViewModel>(canvas.Level).Scope);
  }

  [AvaloniaFact]
  public void CtrlE_OnASelectedLevel_CollapsesItAndFoldsAgain()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, request => CoreChainMap(request));
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    string storageKey = MapBoxViewModel.KeyOf(Storage);
    ClickAt(window, canvas, canvas.LabelLineSpotOf(storageKey)!.Value.Center);

    // When
    window.KeyPress(Key.E, RawInputModifiers.Control, PhysicalKey.E, "e");
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Rect miRead = canvas.LaidOutBoxes[miReadKey];
    Assert.False(canvas.LaidOutBoxes.ContainsKey(MapBoxViewModel.KeyOf(Context)));
    Assert.Null(canvas.LabelLineSpotOf(storageKey));
    Assert.Equal(NestedBoxLayout.LabelLineHeight, canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Core)].Height);
    Assert.True(miRead.Height > NestedBoxLayout.LabelLineHeight);
    Assert.True(miRead.Contains(canvas.LaidOutBoxes[storageKey]));
  }

  [AvaloniaFact]
  public void Find_AFoldedLevel_SelectsItAndCentersOnItsLabelLine()
  {
    // Given
    MainWindowViewModel viewModel = NewSystemWithApi(out MainWindow window, out FakeOpenSystem openSystem, out ScriptedDialogService dialogs);
    openSystem.AnswerCodeMap(request => CoreChainMap(request));
    viewModel.Map!.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = CanvasOf(window);
    string miReadKey = MapBoxViewModel.KeyOf(MiRead);
    openSystem.ScriptFind(new FoundItemDto("MiRead", "«namespace»", new[] { "Orders", "Orders API", "Core" }, FoundPlace.CurrentLevel, ApiScope, null, MiRead));
    dialogs.AnswerDialog(dialogViewModel =>
    {
      FindDialogViewModel find = (FindDialogViewModel)dialogViewModel;
      find.SearchText = "MiRead";
      find.Pick(find.Results[0]);
      return true;
    });

    // When
    window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.F, "f");
    Dispatcher.UIThread.RunJobs();

    // Then
    Point lineOnScreen = canvas.Viewport.ToScreenPoint(canvas.LabelLineSpotOf(miReadKey)!.Value.Center);
    Point viewCenter = new Rect(canvas.Bounds.Size).Center;
    Assert.Equal(miReadKey, viewModel.Map.Level.Selection.SingleBox?.Key);
    Assert.Equal(viewCenter.X, lineOnScreen.X, 3);
    Assert.Equal(viewCenter.Y, lineOnScreen.Y, 3);
  }

  [AvaloniaFact]
  public void DragALabelLine_MovesTheWholeFoldedBox()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out _, request => CoreChainMap(request));
    string storageKey = MapBoxViewModel.KeyOf(Storage);
    Rect storageBefore = canvas.LaidOutBoxes[storageKey];
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;
    Vector screenDistance = new Vector(100, 50);

    // When
    DragFrom(window, canvas, miReadLine.Center, screenDistance);

    // Then
    Vector mapDistance = screenDistance / canvas.Viewport.Zoom;
    Assert.Equal(storageBefore.TopLeft + mapDistance, canvas.LaidOutBoxes[storageKey].TopLeft);
  }

  [AvaloniaFact]
  public void PaletteDropOnALabelLine_PutsTheDraftInThatLevel()
  {
    // Given
    MapCanvas canvas = ShowApiLevelWithAPlan(out MainWindow window, out MainWindowViewModel viewModel, out FakeOpenSystem openSystem);
    PaletteItemViewModel classItem = viewModel.Map!.Palette.Items.Single(item => item.Label == "«class»");
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    PlanItemDetailsPanel details = mapView.FindControl<PlanItemDetailsPanel>(SystemMapView.DetailsName)!;

    // When
    canvas.DropPaletteItem(classItem, canvas.Viewport.ToScreenPoint(miReadLine.Center));
    Dispatcher.UIThread.RunJobs();
    details.FindControl<TextBox>(PlanItemDetailsPanel.NameBoxName)!.Text = "Reader";
    details.FindControl<Button>(PlanItemDetailsPanel.ApplyButtonName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    PlanWrite write = Assert.Single(openSystem.PlanWrites);
    Assert.Equal(nameof(IOpenSystem.AddCodeNode), write.Method);
    Assert.Equal(MiRead.Key, write.Arguments[1]);
  }

  [AvaloniaFact]
  public void PaletteDragOverALabelLine_HighlightsThatLine()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request));
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;
    Rect box = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Storage)];
    Point storageInside = new Point(box.Left + 2, box.Bottom - 2);

    // When
    canvas.ShowDropTargetAt(canvas.Viewport.ToScreenPoint(miReadLine.Center));
    string? overMiReadLine = canvas.DropTargetKey;
    canvas.ShowDropTargetAt(canvas.Viewport.ToScreenPoint(storageInside));
    string? overStorageInside = canvas.DropTargetKey;

    // Then
    Assert.Equal(MapBoxViewModel.KeyOf(MiRead), overMiReadLine);
    Assert.Equal(MapBoxViewModel.KeyOf(Storage), overStorageInside);
  }

  [AvaloniaFact]
  public void PaletteDragLeavesTheMap_ClearsTheHighlight()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out _, out _, request => CoreChainMap(request));
    Rect miReadLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(MiRead))!.Value;
    canvas.ShowDropTargetAt(canvas.Viewport.ToScreenPoint(miReadLine.Center));

    // When
    canvas.ClearDropTarget();

    // Then
    Assert.Null(canvas.DropTargetKey);
  }

  [AvaloniaFact]
  public void DragAnExistingBoxOverALabelLine_OnlyMovesIt()
  {
    // Given
    MapCanvas canvas = ShowApiLevelWithAPlan(out MainWindow window, out _, out FakeOpenSystem openSystem);
    string contextKey = MapBoxViewModel.KeyOf(Context);
    Rect context = canvas.LaidOutBoxes[contextKey];
    Rect coreLine = canvas.LabelLineSpotOf(MapBoxViewModel.KeyOf(Core))!.Value;
    Vector screenDistance = (coreLine.Center - context.Center) * canvas.Viewport.Zoom;

    // When
    DragFrom(window, canvas, context.Center, screenDistance);

    // Then
    Rect storageInside = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Storage)];
    Assert.Empty(openSystem.PlanWrites);
    Assert.True(storageInside.Contains(canvas.LaidOutBoxes[contextKey]));
  }

  [AvaloniaFact]
  public void SelectionBoxAroundAFoldedBox_SelectsEveryLevelAndItsContents()
  {
    // Given
    MapCanvas canvas = ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, request => CoreChainMap(request));
    Rect box = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(Storage)];
    Point start = canvas.Viewport.ToScreenPoint(box.TopLeft - new Vector(10, 10));
    Point end = canvas.Viewport.ToScreenPoint(box.BottomRight + new Vector(10, 10));

    // When
    SelectArea(window, canvas, start, end);

    // Then
    IEnumerable<string> expected = new[] { Core, MiRead, Storage, Context, User }.Select(MapBoxViewModel.KeyOf).Order();
    Assert.Equal(expected, viewModel.Map!.Level.Selection.ShownBoxes().Select(selected => selected.Key).Order());
  }

  // Core → MiRead → Storage → MiReadContext and User. Namespaces start open unless collapsed;
  // types are closed.
  private static CodeMapDto CoreChainMap(CodeMapRequest request)
  {
    return CoreChainMap(request, new Dictionary<CodeBoxRef, PlanStatus>());
  }

  private static CodeMapDto CoreChainMap(CodeMapRequest request, IReadOnlyDictionary<CodeBoxRef, PlanStatus> statuses)
  {
    CodeBoxDto core = CoreChain(request, statuses);
    return new CodeMapDto(new[] { core }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  // The Core chain with a line from MiReadContext to MiRead.
  private static CodeMapDto CoreChainMapWithLineToMiRead(CodeMapRequest request)
  {
    CodeBoxDto core = CoreChain(request);
    CodeLineDto toMiRead = new CodeLineDto(Context, MiRead, "references", 1, null);
    return new CodeMapDto(new[] { core }, new[] { toMiRead }, new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  // Core → MiRead → Storage → Data → MiReadContext and User, with a line.
  private static CodeMapDto FourLevelMap(CodeMapRequest request, CodeLineDto line)
  {
    IReadOnlyDictionary<CodeBoxRef, PlanStatus> noStatuses = new Dictionary<CodeBoxRef, PlanStatus>();
    CodeBoxDto data = NamespaceBox(request, noStatuses, Data, "Data", TypeBox(Context, "MiReadContext"), TypeBox(User, "User"));
    CodeBoxDto storage = NamespaceBox(request, noStatuses, Storage, "Storage", data);
    CodeBoxDto miRead = NamespaceBox(request, noStatuses, MiRead, "MiRead", storage);
    CodeBoxDto core = NamespaceBox(request, noStatuses, Core, "Core", miRead);
    return new CodeMapDto(new[] { core }, new[] { line }, new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  // Open type Outer whose only child is open nested type Inner, holding two methods.
  private static CodeMapDto NestedTypeMap()
  {
    CodeBoxDto save = MemberBox(InnerSave, "Save()");
    CodeBoxDto load = MemberBox(InnerLoad, "Load()");
    CodeBoxDto inner = new CodeBoxDto(Inner, "Inner", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, true, false, new[] { save, load }, null, null, false);
    CodeBoxDto outer = new CodeBoxDto(Outer, "Outer", "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, true, false, new[] { inner }, null, null, false);
    return new CodeMapDto(new[] { outer }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) });
  }

  // The component's level: the API build unit, open, holding the Core chain.
  private static CodeMapDto ComponentMap(CodeMapRequest request)
  {
    CodeBoxDto core = CoreChain(request);
    CodeBoxDto api = new CodeBoxDto(ApiBox, "Orders API", "«build unit»", null, CodeOwnership.Viewed, true, true, false, new[] { core }, null, null, false);
    return new CodeMapDto(new[] { api }, Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
  }

  private static CodeBoxDto CoreChain(CodeMapRequest request)
  {
    return CoreChain(request, new Dictionary<CodeBoxRef, PlanStatus>());
  }

  private static CodeBoxDto CoreChain(CodeMapRequest request, IReadOnlyDictionary<CodeBoxRef, PlanStatus> statuses)
  {
    CodeBoxDto context = TypeBox(Context, "MiReadContext");
    CodeBoxDto user = TypeBox(User, "User");
    CodeBoxDto storage = NamespaceBox(request, statuses, Storage, "Storage", context, user);
    CodeBoxDto miRead = NamespaceBox(request, statuses, MiRead, "MiRead", storage);
    return NamespaceBox(request, statuses, Core, "Core", miRead);
  }

  private static CodeBoxDto NamespaceBox(CodeMapRequest request, IReadOnlyDictionary<CodeBoxRef, PlanStatus> statuses, CodeBoxRef box, string name, params CodeBoxDto[] children)
  {
    bool isCollapsed = request.Collapsed?.Contains(box) == true;
    IReadOnlyList<CodeBoxDto> shownChildren = isCollapsed ? Array.Empty<CodeBoxDto>() : children;
    PlanStatusDto? planStatus = statuses.TryGetValue(box, out PlanStatus status) ? new PlanStatusDto(new[] { status }, null) : null;
    return new CodeBoxDto(box, name, "«namespace»", CodeNodeKind.Namespace, CodeOwnership.Viewed, true, !isCollapsed, false, shownChildren, null, null, false, PlanStatus: planStatus);
  }

  private static CodeBoxDto MemberBox(CodeBoxRef box, string name)
  {
    return new CodeBoxDto(box, name, "«method»", CodeNodeKind.Member, CodeOwnership.Viewed, false, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static CodeBoxDto TypeBox(CodeBoxRef box, string name)
  {
    return new CodeBoxDto(box, name, "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }

  private static void ClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
  }

  private static void DoubleClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    window.MouseDown(windowPoint, MouseButton.Left);
    window.MouseUp(windowPoint, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  // Drags from a map point by a distance on screen.
  private static void DragFrom(MainWindow window, MapCanvas canvas, Point mapPoint, Vector distance)
  {
    Point start = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    Point end = start + distance;
    window.MouseDown(start, MouseButton.Left);
    window.MouseMove(start + (distance / 2), RawInputModifiers.LeftMouseButton);
    window.MouseMove(end, RawInputModifiers.LeftMouseButton);
    window.MouseUp(end, MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
  }

  // Ctrl+drags a selection box between two canvas points.
  private static void SelectArea(MainWindow window, MapCanvas canvas, Point canvasStart, Point canvasEnd)
  {
    Point start = canvas.TranslatePoint(canvasStart, window)!.Value;
    Point end = canvas.TranslatePoint(canvasEnd, window)!.Value;
    RawInputModifiers held = RawInputModifiers.Control | RawInputModifiers.LeftMouseButton;
    window.MouseDown(start, MouseButton.Left, RawInputModifiers.Control);
    window.MouseMove(start + ((end - start) / 2), held);
    window.MouseMove(end, held);
    window.MouseUp(end, MouseButton.Left, RawInputModifiers.Control);
    Dispatcher.UIThread.RunJobs();
  }

  private static void MoveTo(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseMove(windowPoint);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, Func<CodeMapRequest, CodeMapDto> mapFor)
  {
    viewModel = NewSystemWithApi(out window, out FakeOpenSystem openSystem);
    openSystem.AnswerCodeMap(mapFor);
    viewModel.Map!.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return CanvasOf(window);
  }

  // The Orders component's level, with its API build unit open, holding the Core chain.
  private static MapCanvas ShowComponentLevel(out MainWindow window)
  {
    MainWindowViewModel viewModel = NewSystemWithApi(out window, out FakeOpenSystem openSystem);
    openSystem.AnswerCodeMap(request => ComponentMap(request));
    viewModel.Map!.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return CanvasOf(window);
  }

  private static MapCanvas ShowApiLevelWithAPlan(out MainWindow window, out MainWindowViewModel viewModel, out FakeOpenSystem openSystem)
  {
    viewModel = NewSystemWithApi(out window, out openSystem);
    openSystem.AnswerCodeMap(request => CoreChainMap(request));
    openSystem.PlanningHelp = new PlanningHelpDto(new[]
    {
      new PlanningKindDto(CodeNodeKind.Type, new[] { "«class»" }, Array.Empty<PlanningDetailDto>()),
    });
    openSystem.StartPlan(ItemId.Parse("add-reader"), "Add reader", null, Array.Empty<string>());
    viewModel.Map!.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return CanvasOf(window);
  }

  private static MainWindowViewModel NewSystemWithApi(out MainWindow window, out FakeOpenSystem openSystem)
  {
    return NewSystemWithApi(out window, out openSystem, out _);
  }

  private static MainWindowViewModel NewSystemWithApi(out MainWindow window, out FakeOpenSystem openSystem, out ScriptedDialogService dialogs)
  {
    dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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

    openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    return viewModel;
  }

  private static MapCanvas CanvasOf(MainWindow window)
  {
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }
}
