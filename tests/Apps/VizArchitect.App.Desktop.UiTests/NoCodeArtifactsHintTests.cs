using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class NoCodeArtifactsHintTests
{
  [AvaloniaFact]
  public void MachineOnlySystemWithoutCode_ShowsTheHintAndItsButtonRefreshesAll()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    MainWindowViewModel viewModel = TestWindows.NewPrimary(dialogs, new FakeSystemSessions());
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
    ItemId ordersId = ItemId.Parse("orders");
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;
    Control bar = mapView.FindControl<Control>(SystemMapView.NoCodeArtifactsBarName)!;
    TextBlock hint = mapView.FindControl<TextBlock>(SystemMapView.NoCodeArtifactsTextName)!;
    Button refresh = mapView.FindControl<Button>(SystemMapView.NoCodeArtifactsRefreshButtonName)!;

    // When
    openSystem.AddComponent(ordersId, "Orders", null);
    openSystem.AddBuildUnit(ordersId, ItemId.Parse("api"), "Orders API", null, null, null);
    openSystem.SetCodeArtifactsPlace(CodeArtifactsStorage.Machine, Path.GetFullPath("/artifacts/shop"));
    Dispatcher.UIThread.RunJobs();
    bool isShownAtFirst = bar.IsEffectivelyVisible;
    bool isButtonShownAtFirst = refresh.IsEffectivelyVisible;
    refresh.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    Assert.True(isShownAtFirst);
    Assert.True(isButtonShownAtFirst);
    Assert.Equal(MapText.NoCodeArtifactsHint, hint.Text);
    Assert.Equal(1, openSystem.RefreshAllCount);
    Assert.False(bar.IsEffectivelyVisible);
  }
}
