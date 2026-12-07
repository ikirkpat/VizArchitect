namespace VizArchitect.Core.Api;

/// <summary>
/// Names one plan of the open system by where its file is: in the system folder's plans folder,
/// by its file name, or anywhere else, by its full path. Two plans can share an ID when only one
/// of them is in the plans folder, so a plan is named by its place rather than its ID.
/// </summary>
/// <param name="PlansFolderFileName">The plan's file name in the plans folder; null for a plan anywhere else.</param>
/// <param name="FilePath">The plan file's full path, for a plan outside the plans folder; null otherwise.</param>
public readonly record struct PlanRef(string? PlansFolderFileName, string? FilePath)
{
  /// <summary>
  /// The plan whose file has this name in the system folder's plans folder.
  /// </summary>
  public static PlanRef ForPlansFolder(string fileName) => new PlanRef(fileName, null);

  /// <summary>
  /// The plan whose file is at this full path, outside the system folder's plans folder.
  /// </summary>
  public static PlanRef ForFile(string fullPath) => new PlanRef(null, fullPath);
}
