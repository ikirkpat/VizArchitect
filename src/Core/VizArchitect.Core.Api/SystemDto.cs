using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The open system as it is now: its details and its components, each with its build units.
/// </summary>
/// <param name="Id">The system's ID.</param>
/// <param name="Name">The system's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="SharedCodeLocation">
/// The code location shared with the system, as a path relative to its folder, or null.
/// </param>
/// <param name="LastRefreshedAt">When the code was last read, or null if it never has been.</param>
/// <param name="Components">The system's components.</param>
public sealed record SystemDto(
  ItemId Id,
  string Name,
  string? Description,
  string? SharedCodeLocation,
  DateTimeOffset? LastRefreshedAt,
  IReadOnlyList<ComponentDto> Components);
