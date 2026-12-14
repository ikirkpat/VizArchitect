using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeLinkTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly CodeCrumbDto[] ApiPath = { new CodeCrumbDto("Orders API", ApiScope) };

  [AvaloniaFact]
  public void CodeLevel_ShowsCallsLineWithCount()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto line = TypeBox("T:Shop.Line", "Line");
    CodeLineDto calls = new CodeLineDto(order.Ref, line.Ref, "calls", 3, null);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order, line }, new[] { calls }, ApiPath), out _);

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.Equal("calls (3)", drawn.LabelText);
    Assert.Null(drawn.Loop);
    Assert.Equal(ArrowHeadStyle.Open, drawn.Line.ArrowHead);
  }

  [AvaloniaFact]
  public void CodeLevel_RolledUpReferencesLine_ShowsLabelAndCount_WithAnOpenArrowHead()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto line = TypeBox("T:Shop.Line", "Line");
    CodeLineDto rolledUp = new CodeLineDto(order.Ref, line.Ref, "references", 5, null, IsRollUp: true);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order, line }, new[] { rolledUp }, ApiPath), out _);

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.True(drawn.Line.IsRollUp);
    Assert.True(drawn.IsLabelShown);
    Assert.Equal("references (5)", drawn.LabelText);
    Assert.Equal(ArrowHeadStyle.Open, drawn.Line.ArrowHead);
  }

  [AvaloniaFact]
  public void CodeLevel_PlainRolledUpLine_HasNoLabel()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto line = TypeBox("T:Shop.Line", "Line");
    CodeLineDto plain = new CodeLineDto(order.Ref, line.Ref, null, 5, null, IsRollUp: true);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order, line }, new[] { plain }, ApiPath), out _);

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.True(drawn.Line.IsRollUp);
    Assert.False(drawn.IsLabelShown);
  }

  [AvaloniaFact]
  public void CodeLevel_LongName_GrowsTheBoxToFitIt_AndShortNamesKeepTheUsualSize()
  {
    // Given
    CodeBoxDto longName = TypeBox("T:Shop.Long", "DistrictAssessmentScheduleNotificationPublisherFactory");
    CodeBoxDto shortName = TypeBox("T:Shop.Order", "Order");

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { longName, shortName }, Array.Empty<CodeLineDto>(), ApiPath), out _);

    // Then
    Rect longBox = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(longName.Ref)];
    Rect shortBox = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(shortName.Ref)];
    Assert.True(canvas.NameWidthOf(MapBoxViewModel.KeyOf(longName.Ref)) <= longBox.Width);
    Assert.True(longBox.Width > BoxPlacements.BoxSize.Width);
    Assert.Equal(BoxPlacements.BoxSize, shortBox.Size);
  }

  [AvaloniaFact]
  public void CodeLevel_OutsideNode_IsDrawnInsideItsFoldedNamespaceBuildUnitAndComponentBox()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto root = TypeBox("T:Shop.Root", "Root");
    CodeBoxRef shopRef = CodeBoxRef.ForNode(Api, CodeKey.Parse("N:Shop"));
    CodeBoxDto shop = new CodeBoxDto(shopRef, "Shop", "«namespace»", CodeNodeKind.Namespace, CodeOwnership.OtherOwned, true, true, false, new[] { root }, null, null, false);
    CodeBoxDto apiBox = new CodeBoxDto(CodeBoxRef.ForOwner(Api), "Orders API", "«build unit»", null, CodeOwnership.OtherOwned, true, true, false, new[] { shop }, null, null, false);
    CodeBoxDto orders = new CodeBoxDto(CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(OrdersId)), "Orders", "«component»", null, CodeOwnership.OtherOwned, true, true, false, new[] { apiBox }, null, null, false);
    CodeLineDto calls = new CodeLineDto(order.Ref, root.Ref, "calls", 1, null);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order, orders }, new[] { calls }, ApiPath), out _);

    // Then
    Rect ordersSpot = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(orders.Ref)];
    Rect apiSpot = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(apiBox.Ref)];
    Rect shopSpot = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(shopRef)];
    Rect rootSpot = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(root.Ref)];
    Assert.True(shopSpot.Contains(ordersSpot));
    Assert.True(shopSpot.Contains(apiSpot));
    Assert.True(shopSpot.Contains(rootSpot));
    Assert.Equal(MapBoxViewModel.KeyOf(root.Ref), Assert.Single(canvas.DrawnLines).Line.TargetKey);
  }

  [AvaloniaFact]
  public void CodeLevel_InheritsLine_HasAHollowArrowHead()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto entity = TypeBox("T:Shop.Entity", "Entity");
    CodeLineDto inherits = new CodeLineDto(order.Ref, entity.Ref, "inherits", 1, null, ArrowHeadStyle.Hollow);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order, entity }, new[] { inherits }, ApiPath), out _);

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Assert.Equal(ArrowHeadStyle.Hollow, drawn.Line.ArrowHead);
  }

  [AvaloniaFact]
  public void CodeLevel_SelfCall_DrawsALoop()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeLineDto calls = new CodeLineDto(order.Ref, order.Ref, "calls", 1, null);

    // When
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order }, new[] { calls }, ApiPath), out _);

    // Then
    DrawnLine drawn = Assert.Single(canvas.DrawnLines);
    Rect box = canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(order.Ref)];
    SelfLoop loop = Assert.NotNull(drawn.Loop);
    Assert.Equal(box.Right, loop.Start.X);
    Assert.Equal("calls", drawn.LabelText);
  }

  [AvaloniaFact]
  public void HoverType_ShowsItsThreePointIcons()
  {
    // Given
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    MapCanvas canvas = ShowApiLevel(new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), ApiPath), out MainWindow window);
    Point center = canvas.Viewport.ToScreenPoint(canvas.LaidOutBoxes[MapBoxViewModel.KeyOf(order.Ref)].Center);

    // When
    window.MouseMove(canvas.TranslatePoint(center, window)!.Value);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.Equal(
      new[] { IntegrationIcon.Call, IntegrationIcon.Inherits, IntegrationIcon.Implements },
      canvas.ShownIcons.Select(icon => icon.Point.Icon));
  }

  private static MapCanvas ShowApiLevel(CodeMapDto map, out MainWindow window)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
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

    FakeOpenSystem openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.ScriptCodeMap(ApiScope, map);
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    return mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
  }

  private static CodeBoxDto TypeBox(string key, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    return new CodeBoxDto(box, name, "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
