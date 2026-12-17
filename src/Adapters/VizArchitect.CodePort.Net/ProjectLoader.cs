using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Loads a C# project the way <c>dotnet build</c> would, through <see cref="MSBuildWorkspace"/>,
/// which runs MSBuild from the installed .NET SDK in its own build host process, except that
/// warnings are never treated as errors.
/// </summary>
internal sealed class ProjectLoader
{
  private const string NoCompilationProblem = "MSBuild gave no compilation for it.";

  // Reading code never produces a build, so warnings the project treats as errors (its own,
  // MSBuild's, NuGet's or analyzers') stay warnings: only errors that stop compiling stop a read.
  private static readonly Dictionary<string, string> KeepWarningsAsWarnings = new Dictionary<string, string>
  {
    ["TreatWarningsAsErrors"] = "false",
    ["WarningsAsErrors"] = string.Empty,
    ["MSBuildTreatWarningsAsErrors"] = "false",
    ["MSBuildWarningsAsErrors"] = string.Empty,
    ["CodeAnalysisTreatWarningsAsErrors"] = "false",
  };

  /// <summary>
  /// Opens the project and its referenced projects, and compiles it in memory. As soon as the
  /// project is open, reports the projects it references, if any.
  /// </summary>
  /// <exception cref="OperationCanceledException"><paramref name="cancel"/> was set while loading.</exception>
  public async Task<LoadedProject> Load(string projectFilePath, IProgress<CodeReadProgress> progress, CancellationToken cancel)
  {
    using MSBuildWorkspace workspace = MSBuildWorkspace.Create(KeepWarningsAsWarnings);
    try
    {
      Project project = await workspace.OpenProjectAsync(projectFilePath, cancellationToken: cancel);
      ReportProjectsFound(project, progress);
      string? failure = FirstFailure(workspace, projectFilePath);
      if (failure is not null && DidNotReachCompiling(project))
      {
        return LoadedProject.WithProblem(failure);
      }

      Compilation? compilation = await project.GetCompilationAsync(cancel);
      if (compilation is null)
      {
        return LoadedProject.WithProblem(NoCompilationProblem);
      }

      return new LoadedProject(project, compilation, null);
    }
    // Loading calls into Roslyn and MSBuild, whose failure types aren't documented (a missing build
    // host throws a plain Exception, and no dotnet to start it a Win32Exception), so every failure
    // but cancellation becomes the load's problem rather than ending the caller's command.
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      return LoadedProject.WithProblem(exception.Message);
    }
  }

  private static void ReportProjectsFound(Project project, IProgress<CodeReadProgress> progress)
  {
    IReadOnlyList<string> references = TargetResolver.ProjectReferencesOf(project);
    if (references.Count == 0)
    {
      return;
    }

    CodeReadProgress found = CodeReadProgress.ProjectsFound(references);
    progress.Report(found);
  }

  // The workspace reports MSBuild's warnings about a project as failures too, so a failure only
  // stops the read when MSBuild never got as far as compiling: then it resolved no references, not
  // even the framework's, and nothing in the code could compile.
  private static bool DidNotReachCompiling(Project project) => !project.MetadataReferences.Any();

  // The first failure about the project itself; failures about other projects don't stop the read.
  private static string? FirstFailure(MSBuildWorkspace workspace, string projectFilePath)
  {
    WorkspaceDiagnostic? failure = workspace.Diagnostics.FirstOrDefault(
      diagnostic => diagnostic.Kind == WorkspaceDiagnosticKind.Failure
        && diagnostic.Message.Contains(projectFilePath, StringComparison.Ordinal));

    return failure?.Message;
  }
}
