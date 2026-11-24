using Avalonia;
using Avalonia.Headless;
using VizArchitect.App.Desktop;
using VizArchitect.App.Desktop.UiTests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace VizArchitect.App.Desktop.UiTests;

/// <summary>
/// Builds the app for headless UI tests: the real app, with no screen.
/// </summary>
public static class TestAppBuilder
{
  /// <summary>
  /// Called by Avalonia's headless test runner.
  /// </summary>
  public static AppBuilder BuildAvaloniaApp()
  {
    return AppBuilder.Configure<App>()
      .UseHeadless(new AvaloniaHeadlessPlatformOptions());
  }
}
