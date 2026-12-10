namespace VizArchitect.Core.Systems;

/// <summary>
/// Where a code item may move: why each node of every build unit and package, and each one's top,
/// refuses it, or null where it may go.
/// </summary>
/// <param name="RefusedReasons">The reason per target; null when the item may go there.</param>
public sealed record CodeMoveTargets(IReadOnlyDictionary<CodeMoveTarget, string?> RefusedReasons);
