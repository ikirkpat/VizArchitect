using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What a build unit's file, <c>build-units/&lt;component-id&gt;.&lt;id&gt;.json</c>, holds: the
/// build unit and the links that start at it. Files saved before links existed have no
/// <c>integrations</c>.
/// </summary>
public sealed record BuildUnitFileDocument(
  string Id,
  string Name,
  string? Description,
  string? CodePath,
  string ComponentId,
  IReadOnlyList<IntegrationFileDocument>? Integrations = null);
