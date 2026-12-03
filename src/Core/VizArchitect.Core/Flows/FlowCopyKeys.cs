using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Flows;

/// <summary>
/// The keys that tie together every copy of the same thing in a method flow: a member (every use
/// of it, the arrow back to it and the top), a step of a member's code (in each place that member
/// is expanded), and a type (each class box of it). Selecting one copy highlights the others.
/// </summary>
public static class FlowCopyKeys
{
  private const string MemberPrefix = "member:";
  private const string StepPrefix = "step:";
  private const string TypePrefix = "type:";
  private const string Separator = "|";

  /// <summary>The key of a member.</summary>
  public static string OfMember(CodeBoxKey member) => MemberPrefix + TextOf(member);

  /// <summary>The key of a step of a member's code.</summary>
  public static string OfStep(FlowStepKey step) => StepPrefix + TextOf(step.Member) + Separator + step.Key;

  /// <summary>The key of a type's class boxes.</summary>
  public static string OfType(CodeBoxKey type) => TypePrefix + TextOf(type);

  private static string TextOf(CodeBoxKey box)
  {
    return OwnerText(box.Owner) + Separator + box.Key?.Value;
  }

  private static string OwnerText(CodeOwner owner)
  {
    if (owner.PackageKey is not null)
    {
      return owner.PackageKey;
    }

    return owner.ComponentId?.Value + Separator + owner.BuildUnitId?.Value;
  }
}
