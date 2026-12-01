using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Turns a full path a language adapter reported into a path inside the system's code location.
/// </summary>
internal static class CodeLocationPaths
{
  private const string ParentFolder = "..";

  /// <summary>
  /// The path inside the code location for this full path, or null when it's outside it.
  /// </summary>
  /// <param name="codeLocation">The full path of the code location in use.</param>
  /// <param name="fullPath">The full path to place.</param>
  public static CodePath? Inside(string codeLocation, string fullPath)
  {
    string relativePath = Path.GetRelativePath(codeLocation, fullPath);
    if (!IsInsideCodeLocation(relativePath))
    {
      return null;
    }

    return CodePath.Parse(relativePath);
  }

  private static bool IsInsideCodeLocation(string relativePath)
  {
    if (Path.IsPathRooted(relativePath) || relativePath == ParentFolder)
    {
      return false;
    }

    string parentPrefix = ParentFolder + Path.DirectorySeparatorChar;
    return !relativePath.StartsWith(parentPrefix, StringComparison.Ordinal);
  }
}
