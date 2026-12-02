using VizArchitect.Core.Planning.Entries;

namespace VizArchitect.Core.Planning;

/// <summary>
/// A plan entry that no longer lines up with the actual state, and why. It's left out of the shown
/// system until the planner edits or reverts it.
/// </summary>
/// <param name="Entry">The entry.</param>
/// <param name="Reason">Why it can't be applied: Core's own message.</param>
public sealed record PlanFlag(PlanEntry Entry, string Reason);
