using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What one of a generation run's reads is doing right now: which build unit it's reading, how far
/// through the run is, the stage, and, in a stage that goes member by member, the member reached.
/// Several build units are read at once, so reports from different reads come mixed; each read
/// ends with a <see cref="GenerationStage.Finished"/> report.
/// </summary>
/// <param name="BuildUnitName">The name of the build unit being read.</param>
/// <param name="BuildUnitNumber">
/// The read's 1-based number in the run, in the order reads started; no two reads share one, so it
/// tells one read's reports from another's.
/// </param>
/// <param name="BuildUnitsDone">How many of the run's build units are done right now, however they ended.</param>
/// <param name="BuildUnitTotal">How many build units the run has right now; it rises when the run adds one.</param>
/// <param name="Stage">The stage of reading it's in.</param>
/// <param name="MemberName">The member reached, as <c>Type.Member</c>; null when a stage starts.</param>
/// <param name="MemberNumber">The member's 1-based number in the stage; 0 when a stage starts.</param>
/// <param name="MemberTotal">How many members the stage goes through; 0 for a stage with no members.</param>
public sealed record GenerationProgressDto(
  string BuildUnitName,
  int BuildUnitNumber,
  int BuildUnitsDone,
  int BuildUnitTotal,
  GenerationStage Stage,
  string? MemberName,
  int MemberNumber,
  int MemberTotal);
