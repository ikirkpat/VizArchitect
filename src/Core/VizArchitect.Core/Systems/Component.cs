using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A deployable part of a system, made by hand and shown as a box on the System level of the map.
/// It holds its build units.
/// </summary>
public sealed class Component
{
  /// <summary>
  /// Creates a component owned by the system with the given ID.
  /// </summary>
  /// <param name="id">The component's ID.</param>
  /// <param name="name">The component's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="systemId">The ID of the system that owns it.</param>
  /// <param name="buildUnits">Its build units, or null for none.</param>
  public Component(
    ItemId id,
    string name,
    string? description,
    ItemId systemId,
    IReadOnlyList<BuildUnit>? buildUnits = null)
  {
    Id = id;
    Name = name;
    Description = description;
    SystemId = systemId;
    BuildUnits = buildUnits ?? Array.Empty<BuildUnit>();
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

  /// <summary>
  /// The component's build units.
  /// </summary>
  public IReadOnlyList<BuildUnit> BuildUnits { get; }

  /// <summary>
  /// A copy of the component with other build units.
  /// </summary>
  public Component WithBuildUnits(IReadOnlyList<BuildUnit> buildUnits)
  {
    return new Component(Id, Name, Description, SystemId, buildUnits);
  }
}
