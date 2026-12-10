using VizArchitect.Core.Api;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// A code item's move worked out on one snapshot: kept so the move itself can reuse it while the
/// snapshot is still the current one.
/// </summary>
/// <param name="Node">The item that moves.</param>
/// <param name="ToParent">Where it goes.</param>
/// <param name="Snapshot">The snapshot it was worked out on.</param>
/// <param name="Verdict">The verdict on the move.</param>
internal sealed record MovePreparation(CodeBoxRef Node, CodeBoxRef ToParent, ReadSnapshot Snapshot, CodeMoveVerdict Verdict)
{
  /// <summary>Whether this is the given move, worked out on the given snapshot.</summary>
  public bool IsFor(CodeBoxRef node, CodeBoxRef toParent, ReadSnapshot snapshot)
  {
    return Node == node && ToParent == toParent && ReferenceEquals(Snapshot, snapshot);
  }
}
