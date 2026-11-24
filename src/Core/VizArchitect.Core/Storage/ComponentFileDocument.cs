namespace VizArchitect.Core.Storage;

/// <summary>
/// What a component's file, <c>components/&lt;id&gt;.json</c>, holds.
/// </summary>
public sealed record ComponentFileDocument(
  string Id,
  string Name,
  string? Description,
  string SystemId);
