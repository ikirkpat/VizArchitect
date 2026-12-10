using CommunityToolkit.Mvvm.Input;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The map's cut code item, shared by every level: which box is marked cut, and where Core says it
/// may go, worked out in the background.
/// </summary>
public partial class SystemMapViewModel
{
  private CodeCut? cut;

  /// <summary>
  /// The code item cut for a move, until it's pasted, another is cut, Esc is pressed or the plan
  /// closes; null when nothing is cut. Screen state, never saved.
  /// </summary>
  public CodeCut? Cut
  {
    get => cut;
    private set
    {
      CodeBoxRef? previousNode = cut?.Node;
      cut = value;
      OnPropertyChanged();
      ClearCutCommand.NotifyCanExecuteChanged();
      PasteCutCommand.NotifyCanExecuteChanged();
      if (previousNode != value?.Node)
      {
        MarkCutOnLevels();
      }
    }
  }

  /// <summary>
  /// Makes a code item the cut item, in place of any other, and starts working out where it may go.
  /// </summary>
  public void CutCode(CodeBoxRef node, string name)
  {
    CodeCut started = new CodeCut(node, name, null);
    Cut = started;
    _ = FillCutTargets(started);
  }

  // The level's view of what's cut, for a level made after the cut.
  private CodeBoxRef? CutNode => Cut?.Node;

  // Ctrl+X: cuts the selected code item on a code level; does nothing anywhere else.
  [RelayCommand]
  private void CutSelected()
  {
    if (Level is CodeLevelViewModel codeLevel && codeLevel.CutCommand.CanExecute(null))
    {
      codeLevel.CutCommand.Execute(null);
    }
  }

  // Ctrl+V: pastes the cut item on a code level, into the selected box or the level's scope. Only
  // while something is cut, so Ctrl+V otherwise still reaches a text box.
  [RelayCommand(CanExecute = nameof(IsSomethingCut))]
  private async Task PasteCut()
  {
    if (Level is CodeLevelViewModel codeLevel && codeLevel.PasteCommand.CanExecute(null))
    {
      await codeLevel.PasteCommand.ExecuteAsync(null);
    }
  }

  // Esc: nothing is cut any more. Only while something is cut, so Esc otherwise still reaches the
  // map, which uses it to stop linking.
  [RelayCommand(CanExecute = nameof(IsSomethingCut))]
  private void ClearCut() => Cut = null;

  private bool IsSomethingCut() => Cut is not null;

  // The plan closing ends the cut; any other change makes where it may go stale, so it's worked
  // out again.
  private void FollowCutChange()
  {
    if (Cut is null)
    {
      return;
    }

    if (OpenSystem.OpenPlanId is null)
    {
      Cut = null;
      return;
    }

    CodeCut stale = Cut with { Targets = null };
    Cut = stale;
    _ = FillCutTargets(stale);
  }

  // Asks Core where the item may go, off the UI thread, and keeps the answer only if the item is
  // still cut and nothing changed meanwhile. An item Core can't move any more stops being cut.
  private async Task FillCutTargets(CodeCut started)
  {
    CodeMoveTargetsDto targets;
    try
    {
      targets = await Activity.RunInBackground(() => OpenSystem.CodeMoveTargetsFor(started.Node));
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

  private void MarkCutOnLevels()
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.CutNode = CutNode;
    }
  }
}
