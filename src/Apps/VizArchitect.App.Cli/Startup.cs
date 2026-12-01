using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort.Net;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Cli;

/// <summary>
/// Builds the dependency injection container: Core and the language adapters it reads code with
/// are the only things in it. Everything the app owns is built by hand.
/// </summary>
public static class Startup
{
  /// <summary>
  /// Registers Core, using the code location settings file every app on this machine shares, and
  /// the C# language adapter.
  /// </summary>
  public static ServiceProvider Services()
  {
    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    string settingsFilePath = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsFilePath;
      options.FrontEnd = FrontEnd.CommandLine;
    });
    return services.BuildServiceProvider();
  }
}
