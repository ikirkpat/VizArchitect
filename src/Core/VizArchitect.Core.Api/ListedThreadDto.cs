namespace VizArchitect.Core.Api;

/// <summary>
/// A thread in the open plan's comments list: the thread, the names of what it's on, and the map
/// view it shows in.
/// </summary>
/// <param name="Thread">The thread.</param>
/// <param name="Targets">The nodes and lines its comment is on that are found in the plan now, named; empty for an inside comment.</param>
/// <param name="InsideName">For an inside comment on a node, that node's name; null otherwise.</param>
/// <param name="ShowsIn">The map view its comment marker is drawn in: its first target's place, the node an inside comment is inside, or the world view.</param>
public sealed record ListedThreadDto(
  ThreadDto Thread,
  IReadOnlyList<NamedTargetDto> Targets,
  string? InsideName,
  ThreadViewRef ShowsIn)
{
  /// <inheritdoc />
  public bool Equals(ListedThreadDto? other)
  {
    if (other is null)
    {
      return false;
    }

    return Thread == other.Thread && Targets.SequenceEqual(other.Targets) && InsideName == other.InsideName && ShowsIn == other.ShowsIn;
  }

  /// <inheritdoc />
  public override int GetHashCode() => HashCode.Combine(Thread, InsideName, ShowsIn);
}
