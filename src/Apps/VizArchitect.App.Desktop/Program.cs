using Avalonia;

namespace VizArchitect.App.Desktop;

/// <summary>
/// Starts the VizArchitect desktop app.
/// </summary>
public static class Program
{
  /// <summary>
  /// Runs the app until its main window closes.
  /// </summary>
  [STAThread]
  public static void Main(string[] args)
  {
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
}
