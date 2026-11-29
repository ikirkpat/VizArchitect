using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names one build unit: its component's ID and its own ID, which is unique only within that
/// component.
/// </summary>
/// <param name="ComponentId">The ID of the component it's in.</param>
/// <param name="Id">The build unit's own ID.</param>
public sealed record BuildUnitKey(ItemId ComponentId, ItemId Id);
