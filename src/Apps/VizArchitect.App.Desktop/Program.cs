using Avalonia;
using VizArchitect.App.Desktop.Launching;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop;

/// <summary>
/// Starts the VizArchitect desktop app.
/// </summary>
public static class Program
{
  /// <summary>
  /// Runs the app until its main window closes. Started with a plan file while the app already
  /// runs, it hands the file to that app and exits instead.
  /// </summary>
  [STAThread]
  public static void Main(string[] args)
  {
    if (IsHandedToRunningApp(args))
    {
      return;
    }

    BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
  }

  /// <summary>
  /// Builds the Avalonia app. Also used by Avalonia's design-time previewer.
  /// </summary>
  public static AppBuilder BuildAvaloniaApp()
  {
    return AppBuilder.Configure<App>()
      .UsePlatformDetect()
      .LogToTrace();
  }

  // Only a plan file is handed over; a system file, or none, starts a new app as before.
  private static bool IsHandedToRunningApp(string[] args)
  {
    if (args.Length == 0 || !PlanFileFormat.IsPlanFile(args[0]))
    {
      return false;
    }

    using PipeRunningApp runningApp = PipeRunningApp.ForThisUser(null);
    string planFilePath = Path.GetFullPath(args[0]);
    return runningApp.HandOver(planFilePath).GetAwaiter().GetResult();
  }
}
