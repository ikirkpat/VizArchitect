using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a generation run is doing right now: which build unit it's reading and how far through the
/// run that is, the stage, and, in a stage that goes member by member, the member reached.
/// </summary>
/// <param name="BuildUnitName">The name of the build unit being read.</param>
/// <param name="BuildUnitNumber">Its 1-based number in the run.</param>
/// <param name="BuildUnitTotal">How many build units the run has right now; it rises when the run adds one.</param>
/// <param name="Stage">The stage of reading it's in.</param>
/// <param name="MemberName">The member reached, as <c>Type.Member</c>; null when a stage starts.</param>
/// <param name="MemberNumber">The member's 1-based number in the stage; 0 when a stage starts.</param>
/// <param name="MemberTotal">How many members the stage goes through; 0 for a stage with no members.</param>
public sealed record GenerationProgressDto(
  string BuildUnitName,
  int BuildUnitNumber,
  int BuildUnitTotal,
  GenerationStage Stage,
  string? MemberName,
  int MemberNumber,
  int MemberTotal);
