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
  /// Runs one command, prints its answer, and returns its exit code.
  /// </summary>
  public static async Task<int> Main(string[] args)
  {
    using ServiceProvider provider = Startup.Services();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    string workingFolder = Environment.CurrentDirectory;

    CommandTree tree = new CommandTree(sessions, workingFolder, Environment.GetEnvironmentVariable);
    return await tree.Run(args, Console.Out);
  }
}
