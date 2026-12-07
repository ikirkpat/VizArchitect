using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// How a plan file is named. A plan is saved as <c>plans/&lt;plan-id&gt;.vap</c> in its system
/// folder unless it was put somewhere else, and names its system's file, so opening a plan file can
/// open its system.
/// </summary>
public static class PlanFileFormat
{
  /// <summary>
  /// The plan file's extension, short for "VizArchitect Plan".
  /// </summary>
  public const string Extension = ".vap";

  /// <summary>
  /// The plan file a place names: a path ending in <c>.vap</c> is that file; any other path is a
  /// folder, and the file is <c>&lt;id&gt;.vap</c> in it.
  /// </summary>
  public static string FileFor(string place, ItemId id)
  {
    if (IsPlanFile(place))
    {
      return place;
    }

    string fileName = id.Value + Extension;
    return Path.Combine(place, fileName);
  }

  /// <summary>
  /// Whether a path names a plan file: it ends in <c>.vap</c>, ignoring capital letters.
  /// </summary>
  public static bool IsPlanFile(string path) => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
}
