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
    Current = Current with { Regions = Current.Regions.Append(region).ToList() };
    MarkChanged(null, SummaryOf(ChangeAction.Added, ItemKind.Region, name));
  }
}
