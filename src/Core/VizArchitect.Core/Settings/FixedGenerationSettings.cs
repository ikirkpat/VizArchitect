using VizArchitect.Core.Api;

namespace VizArchitect.Core.Settings;

/// <summary>
/// Generation settings fixed when they're made, for when no settings file is used.
/// </summary>
public sealed class FixedGenerationSettings : IGenerationSettings
{
  private readonly int buildUnitsAtOnce;

  /// <summary>
  /// Makes the settings.
  /// </summary>
  /// <param name="buildUnitsAtOnce">How many build units a run reads at once: 1 or more.</param>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  public FixedGenerationSettings(int buildUnitsAtOnce = JsonGenerationSettings.DefaultBuildUnitsAtOnce)
  {
    ArgumentOutOfRangeException.ThrowIfLessThan(buildUnitsAtOnce, GenerationLimit.Minimum);

    this.buildUnitsAtOnce = buildUnitsAtOnce;
  }

  /// <inheritdoc />
  public Task<int> BuildUnitsAtOnce() => Task.FromResult(buildUnitsAtOnce);
}
