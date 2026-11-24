namespace VizArchitect.Core.Systems;

/// <summary>
/// A deployable part of a system, made by hand and shown as a box on the System level of the map.
/// </summary>
public sealed class Component
{
  /// <summary>
  /// Creates a component owned by the system with the given ID.
  /// </summary>
  public Component(ItemId id, string name, string? description, ItemId systemId)
  {
    Id = id;
    Name = name;
    Description = description;
    SystemId = systemId;
  }

  /// <summary>
  /// The component's ID, unique within its system. Its file is named after it.
  /// </summary>
  public ItemId Id { get; }

  /// <summary>
  /// The component's name, unique within its system ignoring capital letters.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; }

  /// <summary>
  /// The ID of the system that owns the component.
  /// </summary>
  public ItemId SystemId { get; }
}
