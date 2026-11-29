namespace VizArchitect.Domain.Common;

/// <summary>
/// How a build unit's code is grouped on the map, below the build unit.
/// </summary>
public enum CodeGrouping
{
  /// <summary>By namespace, then type, then member.</summary>
  Namespace,

  /// <summary>By folder, then file, then type, then member.</summary>
  Folder,
}
