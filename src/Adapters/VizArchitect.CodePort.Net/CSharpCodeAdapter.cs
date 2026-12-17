using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Reads a C# project (<c>.csproj</c>) with MSBuild and Roslyn: its public namespaces, folders,
/// files, types and members, the calls, inheritance and implementations between them, the projects
/// it references and the package nodes it touches.
/// </summary>
public sealed class CSharpCodeAdapter : ICodeAdapter
{
  /// <summary>The problem when the project file isn't there: {0} is its full path.</summary>
  public const string NotFoundFormat = "There's no project file at {0}.";

  /// <summary>The problem when the file isn't a project file: {0} is its file name.</summary>
  public const string NotAProjectFormat = "{0} isn't a project file. Point the code path at a .csproj file.";

  /// <summary>The problem when the project isn't a C# one: {0} is its file name.</summary>
  public const string NotCSharpFormat = "{0} isn't a C# project. The C# adapter reads .csproj files only.";

  /// <summary>The problem when MSBuild couldn't load the project: {0} is its file name, {1} why.</summary>
  public const string CannotLoadFormat = "{0} couldn't be loaded: {1} Check that the .NET SDK is installed and the project has been restored.";

  private const string CSharpProjectExtension = ".csproj";
  private const string ProjectExtensionSuffix = "proj";

  private readonly ProjectLoader loader = new ProjectLoader();

  /// <summary>The C# adapter's ID, shared with <see cref="CSharpPlanningHelp"/>.</summary>
  public static readonly ItemId AdapterId = ItemId.Parse("csharp");

  /// <inheritdoc />
  public ItemId Id { get; } = AdapterId;

  /// <inheritdoc />
  public string Name => "C#";

  /// <inheritdoc />
  public CodeGrouping NaturalGrouping => CodeGrouping.Namespace;

  /// <inheritdoc />
  public async Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    CodeReadProgress loading = CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0);
    progress.Report(loading);

    string? problem = ProblemWithPath(projectFilePath);
    if (problem is not null)
    {
      return CodeReadResult.WithProblem(problem);
    }

    LoadedProject loaded = await loader.Load(projectFilePath, progress, cancel);
    if (loaded.Problem is not null)
    {
      string fileName = Path.GetFileName(projectFilePath);
      string cannotLoad = string.Format(CannotLoadFormat, fileName, loaded.Problem);
      return CodeReadResult.WithProblem(cannotLoad);
    }

    return ProjectReader.Read(loaded, progress, cancel);
  }

  /// <summary>A C# project is its <c>.csproj</c>, so the path stands for itself.</summary>
  public string ProjectOf(string fullPath) => fullPath;

  private static string? ProblemWithPath(string projectFilePath)
  {
    string fileName = Path.GetFileName(projectFilePath);
    string extension = Path.GetExtension(projectFilePath);

    if (!File.Exists(projectFilePath))
    {
      return string.Format(NotFoundFormat, projectFilePath);
    }

    if (!extension.EndsWith(ProjectExtensionSuffix, StringComparison.OrdinalIgnoreCase))
    {
      return string.Format(NotAProjectFormat, fileName);
    }

    if (!string.Equals(extension, CSharpProjectExtension, StringComparison.OrdinalIgnoreCase))
    {
      return string.Format(NotCSharpFormat, fileName);
    }

    return null;
  }
}
