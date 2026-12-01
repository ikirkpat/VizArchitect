namespace VizArchitect.Core.Editing;

/// <summary>
/// Tells the time, so the edit lock's limits can be tested without waiting.
/// </summary>
public interface IClock
{
  /// <summary>The time now.</summary>
  DateTimeOffset Now { get; }
}
