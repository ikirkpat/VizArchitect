namespace VizArchitect.CodePort;

/// <summary>
/// What a language adapter found in one project: its public nodes, the links between them (with
/// calls through hidden members credited to the public callers), the other projects it references
/// and the packages it touches. When <see cref="Problem"/> is set, nothing else is filled.
/// </summary>
/// <param name="Nodes">The project's public nodes.</param>
/// <param name="Links">The links found that start in the project's nodes.</param>
/// <param name="ProjectReferences">
/// The full paths of the projects it references: a project file, or a project's folder for a
/// language whose projects are folders.
/// </param>
/// <param name="Packages">The packages it uses, each with only the nodes it touches.</param>
/// <param name="Problem">Why the code couldn't be read, written for the user, or null.</param>
/// <param name="Flows">The flow of each public member with code, or null when the adapter reads no flows.</param>
public sealed record CodeReadResult(
  IReadOnlyList<CodeNodeInfo> Nodes,
  IReadOnlyList<CodeLinkInfo> Links,
  IReadOnlyList<string> ProjectReferences,
  IReadOnlyList<CodePackageInfo> Packages,
  string? Problem,
  IReadOnlyList<CodeFlowInfo>? Flows = null)
{
  /// <summary>
  /// A result that says why the code couldn't be read, with nothing else in it.
  /// </summary>
  public static CodeReadResult WithProblem(string problem)
  {
    return new CodeReadResult(
      Array.Empty<CodeNodeInfo>(),
      Array.Empty<CodeLinkInfo>(),
      Array.Empty<string>(),
      Array.Empty<CodePackageInfo>(),
      problem);
  }
}
