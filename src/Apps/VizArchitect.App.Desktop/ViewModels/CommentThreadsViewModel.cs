using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A level's comment threads: each thread on nodes and lines matched to the boxes and lines the
/// level draws, the inside threads of what it looks into, and which markers are open. Threads are
/// read from Core in the background (without making the map busy) after each reload of the level
/// and each note write, and matched
/// again whenever the drawn boxes and lines change. Shown only while a plan is open.
/// </summary>
public sealed class CommentThreadsViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<ThreadViewRef> view;
  private readonly Func<IReadOnlyList<MapBoxViewModel>> drawnBoxes;
  private readonly Func<IReadOnlyList<MapLineViewModel>> drawnLines;
  private readonly Func<MapBoxViewModel, NoteTargetRef?> targetOfBox;
  private readonly Func<MapLineViewModel, NoteTargetRef?> targetOfLine;
  private readonly HashSet<string> openAnchors = new HashSet<string>();
  private Dictionary<string, CommentThreadViewModel> threadViews = new Dictionary<string, CommentThreadViewModel>();
  private IReadOnlyList<ThreadDto> read = Array.Empty<ThreadDto>();
  private int readNumber;

  /// <summary>
  /// Creates a level's threads, with none read yet.
  /// </summary>
  /// <param name="openSystem">Reads the threads, and writes replies.</param>
  /// <param name="dialogs">Shows a refused or failed reply.</param>
  /// <param name="activity">Runs the read in the background.</param>
  /// <param name="view">What the level looks into.</param>
  /// <param name="drawnBoxes">The boxes the level draws now, outer ones first.</param>
  /// <param name="drawnLines">The lines the level draws now.</param>
  /// <param name="targetOfBox">What a comment on a box is on.</param>
  /// <param name="targetOfLine">What a comment on a line is on.</param>
  public CommentThreadsViewModel(
    IOpenSystem openSystem,
    IDialogService dialogs,
    MapActivity activity,
    Func<ThreadViewRef> view,
    Func<IReadOnlyList<MapBoxViewModel>> drawnBoxes,
    Func<IReadOnlyList<MapLineViewModel>> drawnLines,
    Func<MapBoxViewModel, NoteTargetRef?> targetOfBox,
    Func<MapLineViewModel, NoteTargetRef?> targetOfLine)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.view = view;
    this.drawnBoxes = drawnBoxes;
    this.drawnLines = drawnLines;
    this.targetOfBox = targetOfBox;
    this.targetOfLine = targetOfLine;
  }

  /// <summary>The threads on nodes and lines with at least one drawn target, oldest first.</summary>
  public IReadOnlyList<ThreadMatch> Threads { get; private set; } = Array.Empty<ThreadMatch>();

  /// <summary>The inside threads of what the level looks into, oldest first.</summary>
  public IReadOnlyList<CommentThreadViewModel> Inside { get; private set; } = Array.Empty<CommentThreadViewModel>();

  /// <summary>The markers whose threads are shown, by their anchor's key; several can be open.</summary>
  public IReadOnlySet<string> OpenAnchors => openAnchors;

  /// <summary>
  /// The shown threads with these IDs, in the order given; IDs not shown are skipped.
  /// </summary>
  public IReadOnlyList<CommentThreadViewModel> ThreadViewsOf(IEnumerable<string> threadIds)
  {
    return threadIds.Where(threadViews.ContainsKey).Select(id => threadViews[id]).ToList();
  }

  /// <summary>
  /// Opens a marker's threads, or closes them when they're open.
  /// </summary>
  /// <param name="anchor">The marker's anchor key: the box or line it sits on, or the inside marker's key.</param>
  public void Toggle(string anchor)
  {
    if (!openAnchors.Remove(anchor))
    {
      openAnchors.Add(anchor);
    }

    OnPropertyChanged(nameof(OpenAnchors));
  }

  /// <summary>
  /// Reads the level's threads again in the background, without making the map busy, then matches
  /// them to what's drawn. With no plan open there are none to read. A read that finishes after a
  /// newer one started is dropped.
  /// </summary>
  public async Task Reload()
  {
    int number = ++readNumber;
    IReadOnlyList<ThreadDto> threads = Array.Empty<ThreadDto>();
    if (openSystem.OpenPlanId is not null)
    {
      ThreadViewRef shownView = view();
      threads = await activity.RunAside(() => openSystem.ThreadsOn(shownView));
    }

    if (number != readNumber)
    {
      return;
    }

    read = threads;
    Rematch();
  }

  /// <summary>
  /// Matches the threads last read to the boxes and lines drawn now. With no threads left, every
  /// marker is closed.
  /// </summary>
  public void Rematch()
  {
    Dictionary<NoteTargetRef, string> boxKeys = FirstDrawn(drawnBoxes(), targetOfBox, box => box.Key);
    Dictionary<NoteTargetRef, MapLineViewModel> lines = FirstDrawn(drawnLines(), targetOfLine, line => line);
    Threads = read
      .Where(thread => thread.Place.Inside is null && !thread.Place.IsInsideWorld)
      .Select(thread => MatchOf(thread, boxKeys, lines))
      .Where(match => match.BoxKeys.Count > 0 || match.Lines.Count > 0)
      .ToList();
    Dictionary<string, CommentThreadViewModel> previousViews = threadViews;
    Inside = read
      .Where(thread => thread.Place.Inside is not null || thread.Place.IsInsideWorld)
      .Select(thread => ViewOf(thread, previousViews))
      .ToList();
    threadViews = Threads.Select(match => ViewOf(match.Thread, previousViews))
      .Concat(Inside)
      .ToDictionary(view => view.Id);
    if (Threads.Count == 0 && Inside.Count == 0)
    {
      openAnchors.Clear();
    }

    OnPropertyChanged(nameof(Threads));
    OnPropertyChanged(nameof(Inside));
    OnPropertyChanged(nameof(OpenAnchors));
  }

  // A thread's view, kept from the last match while the thread is unchanged, so what's typed in it
  // stays.
  private CommentThreadViewModel ViewOf(ThreadDto thread, Dictionary<string, CommentThreadViewModel> previousViews)
  {
    if (previousViews.TryGetValue(thread.Id, out CommentThreadViewModel? previous) && previous.Thread == thread)
    {
      return previous;
    }

    return new CommentThreadViewModel(thread, openSystem, dialogs);
  }

  // What each target is drawn as: the first drawn copy, so a member a flow uses twice gets its
  // threads once.
  private static Dictionary<NoteTargetRef, T> FirstDrawn<TDrawn, T>(IEnumerable<TDrawn> drawn, Func<TDrawn, NoteTargetRef?> targetOf, Func<TDrawn, T> keyOf)
  {
    Dictionary<NoteTargetRef, T> found = new Dictionary<NoteTargetRef, T>();
    foreach (TDrawn item in drawn)
    {
      if (targetOf(item) is NoteTargetRef target)
      {
        found.TryAdd(target, keyOf(item));
      }
    }

    return found;
  }

  private static ThreadMatch MatchOf(ThreadDto thread, Dictionary<NoteTargetRef, string> boxKeys, Dictionary<NoteTargetRef, MapLineViewModel> lines)
  {
    List<string> matchedBoxes = thread.Place.Targets.Where(boxKeys.ContainsKey).Select(target => boxKeys[target]).ToList();
    List<MapLineViewModel> matchedLines = thread.Place.Targets.Where(lines.ContainsKey).Select(target => lines[target]).ToList();
    return new ThreadMatch(thread, matchedBoxes, matchedLines);
  }
}
