using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing;

/// <summary>
/// One change to an open system that hasn't been saved yet. It applies itself to the system, then
/// says which item files the next save must write and which it must delete, and what it did.
/// </summary>
public interface ISystemChange
{
  /// <summary>
  /// The item files to write at the next save. Filled in by <see cref="ApplyTo"/>.
  /// </summary>
  IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <summary>
  /// The item files to delete at the next save. Filled in by <see cref="ApplyTo"/>.
  /// </summary>
  IReadOnlyList<ItemRef> FilesToDelete { get; }

  /// <summary>
  /// What the change did, for a front end to confirm it. Filled in by <see cref="ApplyTo"/>; null
  /// before it runs.
  /// </summary>
  ChangeSummary? Summary { get; }

  /// <summary>
  /// Makes the change to the system.
  /// </summary>
  /// <exception cref="DomainRuleException">The change would break a rule; nothing was changed.</exception>
  void ApplyTo(SoftwareSystem system);
}
