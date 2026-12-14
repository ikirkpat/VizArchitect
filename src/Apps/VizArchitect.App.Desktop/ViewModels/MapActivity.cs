using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Runs the slow part of a map action (a level's reload, working out a link's targets, any write
/// to the open system) off the UI thread and says when the map is busy: other map actions wait
/// while <see cref="IsBusy"/>, and the loading bar shows once a busy stretch has gone on longer
/// than <see cref="BarDelay"/>. One per open system, shared by its levels. Used on the UI thread;
/// only the work given to <see cref="RunInBackground{T}"/> and <see cref="WriteInBackground(Action)"/>
/// runs off it.
/// </summary>
public sealed class MapActivity : ObservableObject
{
  /// <summary>How long a map action runs before the loading bar shows.</summary>
  public static readonly TimeSpan BarDelay = TimeSpan.FromMilliseconds(250);

  /// <summary>How long <see cref="ShowBarBeforeHeavyWork"/> waits, so a frame with the bar gets drawn.</summary>
  public static readonly TimeSpan FrameDelay = TimeSpan.FromMilliseconds(30);

  private readonly IBackgroundRunner runner;
  private int runningCount;
  private int busyStretch;
  private bool isBusy;
  private bool isBarShown;

  /// <summary>
  /// Creates the map's activity.
  /// </summary>
  /// <param name="runner">Runs work off the UI thread, and waits out the bar's delay.</param>
  public MapActivity(IBackgroundRunner runner)
  {
    this.runner = runner;
  }

  /// <summary>Whether a map action is running; other map actions wait until it's done.</summary>
  public bool IsBusy
  {
    get => isBusy;
    private set => SetProperty(ref isBusy, value);
  }

  /// <summary>Whether the loading bar shows: a map action has run longer than <see cref="BarDelay"/>.</summary>
  public bool IsBarShown
  {
    get => isBarShown;
    private set => SetProperty(ref isBarShown, value);
  }

  /// <summary>
  /// Runs a map action's slow part, with the map busy until it ends, however it ends.
  /// </summary>
  public async Task Run(Func<Task> work)
  {
    Begin();
    try
    {
      await work();
    }
    finally
    {
      End();
    }
  }

  /// <summary>
  /// Runs work off the UI thread, with the map busy until it ends, and gives its result back on
  /// the calling thread.
  /// </summary>
  public async Task<T> RunInBackground<T>(Func<T> work)
  {
    Begin();
    try
    {
      return await runner.Run(work);
    }
    finally
    {
      End();
    }
  }

  /// <summary>
  /// Raised as a write to the open system starts, so its change's toast shows in this map's window.
  /// </summary>
  public event EventHandler? WriteStarted;

  /// <summary>
  /// Runs a write to the open system off the UI thread, with the map busy until it ends, however it
  /// ends. A rule's refusal comes back as the task's exception, on the calling thread. Screens hear
  /// of the change on the UI thread, through the open system's change event.
  /// </summary>
  public async Task WriteInBackground(Action write)
  {
    WriteStarted?.Invoke(this, EventArgs.Empty);
    Begin();
    try
    {
      await runner.Run(() =>
      {
        write();
        return true;
      });
    }
    finally
    {
      End();
    }
  }

  /// <summary>
  /// Runs an async write to the open system (a save, a note) off the UI thread, with the map busy
  /// until it ends, however it ends.
  /// </summary>
  public async Task WriteInBackground(Func<Task> write)
  {
    WriteStarted?.Invoke(this, EventArgs.Empty);
    Begin();
    try
    {
      await await runner.Run(write);
    }
    finally
    {
      End();
    }
  }

  /// <summary>
  /// Runs a small read off the UI thread without making the map busy, for reads beside the map's
  /// own, such as a level's comment threads, which shouldn't hold up map actions.
  /// </summary>
  public Task<T> RunAside<T>(Func<T> work) => runner.Run(work);

  /// <summary>
  /// Shows the loading bar at once, without waiting out <see cref="BarDelay"/>, and waits
  /// <see cref="FrameDelay"/> so the bar gets drawn before heavy work on the UI thread starts. Call
  /// it inside <see cref="Run"/>, just before work known to be heavy; outside a busy stretch it
  /// does nothing.
  /// </summary>
  public async Task ShowBarBeforeHeavyWork()
  {
    if (!IsBusy)
    {
      return;
    }

    ShowBar();
    await runner.Delay(FrameDelay);
  }

  /// <summary>
  /// Shows the loading bar at once, without waiting out <see cref="BarDelay"/>, for a map action
  /// the user waits on from the start, such as moving code. Call it inside <see cref="Run"/>;
  /// outside a busy stretch it does nothing.
  /// </summary>
  public void ShowBar()
  {
    if (IsBusy)
    {
      IsBarShown = true;
    }
  }

  private void Begin()
  {
    runningCount++;
    if (runningCount > 1)
    {
      return;
    }

    busyStretch++;
    IsBusy = true;
    _ = ShowBarAfterDelay(busyStretch);
  }

  private void End()
  {
    runningCount--;
    if (runningCount > 0)
    {
      return;
    }

    IsBusy = false;
    IsBarShown = false;
  }

  // Shows the bar if the busy stretch that started the delay is still going when it ends.
  private async Task ShowBarAfterDelay(int stretch)
  {
    await runner.Delay(BarDelay);
    if (!IsBusy || stretch != busyStretch)
    {
      return;
    }

    IsBarShown = true;
  }
}
