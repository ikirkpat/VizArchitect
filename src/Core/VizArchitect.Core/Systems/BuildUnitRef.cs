using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// Names one build unit in the system: its component's ID and its own ID, which is unique only
/// within that component.
/// </summary>
/// <param name="ComponentId">The ID of the component the build unit is in.</param>
/// <param name="BuildUnitId">The build unit's ID.</param>
public sealed record BuildUnitRef(ItemId ComponentId, ItemId BuildUnitId);
