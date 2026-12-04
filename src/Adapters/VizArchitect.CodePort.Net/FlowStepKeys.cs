using System.Globalization;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Gives each step of a member's flow its key: its place in the flow, as the step's index and the
/// branch and index of every step holding it (<c>2</c>, <c>2.0.1</c>). The same code gives the same
/// keys.
/// </summary>
internal static class FlowStepKeys
{
  private const string Separator = ".";

  /// <summary>The steps, and every step inside them, with their keys filled in.</summary>
  public static IReadOnlyList<CodeStepInfo> Assign(IReadOnlyList<CodeStepInfo> steps)
  {
    return Assign(steps, null);
  }

  private static IReadOnlyList<CodeStepInfo> Assign(IReadOnlyList<CodeStepInfo> steps, string? prefix)
  {
    List<CodeStepInfo> keyed = new List<CodeStepInfo>(steps.Count);
    for (int index = 0; index < steps.Count; index++)
    {
      CodeStepInfo step = steps[index];
      string key = prefix + index.ToString(CultureInfo.InvariantCulture);
      keyed.Add(step with { Key = key, Branches = AssignBranches(step.Branches, key) });
    }

    return keyed;
  }

  private static IReadOnlyList<CodeBranchInfo> AssignBranches(IReadOnlyList<CodeBranchInfo> branches, string key)
  {
    List<CodeBranchInfo> keyed = new List<CodeBranchInfo>(branches.Count);
    for (int index = 0; index < branches.Count; index++)
    {
      CodeBranchInfo branch = branches[index];
      string prefix = key + Separator + index.ToString(CultureInfo.InvariantCulture) + Separator;
      keyed.Add(branch with { Steps = Assign(branch.Steps, prefix) });
    }

    return keyed;
  }
}
