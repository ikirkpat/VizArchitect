namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// What a TypeScript build unit's code path may point to: a folder, a <c>package.json</c> or a
/// TypeScript project file (<c>tsconfig.json</c>, <c>tsconfig.app.json</c> and so on), where a folder
/// must hold a <c>tsconfig.json</c> or a <c>package.json</c>.
/// </summary>
internal static class ProjectPath
{
  private const string PackageFileName = "package.json";
  private const string ProjectFileName = "tsconfig.json";
  private const string ProjectFilePrefix = "tsconfig";
  private const string JsonExtension = ".json";

  /// <summary>Why this path can't be read as a TypeScript project, written for the user, or null.</summary>
  public static string? ProblemWith(string path)
  {
    if (Directory.Exists(path))
    {
      return ProblemWithFolder(path);
    }

    if (!File.Exists(path))
    {
      return string.Format(TypeScriptCodeAdapter.NotFoundFormat, path);
    }

    if (!IsProjectFile(path))
    {
      return string.Format(TypeScriptCodeAdapter.NotAProjectFormat, path);
    }

    return null;
  }

  /// <summary>
  /// The project's folder: the path itself for a folder, the folder holding it for a
  /// <c>package.json</c> or TypeScript project file. Only works with the path.
  /// </summary>
  public static string FolderOf(string path)
  {
    string trimmed = Path.TrimEndingDirectorySeparator(path);
    if (IsProjectFile(trimmed))
    {
      return Path.GetDirectoryName(trimmed)!;
    }

    return trimmed;
  }

  private static string? ProblemWithFolder(string folder)
  {
    bool hasProjectFile = File.Exists(Path.Combine(folder, ProjectFileName));
    bool hasPackageFile = File.Exists(Path.Combine(folder, PackageFileName));
    if (!hasProjectFile && !hasPackageFile)
    {
      return string.Format(TypeScriptCodeAdapter.NoProjectFormat, folder);
    }

    return null;
  }

  private static bool IsProjectFile(string path)
  {
    string fileName = Path.GetFileName(path);
    if (fileName.Equals(PackageFileName, StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    bool isProjectFile = fileName.StartsWith(ProjectFilePrefix, StringComparison.OrdinalIgnoreCase)
      && fileName.EndsWith(JsonExtension, StringComparison.OrdinalIgnoreCase);
    return isProjectFile;
  }
}
