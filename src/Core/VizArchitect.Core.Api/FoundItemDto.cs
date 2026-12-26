using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// An item View → Find turned up: a component, a build unit, a node of a build unit's code, or a region.
/// </summary>
/// <param name="Name">Its name.</param>
/// <param name="KindLabel">What kind of item it is, such as «component» or «class».</param>
/// <param name="Context">The names of the items holding it, from its component down; for a region, those of the regions around it.</param>
/// <param name="Place">Where it is, from the level being looked at.</param>
/// <param name="Level">The level it's a box on, to open when it's picked: null for the system's level.</param>
/// <param name="ItemId">The component's or build unit's ID, its box's key on its level; null for a code node or region.</param>
/// <param name="Box">The code node's or region's box on its level; null for a component or build unit.</param>
/// <param name="PlanStatus">What the open plan does to it; null with no plan open.</param>
public sealed record FoundItemDto(
  string Name,
  string KindLabel,
  IReadOnlyList<string> Context,
  FoundPlace Place,
  CodeScopeRef? Level,
  ItemId? ItemId,
  CodeBoxRef? Box,
  PlanStatusDto? PlanStatus = null);
