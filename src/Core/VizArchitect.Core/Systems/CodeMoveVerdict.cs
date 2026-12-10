namespace VizArchitect.Core.Systems;

/// <summary>
/// The verdict on a code item's move to one parent: why it's refused, or the "package reference"
/// links between build units it would add and leave unused.
/// </summary>
/// <param name="RefusedReason">Why the move is refused; null when it's allowed.</param>
/// <param name="LinksAdded">The links the move would add; empty when it's refused.</param>
/// <param name="LinksUnused">The saved links no code would use after it; empty when it's refused.</param>
public sealed record CodeMoveVerdict(
  string? RefusedReason,
  IReadOnlyList<Integration> LinksAdded,
  IReadOnlyList<Integration> LinksUnused)
{
  /// <summary>A move refused for this reason.</summary>
  public static CodeMoveVerdict Refused(string reason) => new CodeMoveVerdict(reason, Array.Empty<Integration>(), Array.Empty<Integration>());

  /// <summary>An allowed move that adds and leaves unused these links.</summary>
  public static CodeMoveVerdict Allowed(IReadOnlyList<Integration> linksAdded, IReadOnlyList<Integration> linksUnused)
  {
    return new CodeMoveVerdict(null, linksAdded, linksUnused);
  }
}
