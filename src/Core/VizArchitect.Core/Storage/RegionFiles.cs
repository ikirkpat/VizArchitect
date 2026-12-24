using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a region into its file document and back.
/// </summary>
public static class RegionFiles
{
  /// <summary>
  /// The file document for this region.
  /// </summary>
  public static RegionFileDocument ToDocument(Region region)
  {
    return new RegionFileDocument(
      region.Id.Value,
      region.Name,
      region.Description,
      region.Shape,
      region.IsHollow,
      region.Color.Value,
      region.ParentId?.Value,
      region.MiddleRegionId?.Value,
      region.SubRegionNumber,
      MapLevelKeyFiles.ToDocument(region.Home),
      region.Nodes.Select(ToDocument).ToList(),
      region.Arrangements.Select(ToDocument).ToList());
  }

  /// <summary>
  /// The region a file document holds. A Git merge can leave a sub-region with a shape, or another
  /// region with none: the first loses it, and the second becomes a rectangle.
  /// </summary>
  /// <exception cref="DomainRuleException">It has a bad ID, color or key.</exception>
  public static Region FromDocument(RegionFileDocument document)
  {
    MapLevelKey home = document.Home is null ? MapLevelKey.ForSystem() : MapLevelKeyFiles.FromDocument(document.Home);
    bool isSubRegion = document.SubRegionNumber is not null;
    IEnumerable<PlacedNodeFileDocument> nodes = document.Nodes ?? Enumerable.Empty<PlacedNodeFileDocument>();
    IEnumerable<RegionArrangementFileDocument> arrangements = document.Arrangements ?? Enumerable.Empty<RegionArrangementFileDocument>();

    return new Region(ItemId.Parse(document.Id), document.Name, RegionColor.Parse(document.Color ?? ""), home)
    {
      Description = document.Description,
      Shape = isSubRegion ? null : document.Shape ?? RegionShape.Rectangle,
      IsHollow = document.Hollow,
      ParentId = OptionalId(document.Parent),
      MiddleRegionId = OptionalId(document.Middle),
      SubRegionNumber = document.SubRegionNumber,
      Nodes = nodes.Select(FromDocument).ToList(),
      Arrangements = arrangements.Select(FromDocument).ToList(),
    };
  }

  private static PlacedNodeFileDocument ToDocument(PlacedNode node)
  {
    if (node.PackageName is not null)
    {
      return new PlacedNodeFileDocument(PlacedNodeFileKind.Package, Package: node.PackageName);
    }

    CodeOwner owner = node.Owner!;
    string? componentId = owner.ComponentId?.Value;
    string? buildUnitId = owner.BuildUnitId?.Value;
    if (node.Key is not null)
    {
      return new PlacedNodeFileDocument(PlacedNodeFileKind.Code, componentId, buildUnitId, OwnerPackage: owner.PackageKey, CodeKey: node.Key.Value);
    }

    if (owner.IsPackageGroup)
    {
      return new PlacedNodeFileDocument(PlacedNodeFileKind.PackageGroup, Id: owner.PackageGroupId!.Value);
    }

    if (owner.IsExternalSystem)
    {
      return new PlacedNodeFileDocument(PlacedNodeFileKind.ExternalSystem, Id: owner.ExternalSystemId!.Value);
    }

    PlacedNodeFileKind kind = owner.IsBuildUnit ? PlacedNodeFileKind.BuildUnit : PlacedNodeFileKind.Component;
    return new PlacedNodeFileDocument(kind, componentId, buildUnitId);
  }

  private static PlacedNode FromDocument(PlacedNodeFileDocument document)
  {
    return document.Kind switch
    {
      PlacedNodeFileKind.Component => PlacedNode.ForComponent(RequiredId(document.ComponentId)),
      PlacedNodeFileKind.BuildUnit => PlacedNode.ForBuildUnit(RequiredId(document.ComponentId), RequiredId(document.BuildUnitId)),
      PlacedNodeFileKind.ExternalSystem => PlacedNode.ForExternalSystem(RequiredId(document.Id)),
      PlacedNodeFileKind.PackageGroup => PlacedNode.ForPackageGroup(RequiredId(document.Id)),
      PlacedNodeFileKind.Code => PlacedNode.ForCode(CodeOwnerOf(document), CodeKey.Parse(document.CodeKey ?? "")),
      _ => PlacedNode.ForPackage(document.Package ?? throw new DomainRuleException("A placed package needs its name.")),
    };
  }

  private static CodeOwner CodeOwnerOf(PlacedNodeFileDocument document)
  {
    if (document.OwnerPackage is not null)
    {
      return CodeOwner.ForPackage(document.OwnerPackage);
    }

    return CodeOwner.ForBuildUnit(RequiredId(document.ComponentId), RequiredId(document.BuildUnitId));
  }

  private static RegionArrangementFileDocument ToDocument(RegionArrangement arrangement)
  {
    return new RegionArrangementFileDocument(
      MapLevelKeyFiles.ToDocument(arrangement.Level),
      arrangement.Center?.X,
      arrangement.Center?.Y,
      arrangement.Rotation,
      arrangement.Size?.Width,
      arrangement.Size?.Height,
      arrangement.MiddleSize?.Width,
      arrangement.MiddleSize?.Height,
      arrangement.Place,
      arrangement.Share);
  }

  private static RegionArrangement FromDocument(RegionArrangementFileDocument document)
  {
    MapLevelKey level = MapLevelKeyFiles.FromDocument(document.Level);

    return new RegionArrangement(level)
    {
      Center = document.X is double x && document.Y is double y ? new RegionSpot(x, y) : null,
      Rotation = document.Rotation,
      Size = SizeOf(document.Width, document.Height),
      MiddleSize = SizeOf(document.MiddleWidth, document.MiddleHeight),
      Place = document.Place,
      Share = document.Share,
    };
  }

  private static RegionSize? SizeOf(double? width, double? height)
  {
    return width is double knownWidth && height is double knownHeight ? new RegionSize(knownWidth, knownHeight) : null;
  }

  private static ItemId? OptionalId(string? text) => text is null ? null : ItemId.Parse(text);

  private static ItemId RequiredId(string? text) => ItemId.Parse(text ?? "");
}
