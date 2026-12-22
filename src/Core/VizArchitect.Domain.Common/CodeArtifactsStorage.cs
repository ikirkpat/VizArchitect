namespace VizArchitect.Domain.Common;

/// <summary>
/// Where a system's code artifacts are saved: the code-level items below its build units, their
/// method flows and links, its external packages, its package groups, and when its code was last
/// read.
/// </summary>
public enum CodeArtifactsStorage
{
  /// <summary>On each machine, in that machine's code artifacts folder for the system, never shared.</summary>
  Machine,

  /// <summary>In the system folder, shared with everyone who gets it.</summary>
  SystemFiles,
}
