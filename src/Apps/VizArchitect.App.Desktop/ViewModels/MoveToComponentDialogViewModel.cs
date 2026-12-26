using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Move to Component…: searches the system's components by part of a name, as View → Find does,
/// and moves the build units it was opened with into the one the user picks. A refusal shows in
/// the dialog, which stays open.
/// </summary>
public partial class MoveToComponentDialogViewModel : RuleCheckedDialogViewModel
{
  private static readonly IReadOnlyList<ItemKind> ComponentsOnly = new[] { ItemKind.Component };

  private readonly IOpenSystem openSystem;
  private readonly IReadOnlyList<BuildUnitRef> buildUnits;
  private readonly RegionMoves? regionMoves;

  [ObservableProperty]
  private string searchText = string.Empty;

  [ObservableProperty]
  private FoundItemViewModel? selectedResult;

  /// <summary>
  /// Creates the dialog for moving <paramref name="buildUnits"/>.
  /// </summary>
  /// <param name="openSystem">The system searched and changed.</param>
  /// <param name="buildUnits">The build units to move.</param>
  /// <param name="regionMoves">Asks before a build unit leaves its region; null never asks.</param>
  public MoveToComponentDialogViewModel(IOpenSystem openSystem, IReadOnlyList<BuildUnitRef> buildUnits, RegionMoves? regionMoves = null)
  {
    this.regionMoves = regionMoves;
    this.openSystem = openSystem;
    this.buildUnits = buildUnits;
  }

  /// <summary>The build units the dialog moves.</summary>
  public IReadOnlyList<BuildUnitRef> BuildUnits => buildUnits;

  /// <summary>The components found, in the order Core gives them.</summary>
  public ObservableCollection<FoundItemViewModel> Results { get; } = new ObservableCollection<FoundItemViewModel>();

  /// <inheritdoc />
  /// <exception cref="DomainRuleException">No component is picked, or Core refuses the move.</exception>
  protected override void Accept()
  {
    if (SelectedResult?.Item.ItemId is not ItemId toComponentId)
    {
      throw new DomainRuleException(DialogText.PickAComponentReason);
    }

    openSystem.MoveBuildUnits(buildUnits, toComponentId);
  }

  /// <inheritdoc />
  protected override async Task<bool> IsReadyToAccept()
  {
    if (regionMoves is null || SelectedResult?.Item.ItemId is not ItemId toComponentId)
    {
      return true;
    }

    List<CodeBoxRef> nodes = buildUnits
      .Select(buildUnit => CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id)))
      .ToList();
    return await regionMoves.ConfirmDrops(nodes, CodeBoxRef.ForOwner(CodeOwnerRef.ForComponent(toComponentId)));
  }

  partial void OnSearchTextChanged(string value) => RefreshResults();

  // Searches again and selects the first component, so Enter picks it straight away.
  private void RefreshResults()
  {
    FindRequest request = new FindRequest(SearchText, null, true, Kinds: ComponentsOnly);
    IReadOnlyList<FoundItemDto> found = openSystem.Find(request);

    Results.Clear();
    foreach (FoundItemDto item in found)
    {
      Results.Add(new FoundItemViewModel(item));
    }

    SelectedResult = Results.FirstOrDefault();
  }
}
