using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a map level into its shape in a file, and back.
/// </summary>
public static class MapLevelKeyFiles
{
  /// <summary>
  /// The file shape of a level.
  /// </summary>
  public static MapLevelKeyFileDocument ToDocument(MapLevelKey level)
  {
    CodeOwner? owner = level.Owner;

    return new MapLevelKeyFileDocument(
      level.IsWorld ? true : null,
      level.ComponentId?.Value,
      owner?.IsBuildUnit == true ? owner.ComponentId!.Value : null,
      owner?.BuildUnitId?.Value,
      owner?.PackageKey,
      owner?.PackageGroupId?.Value,
      owner?.RegionId?.Value,
      level.Key?.Value);
  }

  /// <summary>
  /// The level a file shape names. Throws <see cref="DomainRuleException"/> for a bad ID or key.
  /// </summary>
  public static MapLevelKey FromDocument(MapLevelKeyFileDocument document)
  {
    if (document.IsWorld == true)
    {
      return MapLevelKey.ForWorld();
    }

    if (document.ComponentId is not null)
    {
      return MapLevelKey.ForComponent(ItemId.Parse(document.ComponentId));
    }

    CodeOwner? owner = OwnerOf(document);
    if (owner is null)
    {
      return MapLevelKey.ForSystem();
    }

    CodeKey? key = document.CodeKey is null ? null : CodeKey.Parse(document.CodeKey);
    return MapLevelKey.ForBox(owner, key);
  }

  private static CodeOwner? OwnerOf(MapLevelKeyFileDocument document)
  {
    if (document.OwnerPackage is not null)
    {
      return CodeOwner.ForPackage(document.OwnerPackage);
    }

    if (document.OwnerBuildUnitId is not null)
    {
      return CodeOwner.ForBuildUnit(ItemId.Parse(document.OwnerComponentId ?? ""), ItemId.Parse(document.OwnerBuildUnitId));
    }

    if (document.OwnerPackageGroupId is not null)
    {
      return CodeOwner.ForPackageGroup(ItemId.Parse(document.OwnerPackageGroupId));
    }

    if (document.OwnerRegionId is not null)
    {
      return CodeOwner.ForRegion(ItemId.Parse(document.OwnerRegionId));
    }

    return null;
  }
}
