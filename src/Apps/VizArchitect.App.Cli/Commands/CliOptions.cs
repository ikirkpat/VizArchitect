using System.CommandLine;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The options more than one command takes. Each is one shared instance, so every command reads it
/// the same way.
/// </summary>
public sealed class CliOptions
{
  /// <summary>The name of the <see cref="System"/> option.</summary>
  public const string SystemName = "--system";

  /// <summary>The name of the <see cref="Text"/> option.</summary>
  public const string TextName = "--text";

  /// <summary>The name of the <see cref="Session"/> option.</summary>
  public const string SessionName = "--session";

  private readonly Func<string, string?> environment;

  /// <summary>
  /// Creates the shared options.
  /// </summary>
  /// <param name="environment">Reads an environment variable, for the session's token.</param>
  public CliOptions(Func<string, string?> environment)
  {
    this.environment = environment;

    System = new Option<string?>(SystemName)
    {
      Description = CliText.SystemOption,
      Recursive = true,
    };

    Text = new Option<bool>(TextName)
    {
      Description = CliText.TextOption,
      Recursive = true,
    };

    Session = new Option<string?>(SessionName)
    {
      Description = CliText.SessionOption,
    };
  }

  /// <summary>The system file a command works on; every command takes it.</summary>
  public Option<string?> System { get; }

  /// <summary>Whether to print readable text instead of JSON; every command takes it.</summary>
  public Option<bool> Text { get; }

  /// <summary>The session a change runs in; every command that changes the system takes it.</summary>
  public Option<string?> Session { get; }

  /// <summary>
  /// Reads how a command was called: its system file, whether it prints text, where it prints, and the
  /// session it runs in, from <c>--session</c> or the environment.
  /// </summary>
  public CommandCall CallFrom(ParseResult parseResult)
  {
    string? systemFilePath = parseResult.GetValue(System);
    bool isText = parseResult.GetValue(Text);
    TextWriter output = parseResult.InvocationConfiguration.Output;
    string? sessionOption = parseResult.GetValue(Session);
    string? sessionId = SessionToken.From(sessionOption, environment);
    return new CommandCall(systemFilePath, isText, output, sessionId);
  }
}
