namespace VizArchitect.App.Cli.Running;

/// <summary>
/// What every command needs to know about how it was called.
/// </summary>
/// <param name="SystemFilePath">
/// The system file named with <c>--system</c>, or null for the current folder's one system file.
/// </param>
/// <param name="IsText">Whether to print readable text instead of JSON.</param>
/// <param name="Output">Where to print the answer.</param>
/// <param name="Log">Where to write a log while the command runs, apart from the answer.</param>
/// <param name="SessionId">The token of the session a change runs in, or null for none.</param>
/// <param name="Plan">The plan the command runs under, by ID or file, or null for the actual state.</param>
public sealed record CommandCall(
  string? SystemFilePath,
  bool IsText,
  TextWriter Output,
  TextWriter Log,
  string? SessionId = null,
  PlanArgument? Plan = null);
