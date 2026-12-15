using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// The nodes and build units <see cref="ConnectionTrace"/> reached from some starting boxes.
/// </summary>
public sealed class ReachedItems
{
  private readonly IReadOnlySet<CodeBoxKey> reached;
  private readonly HashSet<CodeBoxKey> heldNodes = new HashSet<CodeBoxKey>();
  private readonly HashSet<CodeOwner> heldOwners = new HashSet<CodeOwner>();

  /// <summary>
  /// The items reached, each a node's key or a build unit's box key, in the system shown, read in
  /// this grouping.
  /// </summary>
  public ReachedItems(SoftwareSystem shown, CodeIndex index, CodeGrouping grouping, IReadOnlySet<CodeBoxKey> reached)
  {
    this.reached = reached;
    foreach (CodeBoxKey item in reached)
    {
      AddNodeHolders(index, grouping, item);
      AddOwnerHolders(shown, item.Owner);
    }
  }

  /// <summary>Whether this node or build unit was reached.</summary>
  public bool Contains(CodeBoxKey item) => reached.Contains(item);

  /// <summary>
  /// Whether a box on a code level is a reached item or holds one: a node's box when its node is
  /// reached or holds a reached node; a build unit's or package's box when it's reached or owns a
  /// reached node; a component's or package group's box when it holds a reached build unit or
  /// package, or one owning a reached node.
  /// </summary>
  public bool Holds(CodeMapBox box)
  {
    if (box.Key.Key is not null)
    {
      return heldNodes.Contains(box.Key);
    }

    return heldOwners.Contains(box.Key.Owner);
  }

  // A reached node and every node around it in the grouping.
  private void AddNodeHolders(CodeIndex index, CodeGrouping grouping, CodeBoxKey item)
  {
    if (item.Key is null)
    {
      return;
    }

    heldNodes.Add(item);
    foreach (CodeKey ancestor in index.AncestorsOf(item.Owner, item.Key, grouping))
    {
      heldNodes.Add(new CodeBoxKey(item.Owner, ancestor));
    }
  }

  // The build unit or package owning a reached item, and the component or package group around it.
  private void AddOwnerHolders(SoftwareSystem shown, CodeOwner owner)
  {
    if (!heldOwners.Add(owner))
    {
      return;
    }

    if (owner.IsBuildUnit)
    {
      heldOwners.Add(CodeOwner.ForComponent(owner.ComponentId!));
      return;
    }

    PackageGroup? group = GroupOfPackage(shown, owner);
    if (group is not null)
    {
      heldOwners.Add(CodeOwner.ForPackageGroup(group.Id));
    }
  }

  private static PackageGroup? GroupOfPackage(SoftwareSystem shown, CodeOwner owner)
  {
    ExternalPackage? package = shown.ExternalPackages.FirstOrDefault(candidate => candidate.Key == owner.PackageKey);
    return package is null ? null : shown.GroupOfPackage(package.Name);
  }
}
