namespace VizArchitect.Domain.Common;

/// <summary>
/// Where a system's code location is kept.
/// </summary>
public enum CodeLocationSource
{
  /// <summary>On this machine only, as a full path.</summary>
  Machine,

  /// <summary>In the system folder, as a path relative to it, shared with everyone.</summary>
  Shared,
}
