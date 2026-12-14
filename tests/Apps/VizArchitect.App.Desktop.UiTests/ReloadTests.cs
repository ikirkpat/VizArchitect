using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class ReloadTests
{
  [AvaloniaFact]
  public async Task WhenAnotherAppAddsAComponent_TheMapShowsIt_AndTheOtherBoxesStayPut()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    ComponentDto orders = new ComponentDto(ItemId.Parse("orders"), "Orders", null, Array.Empty<BuildUnitDto>());
    ComponentDto shipping = new ComponentDto(ItemId.Parse("shipping"), "Shipping", null, Array.Empty<BuildUnitDto>());
    SystemDto saved = FakeOpenSystem.NewSystem().Current with { Components = new[] { orders, shipping } };
    FakeOpenSystem openSystem = new FakeOpenSystem(saved, folderPath, false);
    FakeSystemSessions sessions = new FakeSystemSessions();
    sessions.PutSystem(folderPath, openSystem);
    ScriptedDialogService dialogs = new ScriptedDialogService();
    dialogs.AnswerSystemFileToOpen(folderPath);
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    window.Show();
    IAsyncRelayCommand openSystemCommand = (IAsyncRelayCommand)window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!;
    await openSystemCommand.ExecuteAsync(null);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    MapCanvas canvas = window.FindControl<SystemMapView>(MainWindow.MapViewName)!.FindControl<MapCanvas>(SystemMapView.CanvasName)!;
    Rect ordersBefore = canvas.LaidOutBoxes["orders"];
    Rect shippingBefore = canvas.LaidOutBoxes["shipping"];
    ComponentDto billing = new ComponentDto(ItemId.Parse("billing"), "Billing", null, Array.Empty<BuildUnitDto>());
    SystemDto savedByOtherApp = saved with { Components = new[] { orders, shipping, billing } };

    // When
    openSystem.RaiseFolderChanged(savedByOtherApp);
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    // Then
    Assert.Contains("billing", canvas.LaidOutBoxes.Keys);
    Assert.Equal(ordersBefore, canvas.LaidOutBoxes["orders"]);
    Assert.Equal(shippingBefore, canvas.LaidOutBoxes["shipping"]);
  }
}
