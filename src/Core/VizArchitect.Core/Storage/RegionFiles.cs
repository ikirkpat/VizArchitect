using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a region into its file document and back.
/// </summary>
public static class RegionFiles
{
  /// <summary>
  /// The files of the regions that were there before and are different now.
  /// </summary>
  /// <param name="before">The regions before the change.</param>
  /// <param name="after">The regions after it.</param>
  public static IEnumerable<ItemRef> OfRegionsThatChanged(IReadOnlyList<Region> before, IReadOnlyList<Region> after)
  {
    Dictionary<ItemId, Region> now = after.ToDictionary(region => region.Id);
    return before
      .Where(old => now.TryGetValue(old.Id, out Region? region) && region != old)
      .Select(old => ItemRef.ForRegion(old.Id));
  }

  /// <summary>
  /// The file document for this region, with the connections that start at it.
  /// </summary>
  /// <param name="region">The region.</param>
  /// <param name="integrations">The system's links.</param>
  public static RegionFileDocument ToDocument(Region region, IReadOnlyList<Integration> integrations)
  {
    LinkEnd self = LinkEnd.ForRegion(region.Id);
    List<RegionLinkFileDocument> outgoing = integrations
      .Where(integration => integration.Source == self)
      .Select(ToDocument)
      .ToList();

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
      region.Arrangements.Select(ToDocument).ToList(),
      outgoing);
  }

  /// <summary>
  /// The connections a region's file document holds.
  /// </summary>
  /// <exception cref="DomainRuleException">One has a bad ID.</exception>
  public static IReadOnlyList<Integration> LinksIn(RegionFileDocument document)
  {
    LinkEnd source = LinkEnd.ForRegion(ItemId.Parse(document.Id));
    IEnumerable<RegionLinkFileDocument> links = document.Integrations ?? Enumerable.Empty<RegionLinkFileDocument>();

    return links
      .Select(link => new Integration(
        source,
        ItemId.Parse(link.SourcePoint),
        LinkEnd.ForRegion(ItemId.Parse(link.TargetRegion)),
        ItemId.Parse(link.TargetPoint),
        ItemId.Parse(link.Pattern)))
      .ToList();
  }

  private static RegionLinkFileDocument ToDocument(Integration link)
  {
    return new RegionLinkFileDocument(
      link.SourcePointId.Value,
      link.Target.Id!.Value,
      link.TargetPointId.Value,
      link.PatternId.Value);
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

  /// <summary>
  /// A placed node as a file names it.
  /// </summary>
  internal static PlacedNodeFileDocument ToDocument(PlacedNode node)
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

  /// <summary>
  /// The placed node a file names.
  /// </summary>
  /// <exception cref="DomainRuleException">It has an ID or key that isn't valid.</exception>
  internal static PlacedNode FromDocument(PlacedNodeFileDocument document)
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
