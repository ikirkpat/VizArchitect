using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Sets the code location shared with everyone who opens the system. The next save writes the
/// system's file.
/// </summary>
public sealed class SetSharedCodeLocationChange : ISystemChange
{
  private readonly string? relativePath;

  /// <summary>
  /// Creates the change: a path relative to the system folder, or null to clear it.
  /// </summary>
  public SetSharedCodeLocationChange(string? relativePath)
  {
    this.relativePath = relativePath;
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; } = new[] { ItemRef.TheSystem };

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.SetSharedCodeLocation(relativePath);
    Summary = ChangeSummary.ForOne(ChangeAction.CodeLocationSet, ItemKind.System, system.Name);
  }
}
