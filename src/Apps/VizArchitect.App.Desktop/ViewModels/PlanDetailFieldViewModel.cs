using CommunityToolkit.Mvvm.ComponentModel;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One detail field of a planned code item in the details panel, such as a method's return type.
/// </summary>
public partial class PlanDetailFieldViewModel : ObservableObject
{
  [ObservableProperty]
  private string value;

  /// <summary>
  /// Creates the field.
  /// </summary>
  /// <param name="name">Its name, its key in the item's details.</param>
  /// <param name="label">What the user sees.</param>
  /// <param name="isList">Whether it holds a list, one value per line.</param>
  /// <param name="value">What it holds now.</param>
  public PlanDetailFieldViewModel(string name, string label, bool isList, string value)
  {
    Name = name;
    Label = label;
    IsList = isList;
    this.value = value;
  }

  /// <summary>Its name, its key in the item's details.</summary>
  public string Name { get; }

  /// <summary>What the user sees.</summary>
  public string Label { get; }

  /// <summary>Whether it holds a list, one value per line.</summary>
  public bool IsList { get; }
}
