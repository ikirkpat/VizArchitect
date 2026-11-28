using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A system the open system talks to.
/// </summary>
/// <param name="Id">The external system's ID.</param>
/// <param name="Name">The external system's name.</param>
/// <param name="Description">An optional description.</param>
public sealed record ExternalSystemDto(ItemId Id, string Name, string? Description);
