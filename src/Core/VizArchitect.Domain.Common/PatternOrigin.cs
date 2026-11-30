namespace VizArchitect.Domain.Common;

/// <summary>
/// Where a pattern's links come from. Core says which; it decides who may make them.
/// </summary>
public enum PatternOrigin
{
  /// <summary>Its links are made: by hand, or found in code.</summary>
  Explicit,

  /// <summary>
  /// Its links are never made. Its lines appear only when links of other patterns roll up into it.
  /// </summary>
  RollUpOnly,
}
