using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort.Net;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;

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
    // Core and the language adapters it reads code with are the only things in the container;
    // everything the app owns is built by hand below.
    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    string settingsFilePath = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();
    services.AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = settingsFilePath);
    ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    IMachineSettings machineSettings = provider.GetRequiredService<IMachineSettings>();

    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => desktop.MainWindow!);
    ProcessCodeEditorLauncher codeEditorLauncher = new ProcessCodeEditorLauncher();

    MainWindowViewModel viewModel = new MainWindowViewModel(sessions, dialogs, machineSettings, codeEditorLauncher);
    return new MainWindow(viewModel);
  }
}

