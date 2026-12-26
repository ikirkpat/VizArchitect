using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Turns regions into the DTOs front ends read, and their arrangements back into Core's terms.
/// </summary>
public static class RegionMapper
{
  /// <summary>
  /// Every region of the system, as DTOs, each with its status under the open plan.
  /// </summary>
  public static IReadOnlyList<RegionDto> ToDtos(SoftwareSystem system, PlannedSystem? planned)
  {
    RegionNesting nesting = new RegionNesting(system.Regions);

    return system.Regions.Select(region => ToDto(region, nesting, system, planned)).ToList();
  }

  /// <summary>
  /// An arrangement on this level, in Core's terms.
  /// </summary>
  public static RegionArrangement ToDomain(RegionArrangementDto arrangement, MapLevelKey level)
  {
    return new RegionArrangement(level)
    {
      Center = arrangement.X is double x && arrangement.Y is double y ? new RegionSpot(x, y) : null,
      Rotation = arrangement.Rotation,
      Size = SizeOf(arrangement.Width, arrangement.Height),
      MiddleSize = SizeOf(arrangement.MiddleWidth, arrangement.MiddleHeight),
      Share = arrangement.Share,
    };
  }

  private static RegionDto ToDto(Region region, RegionNesting nesting, SoftwareSystem system, PlannedSystem? planned)
  {
    PlanStatusDto? status = PlanMapper.StatusOf(planned, Planning.PlanItemRef.ForRegion(region.Id));
    return new RegionDto(
      region.Id,
      region.Name,
      region.Description,
      region.Shape,
      region.IsHollow,
      region.IsSubRegion,
      region.Color,
      nesting.ParentOf(region.Id),
      nesting.OuterOf(region.Id),
      region.MiddleRegionId,
      region.Nodes.Select(node => ToDto(node, region, system)).ToList(),
      ArrangementsToShow(region).Select(arrangement => LevelOf(arrangement, region, system)).ToList(),
      status);
  }

  // A sub-region has a place in the order on the level it was added on, even with nothing arranged there.
  private static IEnumerable<RegionArrangement> ArrangementsToShow(Region region)
  {
    bool isHomeLeftOut = region.IsSubRegion && region.Arrangements.All(arrangement => arrangement.Level != region.Home);
    return isHomeLeftOut ? region.Arrangements.Append(new RegionArrangement(region.Home)) : region.Arrangements;
  }

  private static RegionPlacementOnLevelDto LevelOf(RegionArrangement arrangement, Region region, SoftwareSystem system)
  {
    return new RegionPlacementOnLevelDto(SystemMapper.ToScope(arrangement.Level), ToDto(arrangement), OrderOf(region, arrangement.Level, system));
  }

  // A sub-region's place among its parent's on a level, from 1; null for any other region.
  private static int? OrderOf(Region region, MapLevelKey level, SoftwareSystem system)
  {
    if (!region.IsSubRegion)
    {
      return null;
    }

    IReadOnlyList<Region> ordered = new RegionDivision(system.Regions, region.ParentId!).OrderOn(level);
    return ordered.TakeWhile(candidate => candidate.Id != region.Id).Count() + 1;
  }

  /// <summary>
  /// How a region is arranged on a level, as a DTO.
  /// </summary>
  public static RegionArrangementDto ToDto(RegionArrangement arrangement)
  {
    return new RegionArrangementDto(
      arrangement.Center?.X,
      arrangement.Center?.Y,
      arrangement.Rotation,
      arrangement.Size?.Width,
      arrangement.Size?.Height,
      arrangement.MiddleSize?.Width,
      arrangement.MiddleSize?.Height,
      arrangement.Share);
  }

  /// <summary>
  /// A node in a region, as a DTO. A code item or package that isn't on this machine is named by its
  /// key or name.
  /// </summary>
  public static PlacementDto ToDto(PlacedNode node, Region region, SoftwareSystem system)
  {
    if (node.PackageName is string packageName)
    {
      ExternalPackage? package = system.ExternalPackages.FirstOrDefault(candidate => ItemName.IsSame(candidate.Name, packageName));
      CodeBoxRef packageBox = CodeBoxRef.ForOwner(CodeOwnerRef.ForPackage(package?.Key ?? packageName));

      return new PlacementDto(packageBox, package?.Name ?? packageName, CodeMapBuilder.PackageKindLabel, region.Id, region.Name, package is not null);
    }

    CodeOwner owner = node.Owner!;
    CodeOwnerRef ownerRef = SystemMapper.ToRef(owner);
    if (node.Key is CodeKey key)
    {
      CodeNode? codeNode = system.CodeNodeOf(owner, key);
      CodeBoxRef codeBox = CodeBoxRef.ForNode(ownerRef, key);

      return new PlacementDto(codeBox, codeNode?.Name ?? key.Value, codeNode?.KindLabel ?? "", region.Id, region.Name, codeNode is not null);
    }

    Planning.PlanItemRef item = Planning.PlanItemRef.ForOwner(owner);
    string name = PlanItemNames.Of(item, system);
    bool isHere = system.HasItem(item);

    return new PlacementDto(CodeBoxRef.ForOwner(ownerRef), name, PlanChangeTree.KindLabelOf(item, system), region.Id, region.Name, isHere);
  }

  private static RegionSize? SizeOf(double? width, double? height)
  {
    return width is double knownWidth && height is double knownHeight ? new RegionSize(knownWidth, knownHeight) : null;
  }
}
