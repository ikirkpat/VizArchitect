using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The map level a package group was last changed on: where it's drawn when it holds no package
/// shown anywhere. All parts null means the system's level.
/// </summary>
public sealed record GroupHome
{
  private GroupHome(ItemId? componentId, CodeOwner? owner, CodeKey? key)
  {
    ComponentId = componentId;
    Owner = owner;
    Key = key;
  }

  /// <summary>The component, for its level; null otherwise.</summary>
  public ItemId? ComponentId { get; }

  /// <summary>The build unit or package whose inside the level shows; null for a component or the system.</summary>
  public CodeOwner? Owner { get; }

  /// <summary>The code node inside <see cref="Owner"/> the level shows; null for the owner itself.</summary>
  public CodeKey? Key { get; }

  /// <summary>The system's level.</summary>
  public static GroupHome ForSystem() => new GroupHome(null, null, null);

  /// <summary>The level of the component with this ID.</summary>
  public static GroupHome ForComponent(ItemId componentId) => new GroupHome(componentId, null, null);

  /// <summary>The level showing the inside of a build unit, a package, or a code node in one.</summary>
  public static GroupHome ForBox(CodeOwner owner, CodeKey? key) => new GroupHome(null, owner, key);
}
