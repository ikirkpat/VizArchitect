namespace VizArchitect.Core.Editing;

/// <summary>
/// The computer's clock.
/// </summary>
public sealed class SystemClock : IClock
{
  /// <inheritdoc />
  public DateTimeOffset Now => DateTimeOffset.Now;
}
