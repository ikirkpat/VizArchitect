namespace VizArchitect.Core.Api;

/// <summary>
/// One node or line a comment is on.
/// </summary>
/// <param name="Item">The node; null for a line.</param>
/// <param name="Line">The line; null for a node.</param>
public readonly record struct NoteTargetRef(PlanItemRef? Item, NoteLineRef? Line)
{
  /// <summary>
  /// A node: any box the map draws.
  /// </summary>
  public static NoteTargetRef ForItem(PlanItemRef item) => new NoteTargetRef(item, null);

  /// <summary>
  /// A line between two boxes.
  /// </summary>
  public static NoteTargetRef ForLine(NoteLineRef line) => new NoteTargetRef(null, line);
}
