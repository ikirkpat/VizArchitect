using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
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

  private static void RightClickAt(MainWindow window, MapCanvas canvas, Point mapPoint)
  {
    Point windowPoint = canvas.TranslatePoint(canvas.Viewport.ToScreenPoint(mapPoint), window)!.Value;
    window.MouseDown(windowPoint, MouseButton.Right);
    window.MouseUp(windowPoint, MouseButton.Right);
    Dispatcher.UIThread.RunJobs();
  }

  private static MapCanvas ShowApiLevel(out MainWindow window, out MainWindowViewModel viewModel, bool isPlanOpen)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = new MainWindowViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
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
    openSystem.AnswerCodeMap(request => new CodeMapDto(new[] { order }, Array.Empty<CodeLineDto>(), new[] { new CodeCrumbDto("Orders API", ApiScope) }));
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
