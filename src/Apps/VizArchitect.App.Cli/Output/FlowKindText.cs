using VizArchitect.App.Cli.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A method flow node's kind as commands print and take it, such as <c>member-use</c> or
/// <c>try-block</c>.
/// </summary>
public static class FlowKindText
{
  private static readonly IReadOnlyDictionary<FlowNodeKind, string> Names = new Dictionary<FlowNodeKind, string>
  {
    [FlowNodeKind.Method] = "method",
    [FlowNodeKind.MemberUse] = "member-use",
    [FlowNodeKind.Decision] = "decision",
    [FlowNodeKind.Loop] = "loop",
    [FlowNodeKind.TryBlock] = "try-block",
    [FlowNodeKind.Exit] = "exit",
    [FlowNodeKind.InnerFunction] = "inner-function",
    [FlowNodeKind.ArrowBack] = "arrow-back",
  };

  private static readonly IReadOnlyList<FlowNodeKind> StepKinds = new[]
  {
    FlowNodeKind.MemberUse,
    FlowNodeKind.Decision,
    FlowNodeKind.Loop,
    FlowNodeKind.TryBlock,
    FlowNodeKind.Exit,
    FlowNodeKind.InnerFunction,
  };

  /// <summary>
  /// The kind's printed name.
  /// </summary>
  public static string Of(FlowNodeKind kind) => Names[kind];

  /// <summary>
  /// The kind of step a printed name names.
  /// </summary>
  /// <exception cref="FormatException">It isn't the name of a kind of step.</exception>
  public static FlowNodeKind ParseStepKind(string text)
  {
    string trimmed = text.Trim();
    foreach (FlowNodeKind kind in StepKinds.Where(kind => Names[kind] == trimmed))
    {
      return kind;
    }

    string kinds = string.Join(", ", StepKinds.Select(kind => Names[kind]));
    throw new FormatException(string.Format(CliText.NoFlowStepKindFormat, text, kinds));
  }
}
