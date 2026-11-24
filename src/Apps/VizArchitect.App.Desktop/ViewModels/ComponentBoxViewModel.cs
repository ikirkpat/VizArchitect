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
  public ComponentBoxViewModel(Component component)
  {
    ComponentId = component.Id;
    Name = component.Name;
    Description = component.Description;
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
  /// The name shown in the box.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// The component's description, if any.
  /// </summary>
  public string? Description { get; }
}
