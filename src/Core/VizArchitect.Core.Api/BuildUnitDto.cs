using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// One build unit of a component.
/// </summary>
/// <param name="Id">The build unit's ID, unique within its component.</param>
/// <param name="Name">The build unit's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="CodePath">Where its code is, inside the code location, or null.</param>
/// <param name="ComponentId">The ID of the component it belongs to.</param>
/// <param name="LanguageAdapterId">The language adapter that reads its code, or null.</param>
public sealed record BuildUnitDto(
  ItemId Id,
  string Name,
  string? Description,
  CodePath? CodePath,
  ItemId ComponentId,
  ItemId? LanguageAdapterId);
