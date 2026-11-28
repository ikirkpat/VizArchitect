using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A system the open system talks to: an outside service, or a system another team owns. Shown as
/// a gray box in the world view. Nothing is known about what's inside it.
/// </summary>
public sealed class ExternalSystem
{
  /// <summary>
  /// Creates an external system recorded by the system with the given ID.
  /// </summary>
  /// <param name="id">The external system's ID.</param>
  /// <param name="name">The external system's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="systemId">The ID of the open system that records it.</param>
  public ExternalSystem(ItemId id, string name, string? description, ItemId systemId)
  {
    Id = id;
    Name = name;
    Description = description;
    SystemId = systemId;
  }

  /// <summary>
  /// The external system's ID, unique among the open system and its external systems. Its file is
  /// named after it.
  /// </summary>
  public ItemId Id { get; }

  /// <summary>
  /// The external system's name, unique among the open system and its external systems ignoring
  /// capital letters.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; }

  /// <summary>
  /// The ID of the open system that records it.
  /// </summary>
  public ItemId SystemId { get; }
}
