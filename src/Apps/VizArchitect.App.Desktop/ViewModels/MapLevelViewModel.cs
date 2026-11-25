using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.Core.Editing;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One level of the map: its boxes, the selected box, and its right-click menus. Each level of
/// the map (System, Component, and later ones) derives from this.
/// </summary>
/// <remarks>
/// A level reloads its boxes whenever the open system changes.
/// </remarks>
public abstract partial class MapLevelViewModel : ObservableObject
{
  [ObservableProperty]
  private MapBoxViewModel? selectedBox;

  /// <summary>
  /// Creates a level of the open system's map.
  /// </summary>
  protected MapLevelViewModel(OpenSystem openSystem)
  {
    OpenSystem = openSystem;
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public OpenSystem OpenSystem { get; }

  /// <summary>
  /// One box per item on this level.
  /// </summary>
  public ObservableCollection<MapBoxViewModel> Boxes { get; } = new ObservableCollection<MapBoxViewModel>();

  /// <summary>
  /// The entries of the menu shown when empty space on this level is right-clicked.
  /// </summary>
  public abstract IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <summary>
  /// The entries of the menu shown when a box on this level is right-clicked.
  /// </summary>
  public abstract IReadOnlyList<MapMenuItemViewModel> BoxMenuItems { get; }

  /// <summary>
  /// What's shown on the level while it has no boxes: how to add one.
  /// </summary>
  public abstract string EmptyHint { get; }

  /// <summary>
  /// Whether the level has no boxes, so its <see cref="EmptyHint"/> is shown.
  /// </summary>
  public bool IsEmpty => Boxes.Count == 0;

  /// <summary>
  /// How far down the map this level is: 0 for the System level, one more for each level below.
  /// </summary>
  public abstract int Depth { get; }

  /// <summary>
  /// Opens a box's item to show the level below it, if it has one. Run by a double-click and the
  /// box menu's Open.
  /// </summary>
  public abstract IRelayCommand<MapBoxViewModel?> OpenBoxCommand { get; }

  /// <summary>
  /// Removes the selected item, asking first. Bound to the Delete and Backspace keys.
  /// </summary>
  public abstract IAsyncRelayCommand RemoveSelectedCommand { get; }

  /// <summary>
  /// Rebuilds the boxes from the open system.
  /// </summary>
  /// <param name="change">The change just applied, or null. Read to keep a box's spot through an ID change.</param>
  protected abstract void Reload(ISystemChange? change);

  /// <summary>
  /// Called when the selected box changes, so commands that need a selection can update.
  /// </summary>
  protected abstract void OnSelectionChanged();

  /// <summary>
  /// Replaces the boxes with new ones, keeping the selection on the box with the same key.
  /// </summary>
  protected void ReplaceBoxes(IEnumerable<MapBoxViewModel> boxes)
  {
    string? selectedKey = SelectedBox?.Key;

    Boxes.Clear();
    foreach (MapBoxViewModel box in boxes)
    {
      Boxes.Add(box);
    }

    SelectedBox = Boxes.FirstOrDefault(box => box.Key == selectedKey);
    OnPropertyChanged(nameof(IsEmpty));
  }

  partial void OnSelectedBoxChanged(MapBoxViewModel? value) => OnSelectionChanged();

  private void OnOpenSystemChanged(object? sender, SystemChangedEventArgs args) => Reload(args.Change);
}
