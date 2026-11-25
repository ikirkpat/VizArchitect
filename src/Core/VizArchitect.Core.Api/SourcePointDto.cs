using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A source integration point an item has: where a link can start from.
/// </summary>
/// <param name="Id">The point's ID.</param>
/// <param name="Name">The name shown in its tooltip.</param>
/// <param name="Icon">The icon shown for it.</param>
public readonly record struct SourcePointDto(ItemId Id, string Name, IntegrationIcon Icon);
