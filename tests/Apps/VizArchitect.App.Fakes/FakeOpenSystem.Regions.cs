using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The fake's regions, kept in <see cref="Current"/> without Core's rules.
/// </summary>
public sealed partial class FakeOpenSystem
{
  /// <inheritdoc />
  public IReadOnlyList<RegionColor> RegionPastels { get; } = new[]
  {
    RegionColor.Parse("#F4A6A6"),
    RegionColor.Parse("#A8DDB5"),
    RegionColor.Parse("#AEC6F6"),
  };

  /// <summary>The color <see cref="RegionColorFor"/> suggests, and a region added with no color gets.</summary>
  public RegionColor SuggestedRegionColor { get; set; } = RegionColor.Parse("#A8DDB5");

  /// <summary>The level each region was added on, in order.</summary>
  public List<CodeScopeRef> RegionLevels { get; } = new List<CodeScopeRef>();

  /// <summary>
  /// Puts these regions in the system, as if they'd been saved with it.
  /// </summary>
  public void StartWithRegions(params RegionDto[] regions)
  {
    Current = Current with { Regions = regions };
  }

  /// <inheritdoc />
  public RegionColor RegionColorFor(CodeScopeRef level) => SuggestedRegionColor;

  /// <inheritdoc />
  public void AddRegion(
    ItemId id,
    string name,
    string? description,
    RegionShape shape,
    bool isHollow,
    RegionColor? color,
    ItemId? parentId,
    ItemId? surroundedById,
    CodeScopeRef level,
    RegionArrangementDto? arrangement)
  {
    Edit(nameof(AddRegion));
    RegionLevels.Add(level);
    RegionPlacementOnLevelDto[] levels = arrangement is null
      ? Array.Empty<RegionPlacementOnLevelDto>()
      : new[] { new RegionPlacementOnLevelDto(level, arrangement, null) };
    RegionDto region = new RegionDto(
      id,
      name,
      description,
      shape,
      isHollow,
      false,
      color ?? SuggestedRegionColor,
      parentId,
      surroundedById,
      null,
      Array.Empty<PlacementDto>(),
      levels);
    IEnumerable<RegionDto> others = Current.Regions.Select(other => other.Id == surroundedById ? other with { MiddleRegionId = id } : other);
    Current = Current with { Regions = others.Append(region).ToList() };
    MarkChanged(null, SummaryOf(ChangeAction.Added, ItemKind.Region, name));
  }

  /// <summary>
  /// The places given with each <see cref="ArrangeRegions"/>, in order.
  /// </summary>
  public List<IReadOnlyList<RegionPlaceDto>> Arrangements { get; } = new List<IReadOnlyList<RegionPlaceDto>>();

