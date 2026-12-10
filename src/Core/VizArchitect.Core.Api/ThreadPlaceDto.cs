namespace VizArchitect.Core.Api;

/// <summary>
/// Where a thread's comment was made: on nodes and lines, inside a scope, or inside the world view.
/// </summary>
/// <param name="Targets">The nodes and lines an on-node comment is on; empty for an inside comment.</param>
/// <param name="Inside">The scope an inside comment is about; null otherwise.</param>
/// <param name="IsInsideWorld">Whether it's an inside comment on the world view.</param>
public sealed record ThreadPlaceDto(IReadOnlyList<NoteTargetRef> Targets, PlanItemRef? Inside, bool IsInsideWorld)
{
  /// <summary>
  /// An on-node comment on these nodes and lines.
  /// </summary>
  public static ThreadPlaceDto OnItems(IReadOnlyList<NoteTargetRef> targets) => new ThreadPlaceDto(targets, null, false);

  /// <summary>
  /// An inside comment about the scope's contents.
  /// </summary>
  public static ThreadPlaceDto InsideOf(PlanItemRef scope) => new ThreadPlaceDto(Array.Empty<NoteTargetRef>(), scope, false);

  /// <summary>
  /// An inside comment on the world view.
  /// </summary>
  public static ThreadPlaceDto InsideWorld() => new ThreadPlaceDto(Array.Empty<NoteTargetRef>(), null, true);

  /// <inheritdoc />
  public bool Equals(ThreadPlaceDto? other)
  {
    if (other is null)
    {
      return false;
    }

    return Targets.SequenceEqual(other.Targets) && Inside == other.Inside && IsInsideWorld == other.IsInsideWorld;
  }

  /// <inheritdoc />
  public override int GetHashCode() => HashCode.Combine(Targets.Count, Inside, IsInsideWorld);
}
