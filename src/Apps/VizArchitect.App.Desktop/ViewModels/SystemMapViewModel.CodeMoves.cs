using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The map's view of the cut code item, which every window of the system shares: which box its
/// levels mark cut, and pasting it here.
/// </summary>
public partial class SystemMapViewModel
{
  private readonly SharedCodeCut codeCut;
  private readonly bool ownsCodeCut;
  private CodeBoxRef? markedCutNode;

  /// <summary>
  /// The code item cut for a move, in this window or another, until it's pasted, another is cut,
  /// Esc is pressed or the plan closes; null when nothing is cut. Screen state, never saved.
  /// </summary>
  public CodeCut? Cut => codeCut.Cut;

  /// <summary>
  /// Makes a code item the cut item, in place of any other, in every window, and starts working out
  /// where it may go.
  /// </summary>
  public void CutCode(CodeBoxRef node, string name) => codeCut.Start(node, name, Activity);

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

  // Esc: nothing is cut any more, in any window. Only while something is cut, so Esc otherwise
  // still reaches the map, which uses it to stop linking.
  [RelayCommand(CanExecute = nameof(IsSomethingCut))]
  private void ClearCut() => ClearCutEverywhere();

  // A paste, or Esc: nothing is cut in any window.
  private void ClearCutEverywhere() => codeCut.Clear();

  private bool IsSomethingCut() => Cut is not null;

  // The cut changed, in this window or another: the commands follow it, and the levels mark the
  // box cut now.
  private void OnCodeCutChanged(object? sender, PropertyChangedEventArgs args)
  {
    OnPropertyChanged(nameof(Cut));
    ClearCutCommand.NotifyCanExecuteChanged();
    PasteCutCommand.NotifyCanExecuteChanged();
    if (markedCutNode != CutNode)
    {
      markedCutNode = CutNode;
      MarkCutOnLevels();
    }
  }

  private void MarkCutOnLevels()
  {
    foreach (MapLevelViewModel keptLevel in KeptLevels())
    {
      keptLevel.CutNode = CutNode;
    }
  }

  // Stops following the shared cut, and closes it if it's this map's own.
  private void LetGoOfCodeCut()
  {
    codeCut.PropertyChanged -= OnCodeCutChanged;
    if (ownsCodeCut)
    {
      codeCut.Close();
    }
  }
}