  /// <inheritdoc />
  public void ArrangeRegions(CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    Edit(nameof(ArrangeRegions));
    Arrangements.Add(places);
    HashSet<ItemId> placedIds = places.Where(place => place.Arrangement.X is not null).Select(place => place.RegionId).ToHashSet();
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => placedIds.Contains(region.Id) ? region with { SurroundedById = null } : region)
        .Select(region => region.MiddleRegionId is ItemId middleId && placedIds.Contains(middleId) ? region with { MiddleRegionId = null } : region)
        .Select(region => WithPlace(region, level, places))
        .ToList(),
    };
    MarkChanged(null, new ChangeSummaryDto(ChangeAction.Arranged, ItemKind.Region, NamesOf(places), places.Count, null, null, null, 0));
  }

  /// <inheritdoc />
  public void ResetRegions(CodeScopeRef level, IReadOnlyList<ItemId>? regionIds)
  {
    Edit(nameof(ResetRegions));
    List<RegionDto> reset = Current.Regions.Where(region => regionIds is null || regionIds.Contains(region.Id)).ToList();
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => reset.Contains(region) ? region with { Levels = region.Levels.Where(saved => saved.Level != level).ToList() } : region)
        .ToList(),
    };
    MarkChanged(null, new ChangeSummaryDto(ChangeAction.LayoutReset, ItemKind.Region, reset.Select(region => region.Name).ToList(), reset.Count, null, null, null, 0));
  }

  /// <summary>
  /// What <see cref="SurroundCheckFor"/> answers: allowed, with nothing dropped, unless changed.
  /// </summary>
  public MoveToRegionCheckDto SurroundCheck { get; set; } =
    new MoveToRegionCheckDto(null, Array.Empty<PlacementDto>(), Array.Empty<IntegrationDto>());

  /// <summary>
  /// Why <see cref="RegionTargetsFor"/> refuses each of these hollow regions' middles; it allows every
  /// other one.
  /// </summary>
  public Dictionary<ItemId, string> RefusedMiddles { get; } = new Dictionary<ItemId, string>();

  /// <inheritdoc />
  public void SurroundRegion(ItemId id, ItemId? outerId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    Edit(nameof(SurroundRegion));
    MovePlaces.Add(places);
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => region.Id == id ? region with { SurroundedById = outerId, ParentId = null } : region)
        .Select(region => region.MiddleRegionId == id ? region with { MiddleRegionId = null } : region)
        .Select(region => region.Id == outerId ? region with { MiddleRegionId = id } : region)
        .Select(region => WithPlace(region, level, places))
        .ToList(),
    };
    ChangeAction action = outerId is null ? ChangeAction.TakenOutOfMiddle : ChangeAction.PutInMiddle;
    MarkChanged(null, SummaryOf(action, ItemKind.Region, id.Value));
  }

  /// <inheritdoc />
  public MoveToRegionCheckDto SurroundCheckFor(ItemId id, ItemId? outerId) => SurroundCheck;

  /// <inheritdoc />
  public void AddSubRegion(ItemId id, string name, string? description, RegionColor? color, ItemId parentId, CodeScopeRef level)
  {
    Edit(nameof(AddSubRegion));
    RegionLevels.Add(level);
    int order = Current.Regions.Count(other => other.IsSubRegion && other.ParentId == parentId) + 1;
    RegionDto region = new RegionDto(
      id,
      name,
      description,
      null,
      false,
      true,
      color ?? SuggestedRegionColor,
      parentId,
      null,
      null,
      Array.Empty<PlacementDto>(),
      new[] { new RegionPlacementOnLevelDto(level, new RegionArrangementDto(), order) });
    Current = Current with { Regions = Current.Regions.Append(region).ToList() };
    MarkChanged(null, SummaryOf(ChangeAction.Added, ItemKind.Region, name));
  }

  /// <inheritdoc />
  public void MakeSubRegion(ItemId id)
  {
    Edit(nameof(MakeSubRegion));
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => region.Id == id ? region with { IsSubRegion = true, Shape = null, IsHollow = false } : region)
        .ToList(),
    };
    MarkChanged(null, SummaryOf(ChangeAction.MadeSubRegion, ItemKind.Region, id.Value));
  }

  /// <summary>
  /// The sub-region and the one it goes after (null for first) of each <see cref="MoveSubRegion"/>, in order.
  /// </summary>
  public List<(ItemId Id, ItemId? AfterId)> SubRegionMoves { get; } = new List<(ItemId Id, ItemId? AfterId)>();

  /// <inheritdoc />
  public void MoveSubRegion(ItemId id, ItemId? afterId, CodeScopeRef level)
  {
    Edit(nameof(MoveSubRegion));
    SubRegionMoves.Add((id, afterId));
    MarkChanged(null, SummaryOf(ChangeAction.Reordered, ItemKind.Region, id.Value));
  }

  /// <summary>
  /// The sub-regions given with each <see cref="ShareRegionEqually"/>, in order; null for all on the level.
  /// </summary>
  public List<IReadOnlyList<ItemId>?> EqualShares { get; } = new List<IReadOnlyList<ItemId>?>();

  /// <inheritdoc />
  public void ShareRegionEqually(ItemId id, CodeScopeRef level, IReadOnlyList<ItemId>? subRegionIds)
  {
    Edit(nameof(ShareRegionEqually));
    EqualShares.Add(subRegionIds);
    MarkChanged(null, SummaryOf(ChangeAction.SharedEqually, ItemKind.Region, id.Value));
  }

  private static RegionDto WithPlace(RegionDto region, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    if (places.LastOrDefault(place => place.RegionId == region.Id) is not RegionPlaceDto given)
    {
      return region;
    }

    int? order = region.Levels.FirstOrDefault(saved => saved.Level == level)?.Order;
    RegionPlacementOnLevelDto placement = new RegionPlacementOnLevelDto(level, given.Arrangement, order);
    return region with { Levels = region.Levels.Where(saved => saved.Level != level).Append(placement).ToList() };
  }

  private static IReadOnlyList<string> NamesOf(IReadOnlyList<RegionPlaceDto> places) => places.Select(place => place.RegionId.Value).ToList();

  /// <summary>
  /// What <see cref="MoveToRegionCheckFor"/> answers: allowed, with nothing dropped, unless changed.
  /// </summary>
  public MoveToRegionCheckDto MoveToRegionCheck { get; set; } =
    new MoveToRegionCheckDto(null, Array.Empty<PlacementDto>(), Array.Empty<IntegrationDto>());

  /// <summary>
  /// Why <see cref="RegionTargetsFor"/> refuses each of these regions; it allows every other one.
  /// </summary>
  public Dictionary<ItemId, string> RefusedRegions { get; } = new Dictionary<ItemId, string>();

  /// <summary>
  /// What <see cref="PlacementsDroppedByMove"/> answers: nothing unless changed.
  /// </summary>
  public IReadOnlyList<PlacementDto> PlacementsDropped { get; set; } = Array.Empty<PlacementDto>();

  /// <summary>
  /// The places given with each <see cref="MoveToRegion"/>, in order.
  /// </summary>
  public List<IReadOnlyList<RegionPlaceDto>> MovePlaces { get; } = new List<IReadOnlyList<RegionPlaceDto>>();

  /// <inheritdoc />
  public void MoveToRegion(IReadOnlyList<CodeBoxRef> items, ItemId? regionId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    Edit(nameof(MoveToRegion));
    MovePlaces.Add(places);
    HashSet<ItemId> movedIds = items.Where(item => item.Owner.RegionId is not null).Select(item => item.Owner.RegionId!).ToHashSet();
    List<CodeBoxRef> nodes = items.Where(item => item.Owner.RegionId is null).ToList();
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => movedIds.Contains(region.Id) ? region with { ParentId = regionId } : region)
        .Select(region => WithNodesMoved(region, nodes, regionId))
        .ToList(),
    };
    ChangeAction action = regionId is null ? ChangeAction.TakenOutOfRegion : ChangeAction.PlacedInRegion;
    List<string> names = items.Select(item => item.Owner.RegionId?.Value ?? item.Key?.Value ?? "").ToList();
    MarkChanged(null, new ChangeSummaryDto(action, null, names, names.Count, regionId?.Value, null, null, 0));
  }

  /// <inheritdoc />
  public MoveToRegionCheckDto MoveToRegionCheckFor(IReadOnlyList<CodeBoxRef> items, ItemId? regionId) => MoveToRegionCheck;

  /// <inheritdoc />
  public RegionTargetsDto RegionTargetsFor(IReadOnlyList<CodeBoxRef> items)
  {
    Dictionary<ItemId, string?> reasons = Current.Regions.ToDictionary(region => region.Id, region => RefusedRegions.GetValueOrDefault(region.Id));
    Dictionary<ItemId, string?> middleReasons = Current.Regions
      .Where(region => region.IsHollow)
      .ToDictionary(region => region.Id, region => RefusedMiddles.GetValueOrDefault(region.Id));
    return new RegionTargetsDto(reasons, middleReasons);
  }

  /// <inheritdoc />
  public IReadOnlyList<PlacementDto> PlacementsDroppedByMove(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent) => PlacementsDropped;

  private static RegionDto WithNodesMoved(RegionDto region, IReadOnlyList<CodeBoxRef> nodes, ItemId? regionId)
  {
    IEnumerable<PlacementDto> kept = region.Placements.Where(placement => !nodes.Contains(placement.Node));
    IEnumerable<PlacementDto> joining = region.Id == regionId
      ? nodes.Select(node => new PlacementDto(node, node.Key?.Value ?? "", "", region.Id, region.Name, true))
      : Array.Empty<PlacementDto>();
    return region with { Placements = kept.Concat(joining).ToList() };
  }

  /// <inheritdoc />
  public void EditRegion(ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color)
  {
    Edit(nameof(EditRegion));
    RegionDto old = RegionWithId(currentId);
    ItemId? letGoId = isHollow ? null : old.MiddleRegionId;
    RegionDto edited = old with
    {
      Id = id,
      Name = name,
      Description = description,
      Shape = shape,
      IsHollow = isHollow,
      Color = color,
      MiddleRegionId = isHollow ? old.MiddleRegionId : null,
    };
    Current = Current with
    {
      Regions = Current.Regions
        .Select(region => region.Id == currentId ? edited : region)
        .Select(region => region.Id == letGoId ? region with { SurroundedById = null } : region)
        .Select(region => region.ParentId == currentId ? region with { ParentId = id } : region)
        .Select(region => region.SurroundedById == currentId ? region with { SurroundedById = id } : region)
        .Select(region => region.MiddleRegionId == currentId ? region with { MiddleRegionId = id } : region)
        .ToList(),
    };
    ChangeAction action = old.Name == name ? ChangeAction.Edited : ChangeAction.Renamed;
    string? newName = action == ChangeAction.Renamed ? name : null;
    ChangeSummaryDto summary = new ChangeSummaryDto(action, ItemKind.Region, new[] { old.Name }, 1, newName, null, null, 0);
    MarkChanged(IdChange(ItemKind.Region, null, currentId, id), summary);
  }

  /// <inheritdoc />
  public void SetRegionColor(ItemId id, RegionColor color)
  {
    Edit(nameof(SetRegionColor));
    RegionDto old = RegionWithId(id);
    Current = Current with { Regions = Current.Regions.Select(region => region.Id == id ? region with { Color = color } : region).ToList() };
    MarkChanged(null, SummaryOf(ChangeAction.Edited, ItemKind.Region, old.Name));
  }

  /// <inheritdoc />
  public void RemoveRegion(ItemId id)
  {
    Edit(nameof(RemoveRegion));
    string name = RegionWithId(id).Name;
    TakeOutRegions(new[] { id });
    MarkChanged(null, SummaryOf(ChangeAction.Removed, ItemKind.Region, name));
  }

  /// <inheritdoc />
  public RegionRemovalCheckDto RegionRemovalCheckFor(IReadOnlyList<ItemId> regionIds)
  {
    List<RegionDto> nested = Current.Regions.Where(region => !regionIds.Contains(region.Id) && IsNestedInAny(region, regionIds)).ToList();
    HashSet<ItemId> gone = regionIds.Concat(nested.Select(region => region.Id)).ToHashSet();
    return new RegionRemovalCheckDto(nested, Current.Integrations.Where(link => TouchesRegion(link, gone)).ToList());
  }

  // Takes out regions with the ones nested in them and their connections. Their nodes go to no region.
  private void TakeOutRegions(IReadOnlyList<ItemId> regionIds)
  {
    HashSet<ItemId> gone = RegionRemovalCheckFor(regionIds).NestedRegions.Select(region => region.Id).Concat(regionIds).ToHashSet();
    Current = Current with
    {
      Regions = Current.Regions.Where(region => !gone.Contains(region.Id)).ToList(),
      Integrations = Current.Integrations.Where(link => !TouchesRegion(link, gone)).ToList(),
    };
  }

  private bool IsNestedInAny(RegionDto region, IReadOnlyList<ItemId> ids)
  {
    RegionDto? parent = Current.Regions.FirstOrDefault(other => other.Id == region.ParentId);
    return parent is not null && (ids.Contains(parent.Id) || IsNestedInAny(parent, ids));
  }

  private static bool TouchesRegion(IntegrationDto link, HashSet<ItemId> ids)
  {
    return link.Link.Source.Kind == ItemKind.Region && (ids.Contains(link.Link.Source.Id!) || ids.Contains(link.Link.Target.Id!));
  }

  private RegionDto RegionWithId(ItemId id)
  {
    return Current.Regions.FirstOrDefault(region => region.Id == id)
      ?? throw new DomainRuleException($"There's no region with the ID \"{id}\".");
  }
}
