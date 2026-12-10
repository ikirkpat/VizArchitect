namespace VizArchitect.Core.Systems;

/// <summary>
/// A code link into or out of a code item being moved, or anything inside it, with which of its
/// ends move along.
/// </summary>
/// <param name="Link">The link, as it is before the move.</param>
/// <param name="IsSourceInside">Whether its source is the moved item or inside it.</param>
/// <param name="IsTargetInside">Whether its target is the moved item or inside it.</param>
public sealed record CodeMoveLink(Integration Link, bool IsSourceInside, bool IsTargetInside);
