namespace VizArchitect.Core.Planning.Feedback;

/// <summary>
/// Where a thread's comment was made: on nodes and lines (an on-node comment), inside a scope (an
/// inside comment, made on empty map space while viewing that scope), or inside the world view.
/// </summary>
public sealed record ThreadPlace
{
  private ThreadPlace(IReadOnlyList<NoteTarget> targets, PlanItemRef? inside, bool isInsideWorld)
  {
    Targets = targets;
    Inside = inside;
    IsInsideWorld = isInsideWorld;
  }

  /// <summary>The nodes and lines an on-node comment is on; empty for an inside comment.</summary>
  public IReadOnlyList<NoteTarget> Targets { get; }

  /// <summary>The scope an inside comment is about; null for an on-node comment or the world view.</summary>
  public PlanItemRef? Inside { get; }

  /// <summary>Whether it's an inside comment on the world view.</summary>
  public bool IsInsideWorld { get; }

  /// <summary>
  /// An on-node comment on these nodes and lines.
  /// </summary>
  public static ThreadPlace OnItems(IReadOnlyList<NoteTarget> targets) => new ThreadPlace(targets, null, false);

  /// <summary>
  /// An inside comment about the scope's contents.
  /// </summary>
  public static ThreadPlace InsideOf(PlanItemRef scope) => new ThreadPlace(Array.Empty<NoteTarget>(), scope, false);

  /// <summary>
  /// An inside comment on the world view.
  /// </summary>
  public static ThreadPlace InsideWorld() => new ThreadPlace(Array.Empty<NoteTarget>(), null, true);

  /// <summary>
  /// The same place with only these targets: for an on-node comment, the targets found now.
  /// </summary>
  public ThreadPlace WithTargets(IReadOnlyList<NoteTarget> targets) => new ThreadPlace(targets, Inside, IsInsideWorld);

  /// <inheritdoc />
  public bool Equals(ThreadPlace? other)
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
