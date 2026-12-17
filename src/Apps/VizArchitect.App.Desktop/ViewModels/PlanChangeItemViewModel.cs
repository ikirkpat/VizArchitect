using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One line in the plan's change list: the entry it stands for (the last of a folded run), how the
/// plan changes it, the path of the entries above it when the view mode writes one, and the lines
/// inside it. Clicking it goes to the item on the map, the way a Find result does.
/// </summary>
public sealed partial class PlanChangeItemViewModel : ObservableObject
{
  private readonly Action<PlanChangeDto, OpenWay> jump;
  private readonly Func<PlanChangeDto, Task> revert;
  private readonly Func<bool> canRevert;
  private readonly PlanChangeExpansion expansion;

  [ObservableProperty]
  private bool isExpanded;

  /// <summary>
  /// Shows one line of the change list, and the lines inside it.
  /// </summary>
  /// <param name="line">The line, as the view mode laid it out.</param>
  /// <param name="jump">Shows an entry's level with its box selected, the way given.</param>
  /// <param name="revert">Reverts an entry's change and those inside it.</param>
  /// <param name="canRevert">Whether reverting is on: not while another app holds the edit lock.</param>
  /// <param name="expansion">Which entries are open, and keeps what the user opens or closes.</param>
  public PlanChangeItemViewModel(
    PlanChangeLine line,
    Action<PlanChangeDto, OpenWay> jump,
    Func<PlanChangeDto, Task> revert,
    Func<bool> canRevert,
    PlanChangeExpansion expansion)
  {
    Change = line.Change;
    Path = line.Path;
    this.jump = jump;
    this.revert = revert;
    this.canRevert = canRevert;
    this.expansion = expansion;
    IsExpanded = expansion.IsExpanded(Change);
    Children = line.Children.Select(child => new PlanChangeItemViewModel(child, jump, revert, canRevert, expansion)).ToList();
  }

  /// <summary>The entry it stands for, as Core gave it.</summary>
  public PlanChangeDto Change { get; }

  /// <summary>Its name as planned.</summary>
  public string Name => Change.Name;

  /// <summary>What kind of item it is, such as «component» or «class».</summary>
  public string KindLabel => Change.KindLabel;

  /// <summary>How the map colors it.</summary>
  public PlanLook PlanLook => PlanLooks.Of(Change.Status);

  /// <summary>Its statuses, such as "Renamed, Moved"; null when the plan leaves it unchanged.</summary>
  public string? PlanStatusText => PlanStatusLabel.Of(Change.Status);

  /// <summary>What a rename or move was from, such as "renamed from Sales"; null otherwise.</summary>
  public string? What => Change.What;

  /// <summary>Whether <see cref="What"/> shows.</summary>
  public bool HasWhat => What is not null;

  /// <summary>Why its change can't be applied as planned; null when it can.</summary>
  public string? Problem => Change.Status.Problem;

  /// <summary>Whether <see cref="Problem"/> shows.</summary>
  public bool HasProblem => Problem is not null;

  /// <summary>
  /// The names of the entries it stands in for or sits under, such as "Endpoints/Classrooms/";
  /// null when it has none.
  /// </summary>
  public string? Path { get; }

  /// <summary>Whether <see cref="Path"/> shows.</summary>
  public bool HasPath => Path is not null;

  /// <summary>The lines inside it.</summary>
  public IReadOnlyList<PlanChangeItemViewModel> Children { get; }

  partial void OnIsExpandedChanged(bool value)
  {
    expansion.Note(Change.Item, value);
  }

  [RelayCommand]
  private void Jump()
  {
    jump(Change, OpenWay.InPlace);
  }

  [RelayCommand]
  private void JumpIn(OpenWay way)
  {
    jump(Change, way);
  }

  [RelayCommand(CanExecute = nameof(CanRevert))]
  private Task Revert() => revert(Change);

  private bool CanRevert() => canRevert();
}
