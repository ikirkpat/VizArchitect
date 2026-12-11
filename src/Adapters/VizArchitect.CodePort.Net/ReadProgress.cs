using Microsoft.CodeAnalysis;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Reports one read's progress: each stage as it starts and, in a stage that goes member by member,
/// each shown member as it's reached, numbered within the stage.
/// </summary>
internal sealed class ReadProgress
{
  private readonly IProgress<CodeReadProgress> progress;
  private readonly int memberTotal;
  private GenerationStage stage = GenerationStage.LoadingProject;
  private int memberNumber;

  /// <summary>
  /// Creates the reporter for a project with this many shown members.
  /// </summary>
  /// <param name="progress">Where reports go.</param>
  /// <param name="memberTotal">How many shown members each member-by-member stage goes through.</param>
  public ReadProgress(IProgress<CodeReadProgress> progress, int memberTotal)
  {
    this.progress = progress;
    this.memberTotal = memberTotal;
  }

  /// <summary>
  /// Reports that a member-by-member stage has started, with the member total.
  /// </summary>
  public void StartStage(GenerationStage started)
  {
    stage = started;
    memberNumber = 0;
    progress.Report(CodeReadProgress.StageStarted(started, memberTotal));
  }

  /// <summary>
  /// Reports that a stage with no members (such as finding inheritance) has started.
  /// </summary>
  public void StartStageWithoutMembers(GenerationStage started)
  {
    stage = started;
    memberNumber = 0;
    progress.Report(CodeReadProgress.StageStarted(started, 0));
  }

  /// <summary>
  /// Reports that the current stage has reached this shown member.
  /// </summary>
  public void Reached(ISymbol member)
  {
    memberNumber++;
    string name = NodeNames.ProgressNameOf(member);
    progress.Report(CodeReadProgress.MemberReached(stage, name, memberNumber, memberTotal));
  }
}
