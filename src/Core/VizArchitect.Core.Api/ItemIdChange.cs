using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// An item whose ID just changed. Screens use it to keep the item's box where it was.
/// </summary>
/// <param name="Kind">What kind of item it is.</param>
/// <param name="ComponentId">
/// For a build unit, the ID of the component it belongs to; null for a component, the open system or
/// an external system.
/// </param>
/// <param name="PreviousId">The item's ID before the change.</param>
/// <param name="Id">The item's ID now.</param>
public readonly record struct ItemIdChange(ItemKind Kind, ItemId? ComponentId, ItemId PreviousId, ItemId Id);
