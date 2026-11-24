using VizArchitect.App.Desktop.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

public class MainWindowTests
{
  [AvaloniaFact]
  public void Startup_ShowsNoSystemAndAFileMenu()
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, new ScriptedDialogService());
    MainWindow window = new MainWindow(viewModel);

    // When
    window.Show();

    // Then
    MenuItem newSystem = window.FindControl<MenuItem>(MainWindow.NewSystemMenuItemName)!;
    MenuItem openSystem = window.FindControl<MenuItem>(MainWindow.OpenSystemMenuItemName)!;
    MenuItem save = window.FindControl<MenuItem>(MainWindow.SaveMenuItemName)!;
    MenuItem exit = window.FindControl<MenuItem>(MainWindow.ExitMenuItemName)!;
    Assert.Equal(WindowText.AppName, window.Title);
    Assert.Equal(WindowText.NewSystem, newSystem.Header);
    Assert.Equal(WindowText.OpenSystem, openSystem.Header);
    Assert.Equal(WindowText.Save, save.Header);
    Assert.False(save.IsEffectivelyEnabled);
    Assert.Equal(WindowText.Exit, exit.Header);
  }
}
