using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// Which region a plan puts a node in: the region's ID in the <see cref="PlanFields.RegionId"/> field, as the
/// actual state names it, or null for none. It's applied after every other entry, so the region and the node
/// are there.
/// </summary>
public sealed record RegionPlacementEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int AfterMemberships = 4;
  private const int PlacementDepth = 0;

  /// <inheritdoc />
  public override int Rank => AfterMemberships * RanksPerChange;

  /// <inheritdoc />
  protected override int Depth => PlacementDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    return new Dictionary<string, string?> { [PlanFields.RegionId] = system.RegionOf(place.Node!)?.Id.Value };
  }

  /// <inheritdoc />
  public override PlanEntry WithItemsNamed(Func<PlanItemRef, PlanItemRef> map) => this with { Fields = RegionFields.WithItemsNamed(Fields, map) };

  /// <inheritdoc />
  protected override PlanEntry ResolvedThrough(ShownPlaces places) => WithItemsNamed(places.ShownOf);

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place) => Place(shown, place);

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    Place(shown, place);
    return place;
  }

  private void Place(SoftwareSystem shown, PlanItemRef place)
  {
    string? regionText = FieldOr(PlanFields.RegionId, null);
    ItemId? regionId = regionText is null ? null : ItemId.Parse(regionText);
    shown.PlacePlannedNode(place.Node!, regionId);
  }
}
