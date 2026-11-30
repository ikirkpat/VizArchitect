using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One item in View → Find's list: its name, its kind, and the items holding it.
/// </summary>
public sealed class FoundItemViewModel
{
  /// <summary>
  /// Shows an item Core found.
  /// </summary>
  public FoundItemViewModel(FoundItemDto item)
  {
    Item = item;
  }

  /// <summary>The item Core found.</summary>
  public FoundItemDto Item { get; }

  /// <summary>Its name.</summary>
  public string Name => Item.Name;

  /// <summary>What kind of item it is, such as «component» or «class».</summary>
  public string KindLabel => Item.KindLabel;

  /// <summary>The items holding it, from its component down, such as "Orders › Orders API › Shop".</summary>
  public string ContextText => string.Join(DialogText.FindContextSeparator, Item.Context);
}
