namespace VizArchitect.Core.Api;

/// <summary>
/// How many build units a generation run may read at the same time.
/// </summary>
public static class GenerationLimit
{
  /// <summary>
  /// The fewest build units a run reads at once: a limit below it is refused.
  /// </summary>
  public const int Minimum = 1;
}
