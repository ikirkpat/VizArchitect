using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The one code item cut for a move, shared by every window of the system open: cut in one window,
/// it's marked cut and can be pasted in all of them, and Esc in any of them clears it. Where it may
/// go is worked out in the background. Screen state, never saved.
/// </summary>
public sealed partial class SharedCodeCut : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private MapActivity? lastActivity;

  /// <summary>
  /// The code item cut, until it's pasted, another is cut, Esc is pressed or the plan closes; null
  /// when nothing is cut.
  /// </summary>
  [ObservableProperty]
  private CodeCut? cut;

  /// <summary>
  /// Creates the cut for a system just opened, with nothing cut.
  /// </summary>
  public SharedCodeCut(IOpenSystem openSystem)
  {
    this.openSystem = openSystem;
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// Makes a code item the cut item, in place of any other, and starts working out where it may
  /// go, in the background of the map it was cut on.
  /// </summary>
  public void Start(CodeBoxRef node, string name, MapActivity activity)
  {
    lastActivity = activity;
    CodeCut started = new CodeCut(node, name, null);
    Cut = started;
    _ = FillTargets(started, activity);
  }

  /// <summary>
  /// Nothing is cut any more.
  /// </summary>
  public void Clear() => Cut = null;

  /// <summary>
  /// Stops following the system, which is closing.
  /// </summary>
  public void Close() => openSystem.Changed -= OnOpenSystemChanged;

  // The plan closing ends the cut; any other change makes where it may go stale, so it's worked
  // out again, once for every window.
  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    if (Cut is null)
    {
      return;
    }

    if (openSystem.OpenPlanId is null)
    {
      Cut = null;
      return;
    }

    CodeCut stale = Cut with { Targets = null };
    Cut = stale;
    if (lastActivity is not null)
    {
      _ = FillTargets(stale, lastActivity);
    }
  }

  // Asks Core where the item may go, off the UI thread, and keeps the answer only if the item is
  // still cut and nothing changed meanwhile. An item Core can't move any more stops being cut.
  private async Task FillTargets(CodeCut started, MapActivity activity)
  {
    CodeMoveTargetsDto targets;
    try
    {
      targets = await activity.RunInBackground(() => openSystem.CodeMoveTargetsFor(started.Node));
    }
    catch (DomainRuleException)
    {
      if (ReferenceEquals(Cut, started))
      {
        Cut = null;
      }

      return;
    }

    if (ReferenceEquals(Cut, started))
    {
      Cut = started with { Targets = targets };
    }
  }
}
