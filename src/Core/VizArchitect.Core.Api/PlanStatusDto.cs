using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What the open plan does to one item, and whether that change no longer lines up.
/// </summary>
/// <param name="Statuses">The item's statuses; <see cref="PlanStatus.Unchanged"/> alone when the plan doesn't touch it.</param>
/// <param name="Problem">Why the plan's change to it no longer lines up (it's flagged), or null.</param>
public readonly record struct PlanStatusDto(IReadOnlyList<PlanStatus> Statuses, string? Problem);
