namespace VizArchitect.Domain.Common;

/// <summary>
/// What a save does with the code artifacts in a system's old place when where they're saved
/// changes.
/// </summary>
public enum CodeArtifactsCarryOver
{
  /// <summary>Moves them to the new place, replacing what's there.</summary>
  Move,

  /// <summary>Deletes them from the old place.</summary>
  Delete,

  /// <summary>Leaves them where they are.</summary>
  Leave,
}
