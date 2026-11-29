namespace VizArchitect.Domain.Common;

/// <summary>
/// Who owns a box on a code level of the map, compared with the build unit being viewed.
/// </summary>
public enum CodeOwnership
{
  /// <summary>The build unit being viewed, or an owned box on a level above one.</summary>
  Viewed,

  /// <summary>Another build unit of the open system.</summary>
  OtherOwned,

  /// <summary>Outside the open system: an external package.</summary>
  External,
}
