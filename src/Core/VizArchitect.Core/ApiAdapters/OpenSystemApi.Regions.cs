using VizArchitect.Core.Api;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// The regions drawn on the map: adding and changing them, and the checks a front end makes first.
/// </summary>
public sealed partial class OpenSystemApi
{
  /// <summary>Why a region can't be changed while a plan is open.</summary>
  public const string NoRegionsInPlansReason = "Close the plan first: a plan can't change regions yet.";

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
      RequireNoPlanForRegions();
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
      openSystem.Apply(new AddRegionChange(region));
    });
  }

  private void RequireNoPlanForRegions()
  {
    if (openSystem.OpenPlanPlace is not null)
    {
      throw new DomainRuleException(NoRegionsInPlansReason);
    }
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
