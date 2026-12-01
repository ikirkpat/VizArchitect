using VizArchitect.Core.Editing;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// A clock that shows whatever time the test sets, and moves only when told to.
/// </summary>
public sealed class FakeClock : IClock
{
  /// <summary>
  /// Creates a clock showing <paramref name="now"/>.
  /// </summary>
  public FakeClock(DateTimeOffset now)
  {
    Now = now;
  }

  /// <summary>A clock at 10:00 on 30 November 2026, UTC.</summary>
  public static FakeClock AtTen() => new FakeClock(new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero));

  /// <inheritdoc />
  public DateTimeOffset Now { get; private set; }

  /// <summary>
  /// Moves the clock on.
  /// </summary>
  public void Advance(TimeSpan time) => Now += time;
}
