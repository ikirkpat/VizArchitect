using VizArchitect.Core.Editing;

namespace VizArchitect.Core.Tests.Fakes;

/// <summary>
/// A heartbeat that beats only when a test calls <see cref="Tick"/>.
/// </summary>
public sealed class FakeHeartbeat : IHeartbeat
{
  private readonly List<Beat> beats = new List<Beat>();

  /// <summary>Whether anything is still beating.</summary>
  public bool IsRunning => beats.Count > 0;

  /// <summary>The interval each running heartbeat asked for.</summary>
  public IReadOnlyList<TimeSpan> Intervals => beats.Select(beat => beat.Interval).ToList();

  /// <inheritdoc />
  public IDisposable Start(TimeSpan interval, Action beat)
  {
    Beat started = new Beat(interval, beat, beats);
    beats.Add(started);
    return started;
  }

  /// <summary>
  /// Beats every running heartbeat once.
  /// </summary>
  public void Tick()
  {
    foreach (Beat beat in beats.ToList())
    {
      beat.Action();
    }
  }

  private sealed class Beat : IDisposable
  {
    private readonly List<Beat> beats;

    public Beat(TimeSpan interval, Action action, List<Beat> beats)
    {
      Interval = interval;
      Action = action;
      this.beats = beats;
    }

    public TimeSpan Interval { get; }

    public Action Action { get; }

    public void Dispose() => beats.Remove(this);
  }
}
