namespace VizArchitect.Core.Api;

/// <summary>
/// Where a code item may move: a verdict for every code node and every build unit's or package's
/// top it could go to. Reading it changes nothing.
/// </summary>
/// <param name="RefusedReasons">Why each target is refused, by its box; null when the item may go there.</param>
public sealed record CodeMoveTargetsDto(IReadOnlyDictionary<CodeBoxRef, string?> RefusedReasons);
