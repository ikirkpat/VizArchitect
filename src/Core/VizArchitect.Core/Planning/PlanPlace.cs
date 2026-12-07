using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// Where a plan's file is: in its system folder's plans folder, by file name, or anywhere else, by
/// full path. A plan in the plans folder has no full path until its system has a folder, so it's
/// named by file name alone. Two places are the same when they name the same file the same way.
/// </summary>
public sealed record PlanPlace
{
  /// <summary>
  /// The name of the folder inside a system folder that holds its plans.
  /// </summary>
  public const string PlansFolderName = "plans";

  private PlanPlace(string fileName, string? filePath)
  {
    FileName = fileName;
    FilePath = filePath;
  }

  /// <summary>The plan file's name, with its extension.</summary>
  public string FileName { get; }

  /// <summary>The plan file's full path, for a plan outside the plans folder; null otherwise.</summary>
  public string? FilePath { get; }

  /// <summary>Whether the plan's file is in its system folder's plans folder.</summary>
  public bool IsInPlansFolder => FilePath is null;

  /// <summary>
  /// The file with this name in the system folder's plans folder.
  /// </summary>
  public static PlanPlace InPlansFolder(string fileName) => new PlanPlace(fileName, null);

  /// <summary>
  /// The file named after this plan ID in the system folder's plans folder: <c>&lt;id&gt;.vap</c>.
  /// </summary>
  public static PlanPlace InPlansFolderFor(ItemId id)
  {
    string fileName = id.Value + PlanFileFormat.Extension;
    return InPlansFolder(fileName);
  }

  /// <summary>
  /// The file at this full path, outside the system folder's plans folder.
  /// </summary>
  public static PlanPlace AtFile(string fullPath)
  {
    string fileName = Path.GetFileName(fullPath);
    return new PlanPlace(fileName, fullPath);
  }

  /// <summary>
  /// The plan file's full path, for a system whose folder is <paramref name="systemFolder"/>; null
  /// for a plan in the plans folder of a system never saved.
  /// </summary>
  public string? FullPathIn(string? systemFolder)
  {
    if (FilePath is not null)
    {
      return FilePath;
    }

    if (systemFolder is null)
    {
      return null;
    }

    return Path.Combine(systemFolder, PlansFolderName, FileName);
  }

  /// <summary>
  /// Whether the file is named after this plan ID (<c>&lt;id&gt;.vap</c>), ignoring capital letters.
  /// </summary>
  public bool IsNamedAfter(ItemId id)
  {
    string fileName = id.Value + PlanFileFormat.Extension;
    return string.Equals(FileName, fileName, StringComparison.OrdinalIgnoreCase);
  }

  /// <summary>
  /// The same place, with the file renamed after another plan ID: in the same folder, as
  /// <c>&lt;id&gt;.vap</c>.
  /// </summary>
  public PlanPlace RenamedFor(ItemId id)
  {
    if (IsInPlansFolder)
    {
      return InPlansFolderFor(id);
    }

    string folder = Path.GetDirectoryName(FilePath!) ?? string.Empty;
    string fileName = id.Value + PlanFileFormat.Extension;
    string renamed = Path.Combine(folder, fileName);
    return AtFile(renamed);
  }

  /// <summary>
  /// The place, written for a message to the user: the file name for a plan in the plans folder,
  /// or the full path.
  /// </summary>
  public override string ToString() => FilePath ?? FileName;
}
