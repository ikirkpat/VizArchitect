using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A dialog that asks only for an item's new ID and name: a component, a build unit or an external
/// system. Everything else about the item stays as it is.
/// </summary>
public abstract partial class RenameDialogViewModel : RuleCheckedDialogViewModel
{
  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string name;

  /// <summary>
  /// Creates the dialog with its title and the item's ID and name.
  /// </summary>
  protected RenameDialogViewModel(string title, string idText, string name)
  {
    Title = title;
    this.idText = idText;
    this.name = name;
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title { get; }
}
