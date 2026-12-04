using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Picks the member a planned member use uses: searches the whole system as the text is typed,
/// listing only code items, and keeps the one picked.
/// </summary>
public partial class FlowUsesPicker : ObservableObject
{
  private readonly IOpenSystem openSystem;

  [ObservableProperty]
  private string searchText = string.Empty;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(Picked))]
  private FoundItemDto? selectedResult;

  /// <summary>
  /// Creates the picker for an open system.
  /// </summary>
  public FlowUsesPicker(IOpenSystem openSystem)
  {
    this.openSystem = openSystem;
  }

  /// <summary>The code items whose name has the search text in it.</summary>
  public ObservableCollection<FoundItemDto> Results { get; } = new ObservableCollection<FoundItemDto>();

  /// <summary>The code item picked, or null with none picked.</summary>
  public CodeBoxRef? Picked => SelectedResult?.Box;

  /// <summary>
  /// Lists the code items anywhere in the system whose name has <paramref name="text"/> in it.
  /// </summary>
  public void Search(string text)
  {
    Results.Clear();
    foreach (FoundItemDto found in openSystem.Find(new FindRequest(text, null, true)).Where(found => found.Box?.Key is not null))
    {
      Results.Add(found);
    }
  }

  /// <summary>
  /// Empties the search, its results and what's picked.
  /// </summary>
  public void Clear()
  {
    SearchText = string.Empty;
    SelectedResult = null;
    Results.Clear();
  }

  partial void OnSearchTextChanged(string value) => Search(value);
}
