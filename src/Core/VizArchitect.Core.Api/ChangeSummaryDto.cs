using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a change to the open system (or its open plan) just did, for a front end to confirm it in
/// plain words.
/// </summary>
/// <param name="Action">What the change did.</param>
/// <param name="ItemKind">The kind of the items it touched; null when they're of mixed kinds or aren't map items, such as a plan.</param>
/// <param name="ItemNames">The names of the items it touched, in order.</param>
/// <param name="Count">How many items it touched.</param>
/// <param name="TargetName">What the items were put into, taken out of, renamed to or linked to; null when there's none.</param>
/// <param name="PlanId">The plan the change went into; null when it changed the system itself.</param>
/// <param name="PlanTitle">That plan's title; null when it changed the system itself.</param>
/// <param name="RefusedCount">How many items it was asked to change but couldn't.</param>
public sealed record ChangeSummaryDto(
  ChangeAction Action,
  ItemKind? ItemKind,
  IReadOnlyList<string> ItemNames,
  int Count,
  string? TargetName,
  ItemId? PlanId,
  string? PlanTitle,
  int RefusedCount);
