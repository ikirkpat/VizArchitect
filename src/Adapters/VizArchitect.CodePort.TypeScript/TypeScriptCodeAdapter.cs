using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// Reads a TypeScript project (a folder, a <c>package.json</c> or a <c>tsconfig.json</c>) by starting
/// the Node reader, which reads it with the TypeScript compiler bundled into it: its exported
/// modules, types and members, links and method flows. Needs Node.js on the machine and the
/// project's packages installed.
/// </summary>
public sealed class TypeScriptCodeAdapter : ICodeAdapter
{
  /// <summary>The problem when the code path isn't there. <c>{0}</c> is the full path.</summary>
  public const string NotFoundFormat = "{0} wasn't found. Check the build unit's code path.";

  /// <summary>
  /// The problem when the code path is a file but not a project. <c>{0}</c> is the full path.
  /// </summary>
  public const string NotAProjectFormat =
    "{0} isn't a TypeScript project. Point the code path at the project's folder, its package.json or its tsconfig.json.";

  /// <summary>
  /// The problem when the code path is a folder with no project in it. <c>{0}</c> is the full path.
  /// </summary>
  public const string NoProjectFormat =
    "{0} holds no TypeScript project: it has no tsconfig.json or package.json. Point the code path at the project's folder.";

  /// <summary>
  /// The problem when the reader couldn't load or read the project. <c>{0}</c> is the project's
  /// folder name, <c>{1}</c> the reason.
  /// </summary>
  public const string CannotLoadFormat =
    "{0} couldn't be loaded: {1} Check that Node.js is installed and the project's packages have been installed (such as with npm install).";

  /// <summary>The problem when Node.js can't be started.</summary>
  public const string NoNodeProblem =
    "Node.js wasn't found. Install Node.js and make sure the node command is on the PATH, then read the code again.";

  private readonly NodeReader reader = new NodeReader();

  /// <summary>The TypeScript adapter's ID, shared with <see cref="TypeScriptPlanningHelp"/>.</summary>
  public static readonly ItemId AdapterId = ItemId.Parse("typescript");

  /// <inheritdoc />
  public ItemId Id { get; } = AdapterId;

  /// <inheritdoc />
  public string Name => "TypeScript";

  /// <inheritdoc />
  public CodeGrouping NaturalGrouping => CodeGrouping.Folder;

  /// <inheritdoc />
  public async Task<CodeReadResult> Read(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    CodeReadProgress loading = CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0);
    progress.Report(loading);

    string? problem = ProjectPath.ProblemWith(projectFilePath);
    if (problem is not null)
    {
      return CodeReadResult.WithProblem(problem);
    }

    return await reader.Run(projectFilePath, progress, cancel);
  }

  /// <summary>
  /// A TypeScript project is its folder: the path itself for a folder, the folder holding it for a
  /// <c>package.json</c> or <c>tsconfig*.json</c>.
  /// </summary>
  public string ProjectOf(string fullPath) => ProjectPath.FolderOf(fullPath);
}
