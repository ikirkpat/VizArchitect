using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A link from a source integration point on one item to a target integration point on another,
/// following a pattern that pairs the two points. The user makes most by hand; "source reference"
/// links can also be found in code (<see cref="IsFromCode"/>), and "calls", "inherits" and
/// "implements" links come only from code, kept with each build unit's generated contents. A link
/// has no ID or name of its own: it's known by its two ends, two points and pattern.
/// </summary>
/// <param name="Source">The item the link starts at.</param>
/// <param name="SourcePointId">The source integration point it starts from.</param>
/// <param name="Target">The item the link ends at.</param>
/// <param name="TargetPointId">The target integration point it ends at.</param>
/// <param name="PatternId">The pattern it follows.</param>
/// <param name="IsFromCode">Whether it was found in code rather than made by hand.</param>
public sealed record Integration(
  LinkEnd Source,
  ItemId SourcePointId,
  LinkEnd Target,
  ItemId TargetPointId,
  ItemId PatternId,
  bool IsFromCode = false)
{
  /// <summary>
  /// Whether it joins the same ends and points through the same pattern as another link, however
  /// each was made.
  /// </summary>
  public bool IsSameLinkAs(Integration other)
  {
    return this with { IsFromCode = false } == other with { IsFromCode = false };
  }
}
