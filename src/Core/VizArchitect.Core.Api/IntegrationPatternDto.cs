using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One integration pattern of the built-in catalog, such as "calls": what lines on the map are
/// labeled with.
/// </summary>
/// <param name="Id">The pattern's ID.</param>
/// <param name="Name">The pattern's name, shown as its lines' label.</param>
public readonly record struct IntegrationPatternDto(ItemId Id, string Name);
