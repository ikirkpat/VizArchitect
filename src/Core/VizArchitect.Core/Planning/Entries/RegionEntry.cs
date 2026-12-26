using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Planning.Entries;

/// <summary>
/// A region a plan adds, removes or changes: its details, what it's in and around, and how it's arranged on
/// each map level. The nodes placed in it are separate entries (<see cref="RegionPlacementEntry"/>). Its
/// fields name other regions and levels the way the actual state does.
/// </summary>
public sealed record RegionEntry(PlanItemRef Item, PlanEntryChange Change, IReadOnlyDictionary<string, string?> Fields)
  : PlanEntry(Item, Change, Fields)
{
  private const int RegionDepth = 1;

  /// <inheritdoc />
  protected override int Depth => RegionDepth;

  /// <inheritdoc />
  public override IReadOnlyDictionary<string, string?>? FieldsIn(SoftwareSystem system, PlanItemRef place)
  {
    Region? region = system.Regions.FirstOrDefault(candidate => candidate.Id == place.Id);
    return region is null ? null : RegionFields.Of(region);
  }

  /// <inheritdoc />
  public override PlanEntry WithItemsNamed(Func<PlanItemRef, PlanItemRef> map) => this with { Fields = RegionFields.WithItemsNamed(Fields, map) };

  /// <inheritdoc />
  protected override PlanEntry ResolvedThrough(ShownPlaces places) => WithItemsNamed(places.ShownOf);

  /// <inheritdoc />
  protected override void Add(SoftwareSystem shown, PlanItemRef place)
  {
    shown.AddPlannedRegion(RegionFields.ToRegion(place.Id!, Fields, Array.Empty<PlacedNode>()));
  }

  /// <inheritdoc />
  protected override PlanItemRef Edit(SoftwareSystem shown, PlanItemRef place)
  {
    Region current = shown.RegionWithId(place.Id!);
    Dictionary<string, string?> fields = RegionFields.Of(current).ToDictionary(field => field.Key, field => field.Value);
    foreach ((string name, string? value) in Fields)
    {
      fields[name] = value;
    }

    Region changed = RegionFields.ToRegion(IdOr(current.Id), fields, current.Nodes);
    shown.EditPlannedRegion(current.Id, changed);
    return PlanItemRef.ForRegion(changed.Id);
  }
}
