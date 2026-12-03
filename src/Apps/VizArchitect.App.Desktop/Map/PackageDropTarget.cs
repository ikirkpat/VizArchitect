namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// Where a drag of packages takes them: into the group whose box has <paramref name="GroupKey"/>,
/// or out of every group when it's null.
/// </summary>
/// <param name="GroupKey">The key of the group's box, or null to leave their groups.</param>
public sealed record PackageDropTarget(string? GroupKey);
