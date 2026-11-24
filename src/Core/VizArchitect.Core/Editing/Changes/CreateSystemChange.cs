using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// The creation of a new system. Changes nothing in memory (the system already exists there), but
/// makes the next save write the system's file.
/// </summary>
public sealed class CreateSystemChange : ISystemChange
{
  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = new[] { ItemRef.TheSystem };

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
  }
}
