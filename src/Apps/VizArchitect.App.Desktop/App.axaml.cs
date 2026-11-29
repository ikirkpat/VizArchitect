using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VizArchitect.App.Desktop.Dialogs;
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
    // Core and the language adapters it reads code with are the only things in the container;
    // everything the app owns is built by hand below.
    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    services.AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = CodeLocationSettingsPath());
    ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();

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

