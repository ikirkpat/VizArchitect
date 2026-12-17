namespace VizArchitect.Domain.Common;

/// <summary>
/// One part of reading a build unit's code, in the order a language adapter goes through them. Used
/// to show what a generation run is doing right now.
/// </summary>
public enum GenerationStage
{
  /// <summary>The build unit's project is loaded and compiled; no member is known yet.</summary>
  LoadingProject,

  /// <summary>Its types and members are read, member by member.</summary>
  ReadingMembers,

  /// <summary>The calls between members are found, member by member.</summary>
  FindingCalls,

  /// <summary>Inheritance and implementations are found, type by type, with no member reported.</summary>
  FindingInheritance,

  /// <summary>Each member's method flow is read, member by member.</summary>
  ReadingMethodFlows,

  /// <summary>The build unit's read has ended, however it ended; nothing more comes for it.</summary>
  Finished,
}
