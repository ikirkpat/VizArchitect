using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// A project MSBuild loaded, with its compilation, or why it couldn't be loaded.
/// </summary>
/// <param name="Project">The project, or null when it couldn't be loaded.</param>
/// <param name="Compilation">Its compilation, or null when it couldn't be loaded.</param>
/// <param name="Problem">Why it couldn't be loaded, or null.</param>
internal sealed record LoadedProject(Project? Project, Compilation? Compilation, string? Problem)
{
  public static LoadedProject WithProblem(string problem) => new LoadedProject(null, null, problem);
}
