using System.CommandLine;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// A command that keeps a description of the result it prints, what each of its fields means,
/// and the failures it can give, for <c>describe</c> to list.
/// </summary>
public sealed class CliCommand : Command
{
  /// <summary>
  /// Creates a command.
  /// </summary>
  /// <param name="name">What the command is typed as.</param>
  /// <param name="description">What it does.</param>
  /// <param name="result">The shape of the result it prints.</param>
  /// <param name="resultFields">Each field of the result, and what it means.</param>
  /// <param name="failures">Each kind of failure it can give, and when.</param>
  public CliCommand(
    string name,
    string description,
    string result,
    IReadOnlyList<ResultField> resultFields,
    IReadOnlyList<CommandFailure> failures)
    : base(name, description)
  {
    Result = result;
    ResultFields = resultFields;
    Failures = failures;
  }

  /// <summary>The shape of the result the command prints.</summary>
  public string Result { get; }

  /// <summary>Each field of the result, and what it means.</summary>
  public IReadOnlyList<ResultField> ResultFields { get; }

  /// <summary>Each kind of failure the command can give, and when.</summary>
  public IReadOnlyList<CommandFailure> Failures { get; }
}
