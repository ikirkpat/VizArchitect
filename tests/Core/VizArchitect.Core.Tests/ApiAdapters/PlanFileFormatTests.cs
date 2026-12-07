using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class PlanFileFormatTests
{
  [Fact]
  public void FileFor_APathEndingInVap_IsThatFile()
  {
    // Given
    string place = Path.Combine("archive", "2026", "checkout-rework.vap");
    ItemId id = ItemId.Parse("checkout");

    // When
    string file = PlanFileFormat.FileFor(place, id);

    // Then
    Assert.Equal(place, file);
  }

  [Fact]
  public void FileFor_AnyOtherPath_IsIdVapInThatFolder()
  {
    // Given
    string place = Path.Combine("archive", "2026");
    ItemId id = ItemId.Parse("checkout");

    // When
    string file = PlanFileFormat.FileFor(place, id);

    // Then
    string expected = Path.Combine("archive", "2026", "checkout.vap");
    Assert.Equal(expected, file);
  }
}
