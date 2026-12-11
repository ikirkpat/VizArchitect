using VizArchitect.App.Cli.Commands;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Cli.Tests;

/// <summary>
/// Runs the command-line app's command tree over a <see cref="FakeSystemSessions"/>, a working
/// folder and a scripted environment, and captures what it printed, what it logged and its exit
/// code.
/// </summary>
public sealed class CliRun
{
  /// <summary>The folder commands run in, unless a test gives another.</summary>
  public const string DefaultWorkingFolder = "/work/shop";

  /// <summary>The system file in <see cref="DefaultWorkingFolder"/>, which commands use without --system.</summary>
  public const string DefaultSystemFile = "/work/shop/shop.vas";

  private readonly Dictionary<string, string> environment = new Dictionary<string, string>();

  /// <summary>
  /// Creates a run over these sessions, in this working folder, with the app's docs in
  /// <paramref name="docsFolder"/> (by default, the docs copied beside the tests).
  /// </summary>
  public CliRun(FakeSystemSessions sessions, string workingFolder = DefaultWorkingFolder, string? docsFolder = null)
  {
    Sessions = sessions;
    WorkingFolder = workingFolder;
    DocsFolder = docsFolder ?? ShippedDocsFolder;
  }

  /// <summary>The docs folder the build copies beside the tests, as it does beside the app.</summary>
  public static string ShippedDocsFolder => Path.Combine(AppContext.BaseDirectory, Program.DocsFolderName);

  /// <summary>The sessions every command opens systems through.</summary>
  public FakeSystemSessions Sessions { get; }

  /// <summary>The folder commands run in.</summary>
  public string WorkingFolder { get; }

  /// <summary>The folder the app reads its docs and man page from.</summary>
  public string DocsFolder { get; }

  /// <summary>
  /// Sets an environment variable the commands will see.
  /// </summary>
  public void SetEnvironment(string name, string value) => environment[name] = value;

  /// <summary>
  /// Runs one command line and returns what it printed.
  /// </summary>
  public async Task<CliAnswer> Run(params string[] args)
  {
    StringWriter output = new StringWriter();
    StringWriter log = new StringWriter();
    CommandTree tree = new CommandTree(Sessions, WorkingFolder, ReadEnvironment, DocsFolder);

    int exitCode = await tree.Run(args, output, log);

    return new CliAnswer(exitCode, output.ToString(), log.ToString());
  }

  private string? ReadEnvironment(string name) => environment.GetValueOrDefault(name);
}
