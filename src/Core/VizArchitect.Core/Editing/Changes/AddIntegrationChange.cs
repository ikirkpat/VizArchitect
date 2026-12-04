using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Adds a link between two build units. A link is saved in its source build unit's file, so the
/// next save writes that file.
/// </summary>
public sealed class AddIntegrationChange : ISystemChange
{
  private readonly Integration link;

  /// <summary>
  /// Creates the change.
  /// </summary>
  public AddIntegrationChange(Integration link)
  {
    this.link = link;
    FilesToWrite = new[] { LinkFiles.FileOf(link.Source) };
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite { get; }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    system.AddIntegration(link);
    Summary = ChangeSummary.ForLink(ChangeAction.Linked, link, system);
  }
}
