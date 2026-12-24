using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a package group into its file document and back, and works out which group files a
/// change must write.
/// </summary>
public static class PackageGroupFiles
{
  /// <summary>
  /// The files of the groups that were there before and hold other packages, or have another home,
  /// now.
  /// </summary>
  /// <param name="before">The groups before the change.</param>
  /// <param name="after">The groups after it.</param>
  public static IEnumerable<ItemRef> OfGroupsThatChanged(IReadOnlyList<PackageGroup> before, IReadOnlyList<PackageGroup> after)
  {
    foreach (PackageGroup old in before)
    {
      PackageGroup? now = after.FirstOrDefault(group => group.Id == old.Id);
      if (now is not null && (!now.PackageNames.SequenceEqual(old.PackageNames) || now.Home != old.Home))
      {
        yield return ItemRef.ForPackageGroup(old.Id);
      }
    }
  }

  /// <summary>
  /// The files of the groups that were there before and are gone now.
  /// </summary>
  /// <param name="before">The groups before the change.</param>
  /// <param name="after">The groups after it.</param>
  public static IEnumerable<ItemRef> OfGroupsRemoved(IReadOnlyList<PackageGroup> before, IReadOnlyList<PackageGroup> after)
  {
    return before
      .Where(old => after.All(group => group.Id != old.Id))
      .Select(old => ItemRef.ForPackageGroup(old.Id));
  }

  /// <summary>
  /// The file document for this group.
  /// </summary>
  public static PackageGroupFileDocument ToDocument(PackageGroup group)
  {
    return new PackageGroupFileDocument(
      group.Id.Value,
      group.Name,
      group.Description,
      group.PackageNames,
      group.Home is null ? null : MapLevelKeyFiles.ToDocument(group.Home));
  }

  /// <summary>
  /// The group a file document holds. Throws <see cref="DomainRuleException"/> for a bad ID or key.
  /// </summary>
  public static PackageGroup FromDocument(PackageGroupFileDocument document)
  {
    IReadOnlyList<string> names = document.Packages ?? Array.Empty<string>();
    MapLevelKey? home = document.Home is null ? null : MapLevelKeyFiles.FromDocument(document.Home);
    return new PackageGroup(ItemId.Parse(document.Id), document.Name, document.Description, names, home);
  }
}
