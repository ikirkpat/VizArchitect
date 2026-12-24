using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class RegionPastelPickerTests
{
  [Fact]
  public void PickFor_WithSomeUsed_PicksAnUnusedPastel()
  {
    // Given
    IReadOnlyList<RegionColor> pastels = RegionPastelPicker.Pastels;
    RegionColor unused = pastels[4];
    RegionColor custom = RegionColor.Parse("#123456");
    List<RegionColor> used = pastels.Where(pastel => pastel != unused).Append(custom).ToList();
    RegionPastelPicker picker = new RegionPastelPicker(count => count - 1);

    // When
    RegionColor picked = picker.PickFor(used);

    // Then
    Assert.Equal(unused, picked);
  }

  [Fact]
  public void PickFor_WithAllUsed_PicksAnyPastel()
  {
    // Given
    IReadOnlyList<RegionColor> pastels = RegionPastelPicker.Pastels;
    RegionPastelPicker picker = new RegionPastelPicker(count => count - 1);

    // When
    RegionColor picked = picker.PickFor(pastels);

    // Then
    Assert.Equal(pastels[^1], picked);
    Assert.Equal(pastels.Count, pastels.Distinct().Count());
  }
}
