using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Loads a C# project the way <c>dotnet build</c> would, through <see cref="MSBuildWorkspace"/>,
/// which runs MSBuild from the installed .NET SDK in its own build host process.
/// </summary>
internal sealed class ProjectLoader
{
  private const string NoCompilationProblem = "MSBuild gave no compilation for it.";

  /// <summary>
  /// Opens the project and its referenced projects, and compiles it in memory.
  /// </summary>
  public async Task<LoadedProject> Load(string projectFilePath)
  {
    using MSBuildWorkspace workspace = MSBuildWorkspace.Create();
    try
    {
      Project project = await workspace.OpenProjectAsync(projectFilePath);
      string? failure = FirstFailure(workspace, projectFilePath);
      if (failure is not null)
      {
        return LoadedProject.WithProblem(failure);
      }

      Compilation? compilation = await project.GetCompilationAsync();
      if (compilation is null)
      {
        return LoadedProject.WithProblem(NoCompilationProblem);
      }

      return new LoadedProject(project, compilation, null);
    }
    catch (Exception exception) when (exception is InvalidOperationException or IOException or InvalidDataException)
    {
      return LoadedProject.WithProblem(exception.Message);
    }
  }

  // Only a failure about the project itself stops the read; warnings about other projects don't.
  private static string? FirstFailure(MSBuildWorkspace workspace, string projectFilePath)
  {
    WorkspaceDiagnostic? failure = workspace.Diagnostics.FirstOrDefault(
      diagnostic => diagnostic.Kind == WorkspaceDiagnosticKind.Failure
        && diagnostic.Message.Contains(projectFilePath, StringComparison.Ordinal));

    return failure?.Message;
  }
}
