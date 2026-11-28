using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A dialog that asks for an item's ID, name and description: a new system, the open system's
/// details, a component, or an external system.
/// </summary>
public abstract partial class ItemDetailsDialogViewModel : RuleCheckedDialogViewModel
{
  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string name;

  [ObservableProperty]
  private string? description;

  /// <summary>
  /// Creates the dialog with its title and what its fields start with.
  /// </summary>
  protected ItemDetailsDialogViewModel(string title, string idText, string name, string? description)
  {
    Title = title;
    this.idText = idText;
    this.name = name;
    this.description = description;
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title { get; }
}
