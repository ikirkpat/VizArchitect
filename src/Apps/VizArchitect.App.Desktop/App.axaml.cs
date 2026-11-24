using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.App.Desktop;

/// <summary>
/// The Avalonia application: loads the theme and opens the main window.
/// </summary>
public partial class App : Application
{
  private const string AppDataFolderName = "VizArchitect";
  private const string CodeLocationSettingsFileName = "code-locations.json";

  /// <inheritdoc />
  public override void Initialize()
  {
    AvaloniaXamlLoader.Load(this);
  }

  /// <inheritdoc />
  public override void OnFrameworkInitializationCompleted()
  {
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
      desktop.MainWindow = CreateMainWindow(desktop);
    }

    base.OnFrameworkInitializationCompleted();
  }

  private static MainWindow CreateMainWindow(IClassicDesktopStyleApplicationLifetime desktop)
  {
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    JsonCodeLocationSettings codeLocationSettings = new JsonCodeLocationSettings(CodeLocationSettingsPath());
    SystemSessions sessions = new SystemSessions(store, codeLocationSettings);
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => desktop.MainWindow!);

    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
    return new MainWindow(viewModel);
  }

  private static string CodeLocationSettingsPath()
  {
    string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    return Path.Combine(appDataFolder, AppDataFolderName, CodeLocationSettingsFileName);
  }
}

