using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Removes several items as one change, through each kind's own remove change: components, build
/// units, external systems, links, regions (their nodes stay) and package groups (their packages stay). An item already
/// gone, such as a build unit whose component went first, is skipped. An item a rule refuses, such
/// as code or a package with no plan open, is left and listed in <see cref="Refused"/>; the rest
/// are still removed. The next save writes and deletes the files the removals touched.
/// </summary>
/// <remarks>
/// A recorded exception (D3) to "one change class, one <see cref="SoftwareSystem"/> method": it
/// wraps the other remove changes so the map re-reads once.
/// </remarks>
public sealed class RemoveItemsChange : ISystemChange
{
  private const string RefusedFormat = "{0}: {1}";
  private const string OpenAPlanFirstReason = "Only a plan can remove this. Open a plan first.";

  private readonly IReadOnlyList<PlanItemRef> items;
  private readonly List<string> refused = new List<string>();
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();
  private IReadOnlyList<ItemRef> filesToDelete = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="items">The items to remove, in order.</param>
  public RemoveItemsChange(IReadOnlyList<PlanItemRef> items)
  {
    this.items = items;
  }

  /// <summary>
  /// The items a rule refused, each as "name: reason". Empty until applied.
  /// </summary>
  public IReadOnlyList<string> Refused => refused;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete => filesToDelete;

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    List<ISystemChange> applied = new List<ISystemChange>();
    List<string> removedNames = new List<string>();
    List<ItemKind?> removedKinds = new List<ItemKind?>();
    foreach (PlanItemRef item in items.Where(system.HasItem))
    {
      string name = PlanItemNames.Of(item, system);
      try
      {
        ISystemChange removal = RemovalOf(item);
        removal.ApplyTo(system);
        applied.Add(removal);
        removedNames.Add(name);
        removedKinds.Add(item.IsLink ? null : item.Kind);
      }
      catch (DomainRuleException exception)
      {
        refused.Add(string.Format(RefusedFormat, name, exception.Message));
      }
    }

    filesToDelete = applied.SelectMany(change => change.FilesToDelete).Distinct().ToList();
    filesToWrite = applied.SelectMany(change => change.FilesToWrite).Distinct().Except(filesToDelete).ToList();
    ItemKind? kind = removedKinds.Distinct().Count() == 1 ? removedKinds[0] : null;
    Summary = new ChangeSummary(ChangeAction.Removed, kind, removedNames, removedNames.Count, null, refused.Count);
  }

  // Each kind's own remove change; code and packages can only be removed by a plan.
  private static ISystemChange RemovalOf(PlanItemRef item)
  {
    if (item.Link is Integration link)
    {
      return new RemoveIntegrationChange(link);
    }

    return item.Kind switch
    {
      ItemKind.Component => new RemoveComponentChange(item.Id!),
      ItemKind.BuildUnit => new RemoveBuildUnitChange(item.ComponentId!, item.Id!),
      ItemKind.ExternalSystem => new RemoveExternalSystemChange(item.Id!),
      ItemKind.PackageGroup => new RemovePackageGroupChange(item.Id!),
      ItemKind.Region => new RemoveRegionChange(item.Id!),
      _ => throw new DomainRuleException(OpenAPlanFirstReason),
    };
  }
}
