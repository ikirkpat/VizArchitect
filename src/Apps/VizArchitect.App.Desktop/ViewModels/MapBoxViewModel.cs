using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One item's box on the map, on any level: a system in the world view, a component on the System
/// level, or a build unit on a component's level.
/// </summary>
public sealed class MapBoxViewModel
{
  /// <summary>
  /// Creates the box for an item.
  /// </summary>
  /// <param name="id">The item's ID.</param>
  /// <param name="name">The name shown in the box.</param>
  /// <param name="previousKey">The box's key before the item's ID just changed, if it did.</param>
  /// <param name="isExternal">Whether the item belongs to another system rather than the open one.</param>
  public MapBoxViewModel(ItemId id, string name, string? previousKey = null, bool isExternal = false)
  {
    Id = id;
    Name = name;
    PreviousKey = previousKey;
    IsExternal = isExternal;
  }

  /// <summary>
  /// The item's ID, unique within the level it's shown on.
  /// </summary>
  public ItemId Id { get; }

  /// <summary>
  /// The key the map lays the box out under: the item's ID.
  /// </summary>
  public string Key => Id.Value;

  /// <summary>
  /// The key the box had before its item's ID just changed, or null. The map uses it to keep the
  /// box where it was.
  /// </summary>
  public string? PreviousKey { get; }

  /// <summary>
  /// The name shown in the box.
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// Whether the item belongs to another system rather than the open one: an external system's box
  /// in the world view. Its box is drawn gray.
  /// </summary>
  public bool IsExternal { get; }
}
