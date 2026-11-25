using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A part of a component that stands for one unit of code the language builds, such as a .NET
/// project. Added by hand and shown as a box on its component's level of the map.
/// </summary>
public sealed class BuildUnit
{
  /// <summary>
  /// Creates a build unit owned by the component with the given ID.
  /// </summary>
  public BuildUnit(ItemId id, string name, string? description, CodePath? codePath, ItemId componentId)
  {
    Id = id;
    Name = name;
    Description = description;
    CodePath = codePath;
    ComponentId = componentId;
  }

  /// <summary>
  /// The build unit's ID, unique within its component.
  /// </summary>
  public ItemId Id { get; }

  /// <summary>
  /// The build unit's name, unique within its component ignoring capital letters.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; }

  /// <summary>
  /// Where its code is, inside the system's code location. Null when it hasn't been set.
  /// </summary>
  public CodePath? CodePath { get; }

  /// <summary>
  /// The ID of the component that owns the build unit.
  /// </summary>
  public ItemId ComponentId { get; }
}
