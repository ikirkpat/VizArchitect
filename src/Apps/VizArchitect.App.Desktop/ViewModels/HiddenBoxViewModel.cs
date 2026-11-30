namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A box the user hid on a map level, remembered by the key it's laid out under. Screen state:
/// kept while the system is open, never saved.
/// </summary>
/// <param name="Key">The hidden box's key (<see cref="MapBoxViewModel.Key"/>).</param>
/// <param name="Name">The name the box showed.</param>
/// <param name="KindLabel">The label the box showed above its name, such as «class», or null.</param>
public sealed record HiddenBoxViewModel(string Key, string Name, string? KindLabel)
{
  /// <summary>
  /// The box as listed in the hidden boxes dialog, and what its search matches: its name, then its
  /// kind label if it has one.
  /// </summary>
  public string Text
  {
    get
    {
      if (KindLabel is null)
      {
        return Name;
      }

      return Name + " " + KindLabel;
    }
  }

  /// <summary>
  /// What's remembered about a box when it's hidden.
  /// </summary>
  public static HiddenBoxViewModel Of(MapBoxViewModel box) => new HiddenBoxViewModel(box.Key, box.Name, box.KindLabel);
}
