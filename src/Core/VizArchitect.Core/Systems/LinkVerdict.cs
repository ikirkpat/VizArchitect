using VizArchitect.Core.Systems.Integrations;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Whether a build unit can be the target of a link being drawn: the pair it would be linked
/// through, or why it can't. Exactly one is set.
/// </summary>
public sealed class LinkVerdict
{
  private LinkVerdict(PatternPair? pair, string? refusedReason)
  {
    Pair = pair;
    RefusedReason = refusedReason;
  }

  /// <summary>The pair it would be linked through, or null when it's refused.</summary>
  public PatternPair? Pair { get; }

  /// <summary>Why it can't be the target, written for the user, or null when it can.</summary>
  public string? RefusedReason { get; }

  /// <summary>It can be the target, through this pair.</summary>
  public static LinkVerdict Allowed(PatternPair pair) => new LinkVerdict(pair, null);

  /// <summary>It can't be the target, for this reason.</summary>
  public static LinkVerdict Refused(string reason) => new LinkVerdict(null, reason);
}
