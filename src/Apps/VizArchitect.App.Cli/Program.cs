using Microsoft.Extensions.DependencyInjection;
using VizArchitect.App.Cli.Commands;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli;

/// <summary>
/// The command-line app's entry point.
/// </summary>
public static class Program
{
  /// <summary>
  /// The folder beside the executable that holds the reference docs; the project file copies
  /// <c>docs/cli/</c> into it.
  /// </summary>
  public const string DocsFolderName = "docs";

  /// <summary>
  /// Runs one command, prints its answer, and returns its exit code.
  /// </summary>
  public static async Task<int> Main(string[] args)
  {
    using ServiceProvider provider = Startup.Services();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    string workingFolder = Environment.CurrentDirectory;
    string docsFolder = Path.Combine(AppContext.BaseDirectory, DocsFolderName);

    CommandTree tree = new CommandTree(
      sessions,
      workingFolder,
      Environment.GetEnvironmentVariable,
      docsFolder);

    return await tree.Run(args, Console.Out, Console.Error);
  }
}
