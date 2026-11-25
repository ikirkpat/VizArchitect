using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems.Integrations;

/// <summary>
/// Where a link starts on an item, such as "package manager" on a build unit.
/// </summary>
public sealed class SourceIntegrationPoint
{
  /// <summary>
  /// Creates a source integration point.
  /// </summary>
  /// <param name="id">Its ID, which saved links refer to.</param>
  /// <param name="name">The name the user sees.</param>
  /// <param name="icon">The icon it shows.</param>
  /// <param name="itemKinds">The kinds of map item it can be on.</param>
  /// <param name="isAutomatic">Whether every item of those kinds has it.</param>
  /// <param name="doesBlockLoops">Whether links from it may not lead back to their source.</param>
  public SourceIntegrationPoint(
    ItemId id,
    string name,
    IntegrationIcon icon,
    IReadOnlyList<ItemKind> itemKinds,
    bool isAutomatic,
    bool doesBlockLoops)
  {
    Id = id;
    Name = name;
    Icon = icon;
    ItemKinds = itemKinds;
    IsAutomatic = isAutomatic;
    DoesBlockLoops = doesBlockLoops;
  }

  /// <summary>Its ID, which saved links refer to.</summary>
  public ItemId Id { get; }

  /// <summary>The name the user sees.</summary>
  public string Name { get; }

  /// <summary>The icon it shows.</summary>
  public IntegrationIcon Icon { get; }

  /// <summary>The kinds of map item it can be on.</summary>
  public IReadOnlyList<ItemKind> ItemKinds { get; }

  /// <summary>Whether every item of its kinds has it.</summary>
  public bool IsAutomatic { get; }

  /// <summary>Whether links from it may not lead back to their source.</summary>
  public bool DoesBlockLoops { get; }

  /// <summary>Whether it can be on an item of this kind.</summary>
  public bool IsAllowedOn(ItemKind kind) => ItemKinds.Contains(kind);
}
