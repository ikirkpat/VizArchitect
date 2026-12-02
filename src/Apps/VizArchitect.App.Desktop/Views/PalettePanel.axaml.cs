using Avalonia.Controls;
using Avalonia.Input;
using VizArchitect.App.Desktop.Map;
using VizArchitect.App.Desktop.ViewModels;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The palette, docked above the map while a plan is open: the kinds of item the level shown can
/// hold, to drag onto the map.
/// </summary>
public partial class PalettePanel : UserControl
{
  /// <summary>The name of the list of palette entries.</summary>
  public const string PaletteItemsName = "PaletteItems";

  /// <summary>The style class on each palette entry's box, as set in the XAML.</summary>
  public const string PaletteItemClass = "paletteItem";

  /// <summary>
  /// Creates the panel.
  /// </summary>
  public PalettePanel()
  {
    InitializeComponent();
  }

  // Pressing an entry starts dragging it; the map takes it where it's dropped.
  private async void OnItemPressed(object? sender, PointerPressedEventArgs args)
  {
    if (sender is not Control { DataContext: PaletteItemViewModel item })
    {
      return;
    }

    DataTransfer data = new DataTransfer();
    data.Add(DataTransferItem.Create(PaletteDragFormat.Item, item));
    await DragDrop.DoDragDropAsync(args, data, DragDropEffects.Copy);
  }
}
