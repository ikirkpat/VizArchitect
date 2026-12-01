using System.CommandLine;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// A command that keeps a description of the result it prints, for <c>describe</c> to list.
/// </summary>
public sealed class CliCommand : Command
{
  /// <summary>
  /// Creates a command.
  /// </summary>
  /// <param name="name">What the command is typed as.</param>
  /// <param name="description">What it does.</param>
  /// <param name="result">The shape of the result it prints.</param>
  public CliCommand(string name, string description, string result)
    : base(name, description)
  {
    Result = result;
  }

  /// <summary>The shape of the result the command prints.</summary>
  public string Result { get; }
}
