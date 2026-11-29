namespace VizArchitect.Core.Api;

/// <summary>
/// Why a code line is marked: its far end isn't in the other build unit's code as it was last
/// generated.
/// </summary>
/// <param name="BuildUnit">The other build unit.</param>
/// <param name="BuildUnitName">Its name, or its ID when it's gone.</param>
/// <param name="LastGeneratedAt">When its code was last generated; null if it never was.</param>
/// <param name="CanRefresh">Whether it can be refreshed: false when it's gone.</param>
public sealed record MismatchDto(
  BuildUnitRef BuildUnit,
  string BuildUnitName,
  DateTimeOffset? LastGeneratedAt,
  bool CanRefresh);
