namespace VizArchitect.Core.Api;

/// <summary>
/// One entry of the open plan's change list, a tree that follows the map: an item the plan changes,
/// or one holding a change, with the changes inside it.
/// </summary>
/// <param name="Item">The item, to revert it.</param>
/// <param name="Name">Its name as the plan shows it.</param>
/// <param name="KindLabel">What kind of item it is, such as «component» or «class».</param>
/// <param name="Status">What the plan does to it, and whether that no longer lines up.</param>
/// <param name="What">A short note on the change, such as "renamed from OrderService"; null when there's nothing to add.</param>
/// <param name="Level">The level it's drawn on, to go to it: null for the system's level.</param>
/// <param name="Box">Its box on that level; null for an item whose box is keyed by its ID (a component or build unit), or a link.</param>
/// <param name="Children">The changes inside it.</param>
/// <param name="Follows">The moved code item a link change came with; null for any other change.</param>
/// <param name="IsOwnChange">
/// Whether the plan changes the item itself (its own change, a flag, a link a move took along, or a
/// type whose member changes), rather than only holding changes.
/// </param>
public sealed record PlanChangeDto(
  PlanItemRef Item,
  string Name,
  string KindLabel,
  PlanStatusDto Status,
  string? What,
  CodeScopeRef? Level,
  CodeBoxRef? Box,
  IReadOnlyList<PlanChangeDto> Children,
  PlanItemRef? Follows = null,
  bool IsOwnChange = false);
