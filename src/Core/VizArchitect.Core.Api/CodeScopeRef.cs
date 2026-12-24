using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names what a code level shows the inside of: the world (the open system and its external
/// systems), the whole system (its components), a component, or a box (a build unit, package, region or
/// node).
/// </summary>
/// <param name="ComponentId">The component, for its level; null otherwise.</param>
/// <param name="Box">The build unit, package, region or node; null for the other levels.</param>
/// <param name="IsWorld">Whether it's the world level.</param>
public readonly record struct CodeScopeRef(ItemId? ComponentId, CodeBoxRef? Box, bool IsWorld = false)
{
  /// <summary>
  /// The world level, showing the open system and its external systems.
  /// </summary>
  public static CodeScopeRef ForWorld() => new CodeScopeRef(null, null, true);

  /// <summary>
  /// The level of the component with this ID.
  /// </summary>
  public static CodeScopeRef ForComponent(ItemId id) => new CodeScopeRef(id, null);

  /// <summary>
  /// The system's level, showing its components.
  /// </summary>
  public static CodeScopeRef ForSystem() => new CodeScopeRef(null, null);

  /// <summary>
  /// The level showing the inside of this box.
  /// </summary>
  public static CodeScopeRef ForBox(CodeBoxRef box) => new CodeScopeRef(null, box);
}
