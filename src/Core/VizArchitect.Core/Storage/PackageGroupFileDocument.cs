namespace VizArchitect.Core.Storage;

/// <summary>
/// What a package group's file, <c>package-groups/&lt;id&gt;.json</c>, holds: the group, the names of
/// the packages in it, and the map level it was last changed on.
/// </summary>
/// <param name="Id">The group's ID.</param>
/// <param name="Name">The group's name.</param>
/// <param name="Description">An optional description.</param>
/// <param name="Packages">The names of the packages in the group, as written.</param>
/// <param name="Home">Its home level; null for the system's level.</param>
public sealed record PackageGroupFileDocument(
  string Id,
  string Name,
  string? Description,
  IReadOnlyList<string>? Packages,
  MapLevelKeyFileDocument? Home = null);
