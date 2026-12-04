using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// One step of a member's method flow. A member use names the member it uses; a decision, loop,
/// try block or inner function holds the steps inside it in its branches; an exit holds nothing.
/// </summary>
public sealed class FlowStep
{
  /// <summary>Why a member use without the member it uses can't be made.</summary>
  public const string MemberUseNeedsMemberReason = "A member use needs the member it uses.";

  /// <summary>Why a decision without its condition can't be made.</summary>
  public const string DecisionNeedsTextReason = "A decision needs its condition.";

  private static readonly IReadOnlyList<FlowBranch> NoBranches = Array.Empty<FlowBranch>();

  /// <summary>
  /// Creates a flow step.
  /// </summary>
  /// <param name="key">Its key, unique within its member's flow.</param>
  /// <param name="kind">What kind of step it is.</param>
  /// <param name="uses">For a member use, the member it uses; otherwise null.</param>
  /// <param name="text">A decision's or loop's condition, or an exit's keyword; otherwise null.</param>
  /// <param name="name">An inner function's name; otherwise null.</param>
  /// <param name="line">The 1-based line where it's written, or 0 for a planned step.</param>
  /// <param name="branches">The steps inside it, one list per branch; none for a member use or an exit.</param>
  /// <exception cref="DomainRuleException">A member use has no member, or a decision has no condition.</exception>
  public FlowStep(
    string key,
    FlowNodeKind kind,
    LinkEnd? uses,
    string? text,
    string? name,
    int line,
    IReadOnlyList<FlowBranch>? branches = null)
  {
    if (kind == FlowNodeKind.MemberUse && uses is null)
    {
      throw new DomainRuleException(MemberUseNeedsMemberReason);
    }

    if (kind == FlowNodeKind.Decision && string.IsNullOrWhiteSpace(text))
    {
      throw new DomainRuleException(DecisionNeedsTextReason);
    }

    Key = key;
    Kind = kind;
    Uses = uses;
    Text = text;
    Name = name;
    Line = line;
    Branches = branches ?? NoBranches;
  }

  /// <summary>Its key, unique within its member's flow.</summary>
  public string Key { get; }

  /// <summary>What kind of step it is.</summary>
  public FlowNodeKind Kind { get; }

  /// <summary>For a member use, the member it uses; otherwise null.</summary>
  public LinkEnd? Uses { get; }

  /// <summary>A decision's or loop's condition, or an exit's keyword; otherwise null.</summary>
  public string? Text { get; }

  /// <summary>An inner function's name; otherwise null.</summary>
  public string? Name { get; }

  /// <summary>The 1-based line where it's written, or 0 for a planned step.</summary>
  public int Line { get; }

  /// <summary>The steps inside it, one list per branch; empty for a member use or an exit.</summary>
  public IReadOnlyList<FlowBranch> Branches { get; }

  /// <summary>A step that uses a member.</summary>
  public static FlowStep ForMemberUse(string key, LinkEnd uses, int line) =>
    new FlowStep(key, FlowNodeKind.MemberUse, uses, null, null, line);

  /// <summary>A step that leaves the member, such as <c>return</c> or <c>throw</c>.</summary>
  public static FlowStep ForExit(string key, string keyword, int line) =>
    new FlowStep(key, FlowNodeKind.Exit, null, keyword, null, line);
}
