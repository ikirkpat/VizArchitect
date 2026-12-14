using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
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

public class MismatchTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly CodeOwnerRef Api = CodeOwnerRef.ForBuildUnit(OrdersId, ItemId.Parse("api"));
  private static readonly CodeScopeRef ApiScope = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(Api));
  private static readonly BuildUnitRef Core = new BuildUnitRef(OrdersId, ItemId.Parse("core"));

  [AvaloniaFact]
  public void SelectMismatchedLine_ShowsBarWithTime_RefreshGenerates()
  {
    // Given
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 11, 28, 16, 0, 0, TimeSpan.Zero);
    MainWindow window = ShowApiLevel(new MismatchDto(Core, "Orders Core", generatedAt, true), out MainWindowViewModel viewModel, out FakeOpenSystem openSystem);
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Control bar = mapView.FindControl<Control>(SystemMapView.MismatchBarName)!;
    TextBlock text = mapView.FindControl<TextBlock>(SystemMapView.MismatchTextName)!;
    Button refresh = mapView.FindControl<Button>(SystemMapView.MismatchRefreshButtonName)!;
    bool isShownBefore = bar.IsVisible;

    // When
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Lines[0]);
    Dispatcher.UIThread.RunJobs();
    bool isShownAfterSelect = bar.IsVisible;
    string? shownText = text.Text;
    refresh.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.False(isShownBefore);
    Assert.True(isShownAfterSelect);
    string time = string.Format(CultureInfo.CurrentCulture, MapText.GeneratedFormat, generatedAt.ToLocalTime());
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, MapText.MismatchFormat, "Orders Core", time), shownText);
    Assert.Equal(new[] { Core }, Assert.Single(openSystem.GenerateCodeRequests));
  }

  [AvaloniaFact]
  public void SelectMissingReferenceLine_ShowsBarWithoutRefresh_AndAMarker()
  {
    // Given
    MainWindow window = ShowOrdersLevelWithMissingReference(out MainWindowViewModel viewModel);
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Control bar = mapView.FindControl<Control>(SystemMapView.MismatchBarName)!;
    TextBlock text = mapView.FindControl<TextBlock>(SystemMapView.MismatchTextName)!;
    Button refresh = mapView.FindControl<Button>(SystemMapView.MismatchRefreshButtonName)!;
    MapCanvas canvas = mapView.FindControl<MapCanvas>(SystemMapView.CanvasName)!;

    // When
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Lines[0]);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(Assert.Single(canvas.DrawnLines).Line.HasWarning);
    Assert.True(bar.IsVisible);
    Assert.Equal(string.Format(CultureInfo.CurrentCulture, MapText.MissingReferenceFormat, "Orders API", "Orders Core"), text.Text);
    Assert.False(refresh.IsVisible);
  }

  [AvaloniaFact]
  public void WarningBarText_IsBlack_WhateverTheThemesTextColor()
  {
    // Given
    MainWindow window = ShowOrdersLevelWithMissingReference(out MainWindowViewModel viewModel);
    window.RequestedThemeVariant = ThemeVariant.Dark;
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    TextBlock text = mapView.FindControl<TextBlock>(SystemMapView.MismatchTextName)!;

    // When
    viewModel.Map!.Level.Selection.Replace(viewModel.Map.Level.Lines[0]);
    Dispatcher.UIThread.RunJobs();

    // Then
    ISolidColorBrush foreground = Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground);
    Assert.Equal(Colors.Black, foreground.Color);
  }

  private static MainWindow ShowOrdersLevelWithMissingReference(out MainWindowViewModel viewModel)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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
    openSystem.AddBuildUnit(OrdersId, Core.Id, "Orders Core", null, null, null);
    CodeBoxRef core = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(OrdersId, Core.Id));
    CodeLineDto missing = new CodeLineDto(CodeBoxRef.ForOwner(Api), core, "package reference", 2, null, IsRollUp: true, IsMissingReference: true);
    openSystem.ScriptCodeMap(CodeScopeRef.ForComponent(OrdersId), new CodeMapDto(Array.Empty<CodeBoxDto>(), new[] { missing }, Array.Empty<CodeCrumbDto>()));
    viewModel.Map.OpenComponent(OrdersId);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static MainWindow ShowApiLevel(MismatchDto mismatch, out MainWindowViewModel viewModel, out FakeOpenSystem openSystem)
  {
    ScriptedDialogService dialogs = new ScriptedDialogService();
    viewModel = new AppSessionViewModel(new FakeSystemSessions(), dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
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

    openSystem = (FakeOpenSystem)viewModel.Map!.OpenSystem;
    openSystem.AddComponent(OrdersId, "Orders", null);
    openSystem.AddBuildUnit(OrdersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.AddBuildUnit(OrdersId, Core.Id, "Orders Core", null, null, null);
    CodeBoxDto order = TypeBox("T:Shop.Order", "Order");
    CodeBoxDto gone = TypeBox("T:Core.Gone", "Gone");
    CodeLineDto calls = new CodeLineDto(order.Ref, gone.Ref, "calls", 1, mismatch);
    openSystem.ScriptCodeMap(ApiScope, new CodeMapDto(new[] { order, gone }, new[] { calls }, new[] { new CodeCrumbDto("Orders API", ApiScope) }));
    viewModel.Map.OpenCode(ApiScope);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    return window;
  }

  private static CodeBoxDto TypeBox(string key, string name)
  {
    CodeBoxRef box = CodeBoxRef.ForNode(Api, CodeKey.Parse(key));
    return new CodeBoxDto(box, name, "«class»", CodeNodeKind.Type, CodeOwnership.Viewed, true, false, false, Array.Empty<CodeBoxDto>(), null, null, false);
  }
}
