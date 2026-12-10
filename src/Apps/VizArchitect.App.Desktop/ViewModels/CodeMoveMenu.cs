using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The move items of a code level's box menu: Cut picks a code item to move under the open plan.
/// The cut itself is the map's, shared by every level.
/// </summary>
public sealed class CodeMoveMenu
{
  private static readonly IReadOnlyList<MapMenuItemViewModel> NoItems = Array.Empty<MapMenuItemViewModel>();

  private readonly IOpenSystem openSystem;
  private readonly Func<CodeCut?> currentCut;
  private readonly Action<CodeBoxRef, string> startCut;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="currentCut">The map's cut item, if any.</param>
  /// <param name="startCut">Makes a code item the map's cut item: its box and its name.</param>
  public CodeMoveMenu(IOpenSystem openSystem, Func<CodeCut?> currentCut, Action<CodeBoxRef, string> startCut)
  {
    this.openSystem = openSystem;
    this.currentCut = currentCut;
    this.startCut = startCut;
  }

  /// <summary>
  /// The map's cut item, if any.
  /// </summary>
  public CodeCut? CurrentCut => currentCut();

  /// <summary>
  /// Cut for a code item's box, grayed out with no plan open; nothing for any other box.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> ItemsFor(MapBoxViewModel? box)
  {
    if (box is null || !CanMove(box))
    {
      return NoItems;
    }

    RelayCommand cut = new RelayCommand(() => Cut(box), () => openSystem.OpenPlanId is not null);
    return new[] { new MapMenuItemViewModel(MapText.Cut, cut) };
  }

  /// <summary>
  /// Makes the box's code item the map's cut item. Does nothing for a box that isn't a code item's.
  /// </summary>
  public void Cut(MapBoxViewModel box)
  {
    if (!CanMove(box))
    {
      return;
    }

    startCut(box.Node!.Value, box.Name);
  }

  /// <summary>
  /// Whether the box is a code item's, which can be moved: not a build unit's or package's.
  /// </summary>
  public static bool CanMove(MapBoxViewModel box) => box.Node?.Key is not null;
}
