namespace VizArchitect.Core.Storage;

/// <summary>
/// What an external system's file, <c>external-systems/&lt;id&gt;.json</c>, holds: the external
/// system, its owner system's ID, and the links that start at it.
/// </summary>
public sealed record ExternalSystemFileDocument(
  string Id,
  string Name,
  string? Description,
  string SystemId,
  IReadOnlyList<SystemLinkFileDocument>? Integrations = null);
