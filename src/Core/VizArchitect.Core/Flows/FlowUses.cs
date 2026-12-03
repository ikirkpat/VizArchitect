using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Flows;

/// <summary>
/// Counts how often a member's flow uses another member, at any depth: in its own steps, in the
/// branches of its decisions, loops and try blocks, and in its inner functions. A plan uses the
/// count to know when a flow starts or stops using a member, so the "calls" link between them is
/// added or removed with it.
/// </summary>
public static class FlowUses
{
  /// <summary>
  /// How many member uses in the flow use <paramref name="used"/>.
  /// </summary>
  /// <param name="flow">The flow to count in.</param>
  /// <param name="used">The member used.</param>
  /// <param name="skips">Steps to leave out, with the steps inside them, such as removed ones.</param>
  public static int Count(MethodFlow flow, LinkEnd used, Func<FlowStep, bool>? skips = null)
  {
    return Count(flow.Steps, used, skips ?? (_ => false));
  }

  /// <summary>
  /// How many member uses in a step, and the steps inside it, use <paramref name="used"/>.
  /// </summary>
  public static int CountIn(FlowStep step, LinkEnd used, Func<FlowStep, bool>? skips = null)
  {
    return Count(new[] { step }, used, skips ?? (_ => false));
  }

  private static int Count(IReadOnlyList<FlowStep> steps, LinkEnd used, Func<FlowStep, bool> skips)
  {
    int count = 0;
    foreach (FlowStep step in steps.Where(step => !skips(step)))
    {
      if (step.Uses == used)
      {
        count++;
      }

      count += step.Branches.Sum(branch => Count(branch.Steps, used, skips));
    }

    return count;
  }
}
