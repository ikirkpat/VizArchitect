using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Startup;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop;

/// <summary>
/// The Avalonia application: loads the theme and opens the main window.
/// </summary>
public partial class App : Application
{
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
    UnbuiltStorage storage = new UnbuiltStorage();
    SystemSessions sessions = new SystemSessions(storage, storage);
    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => desktop.MainWindow!);

    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs);
    return new MainWindow(viewModel);
  }
}
