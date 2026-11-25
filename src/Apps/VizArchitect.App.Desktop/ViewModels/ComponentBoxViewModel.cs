using VizArchitect.Core.Systems;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One component's box on the map.
/// </summary>
public sealed class ComponentBoxViewModel
{
  /// <summary>
  /// Creates the box for a component.
  /// </summary>
  /// <param name="component">The component the box shows.</param>
  /// <param name="previousKey">The box's key before its component's ID just changed, if it did.</param>
  public ComponentBoxViewModel(Component component, string? previousKey = null)
  {
    ComponentId = component.Id;
    Name = component.Name;
    PreviousKey = previousKey;
  }

  /// <summary>
  /// The component's ID.
  /// </summary>
  public ItemId ComponentId { get; }

  /// <summary>
  /// The key the map lays the box out under: the component's ID.
  /// </summary>
  public string Key => ComponentId.Value;

  /// <summary>
  /// The key the box had before its component's ID just changed, or null. The map uses it to keep
  /// the box where it was.
  /// </summary>
  public string? PreviousKey { get; }

  /// <summary>
  /// The name shown in the box.
  /// </summary>
  public string Name { get; }
}
