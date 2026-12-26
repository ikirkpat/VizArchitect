using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Moves, resizes and turns regions on a map level, all or none.
/// </summary>
public sealed class ArrangeRegionsChange : RegionChange
{
  private readonly IReadOnlyList<RegionPlace> places;

  /// <summary>
  /// Creates the change.
  /// </summary>
  /// <param name="places">The arrangements.</param>
  public ArrangeRegionsChange(IReadOnlyList<RegionPlace> places)
  {
    this.places = places;
  }

  /// <inheritdoc />
  protected override ChangeSummary Change(SoftwareSystem system)
  {
    system.ArrangeRegions(places);

    List<string> names = places.Select(place => NameOf(place.RegionId, system)).ToList();
    return ChangeSummary.ForMany(ChangeAction.Arranged, ItemKind.Region, names);
  }
}
