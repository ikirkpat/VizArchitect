using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Move to Region…: lists the system's regions, narrowed by part of a name, for the user to pick the
/// one some items go in. It only picks: the caller moves them once it closes. A region the items
/// can't go in shows why when it's picked, and the dialog stays open.
/// </summary>
public partial class MoveToRegionDialogViewModel : RuleCheckedDialogViewModel
{
  private readonly IReadOnlyList<RegionChoice> regions;

  [ObservableProperty]
  private string searchText = string.Empty;

  [ObservableProperty]
  private IReadOnlyList<RegionChoice> choices;

  [ObservableProperty]
  private RegionChoice? selectedChoice;

  /// <summary>
  /// Creates the dialog.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="items">The boxes of the items to move.</param>
  public MoveToRegionDialogViewModel(IOpenSystem openSystem, IReadOnlyList<CodeBoxRef> items)
  {
    RegionTargetsDto targets = openSystem.RegionTargetsFor(items);
    regions = openSystem.Current.Regions
      .Select(region => new RegionChoice(region.Id, region.Name, targets.RefusedReasons.GetValueOrDefault(region.Id)))
      .ToList();
    choices = regions;
    selectedChoice = regions.FirstOrDefault();
  }

  /// <inheritdoc />
  /// <exception cref="DomainRuleException">No region is picked, or the items can't go in it.</exception>
  protected override void Accept()
  {
    if (SelectedChoice is null)
    {
      throw new DomainRuleException(DialogText.PickARegionReason);
    }

    if (SelectedChoice.RefusedReason is not null)
    {
      throw new DomainRuleException(SelectedChoice.RefusedReason);
    }
  }

  // Selects the first one found, so Enter picks it straight away.
  partial void OnSearchTextChanged(string value)
  {
    string wanted = value.Trim();
    Choices = regions.Where(region => region.Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase)).ToList();
    SelectedChoice = Choices.FirstOrDefault();
  }
}
