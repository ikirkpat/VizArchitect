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
  /// Every region of the system, as DTOs.
  /// </summary>
  public static IReadOnlyList<RegionDto> ToDtos(SoftwareSystem system)
  {
    RegionNesting nesting = new RegionNesting(system.Regions);

    return system.Regions.Select(region => ToDto(region, nesting, system)).ToList();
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

  private static RegionDto ToDto(Region region, RegionNesting nesting, SoftwareSystem system)
  {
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
      region.Arrangements.Select(ToDto).ToList());
  }

  private static RegionPlacementOnLevelDto ToDto(RegionArrangement arrangement)
  {
    RegionArrangementDto dto = new RegionArrangementDto(
      arrangement.Center?.X,
      arrangement.Center?.Y,
      arrangement.Rotation,
      arrangement.Size?.Width,
      arrangement.Size?.Height,
      arrangement.MiddleSize?.Width,
      arrangement.MiddleSize?.Height,
      arrangement.Share);

    return new RegionPlacementOnLevelDto(SystemMapper.ToScope(arrangement.Level), dto, null);
  }

  // A code item or package that isn't on this machine is named by its key or name.
  private static PlacementDto ToDto(PlacedNode node, Region region, SoftwareSystem system)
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
