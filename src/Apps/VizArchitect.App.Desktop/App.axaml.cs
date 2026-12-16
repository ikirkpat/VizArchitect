using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort.Net;
using VizArchitect.CodePort.TypeScript;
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
      // The primary window's closing is the app's exit; the others close on their own.
      desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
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
    services.AddTypeScriptCodeAdapter();
    string settingsFilePath = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsFilePath;
      options.NoteAuthorFinder = new GitNoteAuthorFinder(new ProcessGitConfig());
    });
    ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    IMachineSettings machineSettings = provider.GetRequiredService<IMachineSettings>();

    AvaloniaDialogService dialogs = new AvaloniaDialogService(() => desktop.MainWindow!);
    AvaloniaToastService toasts = new AvaloniaToastService(() => ((MainWindow)desktop.MainWindow!).Toasts);
    ProcessCodeEditorLauncher codeEditorLauncher = new ProcessCodeEditorLauncher();

    string? startupFile = StartupFileOf(desktop.Args);

    // Later launches with a plan file hand it to this app; their files arrive on the UI thread.
    PipeRunningApp runningApp = PipeRunningApp.ForThisUser(SynchronizationContext.Current);
    desktop.Exit += (sender, args) => runningApp.Dispose();

    AppSessionViewModel session = new AppSessionViewModel(
      sessions,
      dialogs,
      machineSettings,
      codeEditorLauncher,
      new TaskBackgroundRunner(),
      startupFile,
      toasts,
      runningApp,
      window => new AvaloniaDialogService(() => WindowOf(desktop, window)),
      window => new AvaloniaToastService(() => ((MainWindow)WindowOf(desktop, window)).Toasts));

    runningApp.Listen();
    return new MainWindow(session.Primary);
  }

  // The window open for a window's view model: the one its dialogs are owned by.
  private static Window WindowOf(IClassicDesktopStyleApplicationLifetime desktop, MainWindowViewModel viewModel)
  {
    return desktop.Windows.FirstOrDefault(window => window.DataContext == viewModel) ?? desktop.MainWindow!;
  }

  // The first argument is the system or plan file to open, as an operating system's "open with"
  // passes it; any others are ignored.
  private static string? StartupFileOf(string[]? args)
  {
    if (args is null || args.Length == 0)
    {
      return null;
    }

    return args[0];
  }
}

