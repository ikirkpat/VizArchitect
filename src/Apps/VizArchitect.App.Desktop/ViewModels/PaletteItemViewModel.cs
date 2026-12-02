using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One entry of the palette: a kind of item the level shown can hold, to drag onto the map.
/// </summary>
/// <param name="Kind">What it adds.</param>
/// <param name="Label">What it's called, such as "Component" or «class».</param>
/// <param name="CodeKind">For a code item, its language-neutral kind; otherwise null.</param>
public sealed record PaletteItemViewModel(PaletteItemKind Kind, string Label, CodeNodeKind? CodeKind = null);
