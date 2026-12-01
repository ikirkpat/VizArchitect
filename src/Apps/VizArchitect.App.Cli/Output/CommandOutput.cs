namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One command, as <c>describe</c> lists it.
/// </summary>
/// <param name="Path">What to type, such as <c>component add</c>.</param>
/// <param name="Description">What it does.</param>
/// <param name="Arguments">Its arguments, in order.</param>
/// <param name="Options">Its options, including the ones every command takes.</param>
/// <param name="Result">The shape of the result it prints.</param>
/// <param name="ResultFields">Each field of its result, and what it means.</param>
/// <param name="Failures">Each kind of failure it can give, and when.</param>
public sealed record CommandOutput(
  string Path,
  string Description,
  IReadOnlyList<ParameterOutput> Arguments,
  IReadOnlyList<ParameterOutput> Options,
  string Result,
  IReadOnlyList<FieldOutput> ResultFields,
  IReadOnlyList<FailureOutput> Failures);
