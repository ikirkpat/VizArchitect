using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// The regions drawn on the map: adding and changing them, and the checks a front end makes first.
/// </summary>
public sealed partial class OpenSystemApi
{
  private const string OneRegionInAMiddleReason = "Only one region can go in a hollow region's middle.";

  private readonly RegionPastelPicker pastelPicker = new RegionPastelPicker(Random.Shared.Next);

  /// <inheritdoc />
  public IReadOnlyList<RegionColor> RegionPastels => RegionPastelPicker.Pastels;

  /// <inheritdoc />
  public RegionColor RegionColorFor(CodeScopeRef level) => UnusedColorOn(level, snapshot.Shown);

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
    openSystem.Writes.Run(() =>
    {
      MapLevelKey home = SystemMapper.ToLevel(level);
      RegionColor pickedColor = color ?? UnusedColorOn(level, ShownSystem);
      RegionArrangement[] arrangements = arrangement is null
        ? Array.Empty<RegionArrangement>()
        : new[] { RegionMapper.ToDomain(arrangement, home) };
      Region region = new Region(id, name, pickedColor, home)
      {
        Description = description,
        Shape = shape,
        IsHollow = isHollow,
        ParentId = parentId,
        Arrangements = arrangements,
      };
      ApplyToRegions(new AddRegionChange(region, surroundedById));
    });
  }

  /// <inheritdoc />
  public void EditRegion(ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color)
  {
    ChangeRegions(() => new EditRegionChange(currentId, id, name, description, shape, isHollow, color));
  }

  /// <inheritdoc />
  public void SetRegionColor(ItemId id, RegionColor color)
  {
    ChangeRegions(() =>
    {
      Region region = ShownSystem.RegionWithId(id);
      return new EditRegionChange(id, id, region.Name, region.Description, region.Shape, region.IsHollow, color);
    });
  }

  /// <inheritdoc />
  public void RemoveRegion(ItemId id)
  {
    openSystem.Writes.Run(() =>
    {
      if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
      {
        openSystem.Apply(new RemoveRegionChange(id));
        return;
      }

      string name = ShownSystem.RegionWithId(id).Name;
      ChangeSummary summary = ChangeSummary.ForOne(ChangeAction.Removed, ItemKind.Region, name);
      openSystem.Apply(new SetPlanEntryChange(planPlace, PlannedRemovalsOf(new[] { id }), openSystem.Clock, summary));
    });
  }

  /// <inheritdoc />
  public RegionRemovalCheckDto RegionRemovalCheckFor(IReadOnlyList<ItemId> regionIds)
  {
    ReadSnapshot read = snapshot;
    RegionRemoval removal = read.Shown.WhatRemovingRegionsRemoves(regionIds);
    HashSet<ItemId> nestedIds = removal.Nested.Select(region => region.Id).ToHashSet();
    List<RegionDto> nested = RegionMapper.ToDtos(read.Shown, null).Where(region => nestedIds.Contains(region.Id)).ToList();
    List<IntegrationDto> connections = removal.Connections.Select(link => SystemMapper.ToDto(link, read.Planned)).ToList();
    return new RegionRemovalCheckDto(nested, connections);
  }

  /// <inheritdoc />
  public void MoveToRegion(IReadOnlyList<CodeBoxRef> items, ItemId? regionId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    openSystem.Writes.Run(() =>
    {
      MapLevelKey levelKey = SystemMapper.ToLevel(level);
      ApplyToRegions(new MoveToRegionChange(MoveOf(items, regionId), levelKey, PlacesOn(levelKey, places)));
    });
  }

  /// <inheritdoc />
  public void ArrangeRegions(CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    ChangeRegions(() => new ArrangeRegionsChange(PlacesOn(SystemMapper.ToLevel(level), places)));
  }

  /// <inheritdoc />
  public void ResetRegions(CodeScopeRef level, IReadOnlyList<ItemId>? regionIds)
  {
    openSystem.Writes.Run(() =>
    {
      MapLevelKey levelKey = SystemMapper.ToLevel(level);
      if (ShownSystem.RegionsArrangedOn(levelKey, regionIds).Count == 0)
      {
        return;
      }

      ApplyToRegions(new ResetRegionsChange(levelKey, regionIds));
    });
  }

  /// <inheritdoc />
  public void SurroundRegion(ItemId id, ItemId? outerId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    MapLevelKey levelKey = SystemMapper.ToLevel(level);
    ChangeRegions(() => new SurroundRegionChange(id, outerId, levelKey, PlacesOn(levelKey, places)));
  }

  /// <inheritdoc />
  public MoveToRegionCheckDto SurroundCheckFor(ItemId id, ItemId? outerId) => CheckOf(shown => shown.WhatSurroundingDrops(id, outerId));

  /// <inheritdoc />
  public void AddSubRegion(ItemId id, string name, string? description, RegionColor? color, ItemId parentId, CodeScopeRef level)
  {
    ChangeRegions(() =>
    {
      RegionColor pickedColor = color ?? UnusedColorOn(level, ShownSystem);
      Region region = new Region(id, name, pickedColor, SystemMapper.ToLevel(level)) { Description = description, ParentId = parentId };
      return new AddSubRegionChange(region);
    });
  }

  /// <inheritdoc />
  public void MakeSubRegion(ItemId id) => ChangeRegions(() => new MakeSubRegionChange(id));

  /// <inheritdoc />
  public void MoveSubRegion(ItemId id, ItemId? afterId, CodeScopeRef level)
  {
    ChangeRegions(() => new MoveSubRegionChange(id, afterId, SystemMapper.ToLevel(level)));
  }

  /// <inheritdoc />
  public void ShareRegionEqually(ItemId id, CodeScopeRef level, IReadOnlyList<ItemId>? subRegionIds)
  {
    IReadOnlyList<ItemId>? sharing = subRegionIds ?? SubRegionsShownOn(level, id);
    ChangeRegions(() => new ShareRegionEquallyChange(id, sharing, SystemMapper.ToLevel(level)));
  }

  /// <inheritdoc />
  public MoveToRegionCheckDto MoveToRegionCheckFor(IReadOnlyList<CodeBoxRef> items, ItemId? regionId)
  {
    return CheckOf(shown => shown.WhatMoveDrops(MoveOf(items, regionId)));
  }

  private MoveToRegionCheckDto CheckOf(Func<SoftwareSystem, RegionMoveDrops> dropsOf)
  {
    ReadSnapshot read = snapshot;
    try
    {
      RegionMoveDrops drops = dropsOf(read.Shown);
      List<IntegrationDto> connections = drops.Connections.Select(link => SystemMapper.ToDto(link, read.Planned)).ToList();
      return new MoveToRegionCheckDto(null, PlacementsOf(drops.Placements, read.Shown), connections);
    }
    catch (DomainRuleException exception)
    {
      return new MoveToRegionCheckDto(exception.Message, Array.Empty<PlacementDto>(), Array.Empty<IntegrationDto>());
    }
  }

  /// <inheritdoc />
  public RegionTargetsDto RegionTargetsFor(IReadOnlyList<CodeBoxRef> items)
  {
    IReadOnlyList<Region> regions = snapshot.Shown.Regions;
    Dictionary<ItemId, string?> reasons = regions.ToDictionary(
      region => region.Id,
      region => MoveToRegionCheckFor(items, region.Id).RefusedReason);
    ItemId? onlyRegionId = items.Count == 1 ? items[0].Owner.RegionId : null;
    Dictionary<ItemId, string?> middleReasons = regions.Where(region => region.IsHollow).ToDictionary(
      region => region.Id,
      region => onlyRegionId is null ? OneRegionInAMiddleReason : SurroundCheckFor(onlyRegionId, region.Id).RefusedReason);
    return new RegionTargetsDto(reasons, middleReasons);
  }

  /// <inheritdoc />
  public IReadOnlyList<PlacementDto> PlacementsDroppedByMove(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent)
  {
    SoftwareSystem shown = snapshot.Shown;
    List<RegionItem> items = nodes.Select(ItemOf).ToList();
    return PlacementsOf(shown.PlacementsDroppedByMove(items, ItemOf(toParent)), shown);
  }

  private void ChangeRegions(Func<ISystemChange> changeOf)
  {
    openSystem.Writes.Run(() =>
    {
      ApplyToRegions(changeOf());
    });
  }

  // The sub-regions of a region that a level shows; null for all of them when it shows none.
  private IReadOnlyList<ItemId>? SubRegionsShownOn(CodeScopeRef level, ItemId id)
  {
    CodeMapRequest request = new CodeMapRequest(level, Array.Empty<CodeBoxRef>(), false, ShowsRegions: true);
    CodeBoxDto? region = CodeMapFor(request).Boxes.SelectMany(WithRegionsInside).FirstOrDefault(box => box.Ref.Owner.RegionId == id);
    List<ItemId> shown = region?.Children
      .Where(child => child.Region?.SubRegionOrder is not null)
      .Select(child => child.Ref.Owner.RegionId!)
      .ToList() ?? new List<ItemId>();
    return shown.Count == 0 ? null : shown;
  }

  private static IEnumerable<CodeBoxDto> WithRegionsInside(CodeBoxDto box)
  {
    IEnumerable<CodeBoxDto> inside = box.Children.Where(child => child.Region is not null).SelectMany(WithRegionsInside);
    return inside.Prepend(box);
  }

  private static List<RegionPlace> PlacesOn(MapLevelKey level, IReadOnlyList<RegionPlaceDto> places)
  {
    return places.Select(place => new RegionPlace(place.RegionId, RegionMapper.ToDomain(place.Arrangement, level))).ToList();
  }

  private static RegionMove MoveOf(IReadOnlyList<CodeBoxRef> items, ItemId? regionId) => new RegionMove(items.Select(ItemOf).ToList(), regionId);

  private static RegionItem ItemOf(CodeBoxRef box) => new RegionItem(SystemMapper.ToDomain(box.Owner), box.Key);

  private static IReadOnlyList<PlacementDto> PlacementsOf(IReadOnlyList<DroppedPlacement> placements, SoftwareSystem shown)
  {
    return placements.Select(placement => RegionMapper.ToDto(placement.Node, placement.Region, shown)).ToList();
  }

  // With a plan open, a change to regions goes into the plan, as the edits that lead to what it does.
  private void ApplyToRegions(ISystemChange change)
  {
    if (openSystem.OpenPlanPlace is not Planning.PlanPlace planPlace)
    {
      openSystem.Apply(change);
      return;
    }

    SoftwareSystem shown = ShownSystem;
    SoftwareSystem after = shown.Copy();
    change.ApplyTo(after);
    (ItemId From, ItemId To)? renamed = change is EditRegionChange edit ? (edit.CurrentId, edit.Id) : null;
    IReadOnlyList<Planning.PlanEdit> edits = Planning.RegionPlanEdits.Between(shown, after, renamed);
    if (edits.Count > 0)
    {
      openSystem.Apply(new SetPlanEntryChange(planPlace, edits, openSystem.Clock, change.Summary));
    }
  }

  // A region the plan added is gone, with what it did to the others. Any other stays, marked removed with
  // everything in it.
  private List<Planning.PlanEdit> PlannedRemovalsOf(IReadOnlyList<ItemId> regionIds)
  {
    SoftwareSystem shown = ShownSystem;
    SoftwareSystem after = shown.Copy();
    foreach (ItemId id in regionIds.Where(IsAddedByPlan).Where(id => after.HasItem(Planning.PlanItemRef.ForRegion(id))))
    {
      after.RemoveRegion(id);
    }

    IEnumerable<Planning.PlanEdit> removals = regionIds
      .Select(Planning.PlanItemRef.ForRegion)
      .Where(after.HasItem)
      .Select(region => new Planning.PlanEdit(Planning.PlanEditKind.Remove, region, NoFields));
    return Planning.RegionPlanEdits.Between(shown, after).Concat(removals).ToList();
  }

  private bool IsAddedByPlan(ItemId regionId)
  {
    Planning.PlanItemRef region = Planning.PlanItemRef.ForRegion(regionId);
    return openSystem.PlannedView?.EntryAt(region)?.Change == Planning.PlanEntryChange.Added;
  }

  // A region belongs to a level when it was last changed or arranged there.
  private RegionColor UnusedColorOn(CodeScopeRef level, SoftwareSystem shown)
  {
    MapLevelKey key = SystemMapper.ToLevel(level);
    IEnumerable<RegionColor> used = shown.Regions
      .Where(region => region.Home == key || region.Arrangements.Any(arrangement => arrangement.Level == key))
      .Select(region => region.Color);

    return pastelPicker.PickFor(used);
  }
}
