namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// One node or line a comment is on, named as the plan named it when the comment was written.
/// </summary>
public sealed record NoteTarget
{
  private NoteTarget(PlanItemRef? item, NoteLine? line)
  {
    Item = item;
    Line = line;
  }

  /// <summary>The node; null for a line.</summary>
  public PlanItemRef? Item { get; }

  /// <summary>The line; null for a node.</summary>
  public NoteLine? Line { get; }

  /// <summary>
  /// A node: any box the map draws.
  /// </summary>
  public static NoteTarget ForItem(PlanItemRef item) => new NoteTarget(item, null);

  /// <summary>
  /// A line between two boxes.
  /// </summary>
  public static NoteTarget ForLine(NoteLine line) => new NoteTarget(null, line);
}
