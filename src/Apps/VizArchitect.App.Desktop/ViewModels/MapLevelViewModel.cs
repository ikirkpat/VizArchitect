using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One level of the map: its boxes, the lines between them, the selected box, and its right-click
/// menus. Each level of
/// the map (System, Component, and later ones) derives from this.
/// </summary>
/// <remarks>
/// A level reloads its boxes whenever the open system changes.
/// </remarks>
public abstract partial class MapLevelViewModel : ObservableObject
{
  [ObservableProperty]
  private MapBoxViewModel? selectedBox;

  [ObservableProperty]
  private LinkingViewModel? linking;

  [ObservableProperty]
  private MapLineViewModel? selectedLine;

  /// <summary>
  /// Creates a level of the open system's map.
  /// </summary>
  protected MapLevelViewModel(IOpenSystem openSystem)
  {
    OpenSystem = openSystem;
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <summary>
  /// The system shown.
  /// </summary>
  public IOpenSystem OpenSystem { get; }

  /// <summary>
  /// Raised when the user asks for a change to how this level is shown that only the map can make,
  /// such as fitting every box in view.
  /// </summary>
  public event EventHandler<MapViewRequest>? ViewRequested;

  /// <summary>
  /// One box per item on this level.
  /// </summary>
  public ObservableCollection<MapBoxViewModel> Boxes { get; } = new ObservableCollection<MapBoxViewModel>();

  /// <summary>
  /// One line per link between the items on this level.
  /// </summary>
  public ObservableCollection<MapLineViewModel> Lines { get; } = new ObservableCollection<MapLineViewModel>();

  /// <summary>
  /// The entries of the menu shown when empty space on this level is right-clicked.
  /// </summary>
  public abstract IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <summary>
  /// The entries of the menu shown when a box on this level is right-clicked.
  /// </summary>
  public abstract IReadOnlyList<MapMenuItemViewModel> BoxMenuItems { get; }

  /// <summary>
  /// The entries of the menu shown when a line on this level is right-clicked. None on levels
  /// without lines.
  /// </summary>
  public virtual IReadOnlyList<MapMenuItemViewModel> LineMenuItems { get; } = Array.Empty<MapMenuItemViewModel>();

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
  /// The source points a box's item has: where links can start from. None on levels whose items
  /// can't be linked.
  /// </summary>
  public virtual IReadOnlyList<SourcePointDto> SourcePointsOf(MapBoxViewModel box) => Array.Empty<SourcePointDto>();

  /// <summary>
  /// Starts drawing a link from a box's source point: selects the box and asks Core what each other
  /// box can make of it. Does nothing on levels whose items can't be linked.
  /// </summary>
  public virtual void StartLinking(MapBoxViewModel box, SourcePointDto sourcePoint)
  {
  }

  /// <summary>
  /// Finishes the link being drawn on a box: links to it if it can be the target, cancels if it
  /// can't, and keeps linking if it's the link's own source. Does nothing when no link is being
  /// drawn.
  /// </summary>
  public virtual Task FinishLinkingOn(MapBoxViewModel box) => Task.CompletedTask;

  /// <summary>
  /// Finishes the link being drawn on empty space: asks for a new item there and links to it, or
  /// makes nothing if the user backs out. Does nothing when no link is being drawn.
  /// </summary>
  public virtual Task FinishLinkingInEmptySpace() => Task.CompletedTask;

  /// <summary>
  /// Asks the map to zoom and pan so every box on this level is in view.
  /// </summary>
  public void RequestFitToView() => ViewRequested?.Invoke(this, MapViewRequest.FitToView);

  /// <summary>
  /// Asks the map to lay every box on this level out again, then fit them all in view.
  /// </summary>
  public void RequestResetLayout() => ViewRequested?.Invoke(this, MapViewRequest.ResetLayout);

  /// <summary>
  /// Stops drawing a link without making anything. The source stays selected.
  /// </summary>
  public void CancelLinking() => Linking = null;

  /// <summary>
  /// Rebuilds the boxes from the open system.
  /// </summary>
  /// <param name="idChange">The item whose ID just changed, or null. Read to keep its box's spot.</param>
  protected abstract void Reload(ItemIdChange? idChange);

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

  /// <summary>
  /// Replaces the lines with new ones, keeping the selection on the line for the same link.
  /// </summary>
  protected void ReplaceLines(IEnumerable<MapLineViewModel> lines)
  {
    IntegrationRef? selectedLink = SelectedLine?.Link;

    Lines.Clear();
    foreach (MapLineViewModel line in lines)
    {
      Lines.Add(line);
    }

    SelectedLine = Lines.FirstOrDefault(line => line.Link == selectedLink);
  }

  // One thing is selected at a time: a box or a line.
  partial void OnSelectedBoxChanged(MapBoxViewModel? value)
  {
    if (value is not null)
    {
      SelectedLine = null;
    }

    OnSelectionChanged();
  }

  partial void OnSelectedLineChanged(MapLineViewModel? value)
  {
    if (value is not null)
    {
      SelectedBox = null;
    }

    OnSelectionChanged();
  }

  // Commands that need a selection also wait until no link is being drawn.
  partial void OnLinkingChanged(LinkingViewModel? value) => OnSelectionChanged();

  // Any change to the system ends a link being drawn: what Core said it could reach may no longer
  // hold.
  private void OnOpenSystemChanged(object? sender, OpenSystemChangedEventArgs args)
  {
    CancelLinking();
    Reload(args.IdChange);
  }
}
