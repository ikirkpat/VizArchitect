using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort;

/// <summary>
/// What a language adapter is doing right now while it reads one project: a stage it has just
/// started, a member it has just reached in a stage that goes member by member, or the projects the
/// code references, found while the project loads.
/// </summary>
/// <param name="Stage">The stage it's in.</param>
/// <param name="MemberName">The member reached, as <c>Type.Member</c>; null when a stage starts.</param>
/// <param name="MemberNumber">The member's 1-based number in the stage; 0 when a stage starts.</param>
/// <param name="MemberTotal">How many members the stage goes through; 0 for a stage with no members.</param>
/// <param name="ProjectPaths">
/// The full paths of the projects the code references, as far as the adapter knows them while the
/// project loads; the result's <see cref="CodeReadResult.ProjectReferences"/> holds them all. Null
/// except on a projects-found report.
/// </param>
public sealed record CodeReadProgress(
  GenerationStage Stage,
  string? MemberName,
  int MemberNumber,
  int MemberTotal,
  IReadOnlyList<string>? ProjectPaths = null)
{
  /// <summary>
  /// A stage has started.
  /// </summary>
  /// <param name="stage">The stage.</param>
  /// <param name="memberTotal">How many members it goes through; 0 for a stage with no members.</param>
  public static CodeReadProgress StageStarted(GenerationStage stage, int memberTotal)
  {
    return new CodeReadProgress(stage, null, 0, memberTotal);
  }

  /// <summary>
  /// A member has been reached in a stage that goes member by member.
  /// </summary>
  /// <param name="stage">The stage.</param>
  /// <param name="memberName">The member, as <c>Type.Member</c>.</param>
  /// <param name="memberNumber">Its 1-based number in the stage.</param>
  /// <param name="memberTotal">How many members the stage goes through.</param>
  public static CodeReadProgress MemberReached(GenerationStage stage, string memberName, int memberNumber, int memberTotal)
  {
    return new CodeReadProgress(stage, memberName, memberNumber, memberTotal);
  }

  /// <summary>
  /// The projects the code references have been found, while the project loads. An adapter reports
  /// it at most once per read, as soon as it knows them, so Core can start reading them early.
  /// </summary>
  /// <param name="projectPaths">The full paths of the projects referenced.</param>
  public static CodeReadProgress ProjectsFound(IReadOnlyList<string> projectPaths)
  {
    return new CodeReadProgress(GenerationStage.LoadingProject, null, 0, 0, projectPaths);
  }
}
