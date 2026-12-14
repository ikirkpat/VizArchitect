using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.UiTests;

public class CodeLocationTests
{
  [AvaloniaFact]
  public void SetCodeLocationOnThisMachine_LeavesTheTitleUnstarred()
  {
    // Given
    ScriptedDialogService dialogs = new ScriptedDialogService();
    FakeSystemSessions sessions = new FakeSystemSessions();
    string folderPath = Path.GetFullPath("/systems/shop");
    SystemDto saved = new SystemDto(ItemId.Parse("shop"), "Shop", null, null, null, Array.Empty<ComponentDto>(), Array.Empty<IntegrationDto>(), Array.Empty<ExternalSystemDto>(), Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(), CodeGrouping.Namespace);
    sessions.PutSystem(folderPath, new FakeOpenSystem(saved, folderPath, false));
    MainWindowViewModel viewModel = new AppSessionViewModel(sessions, dialogs, new FakeMachineSettings(), new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner()).Primary;
    MainWindow window = new MainWindow(viewModel);
    string codePath = Path.GetFullPath("/code/shop");
    dialogs.AnswerSystemFileToOpen(folderPath);
    dialogs.AnswerDialog(dialogViewModel =>
    {
      CodeLocationDialogViewModel dialog = (CodeLocationDialogViewModel)dialogViewModel;
      dialog.CodePath = codePath;
      return dialog.Confirm();
    });
    window.Show();
    window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();
    SystemMapView mapView = window.FindControl<SystemMapView>(MainWindow.MapViewName)!;

    // When
    window.FindControl<MenuItem>(MainWindow.EditSystemCodeLocationMenuItemName)!.Command!.Execute(null);
    Dispatcher.UIThread.RunJobs();

    // Then
    TextBlock codeLocation = mapView.FindControl<TextBlock>(SystemMapView.CodeLocationTextName)!;
    Assert.Equal("Shop" + WindowText.TitleSeparator + WindowText.AppName, window.Title);
    Assert.Contains(codePath, codeLocation.Text);
  }
}
