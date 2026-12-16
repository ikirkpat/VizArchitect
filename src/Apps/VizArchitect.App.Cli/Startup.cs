using Microsoft.Extensions.DependencyInjection;
using VizArchitect.App.Cli.Running;
using VizArchitect.CodePort.Net;
using VizArchitect.CodePort.TypeScript;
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
  /// Registers Core, using the code location settings file every app on this machine shares and
  /// git to find who writes notes, and the C# and TypeScript language adapters.
  /// </summary>
  public static ServiceProvider Services()
  {
    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    services.AddTypeScriptCodeAdapter();
    string settingsFilePath = VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsFilePath;
      options.FrontEnd = FrontEnd.CommandLine;
      options.NoteAuthorFinder = new GitNoteAuthorFinder(new ProcessGitConfig());
    });
    return services.BuildServiceProvider();
  }
}
