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
  /// Every member the flow uses, once each.
  /// </summary>
  public static IReadOnlyList<LinkEnd> UsedBy(MethodFlow flow)
  {
    return StepsIn(flow.Steps).Select(step => step.Uses).OfType<LinkEnd>().Distinct().ToList();
  }

  private static IEnumerable<FlowStep> StepsIn(IReadOnlyList<FlowStep> steps)
  {
    return steps.SelectMany(step => new[] { step }.Concat(step.Branches.SelectMany(branch => StepsIn(branch.Steps))));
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
