using VizArchitect.Core.Planning;

namespace VizArchitect.Core.Tests.Planning;

public class PlanPlaceTests
{
  [Fact]
  public void InPlansFolder_EqualsTheSameFileName()
  {
    // Given
    PlanPlace first = PlanPlace.InPlansFolder("checkout.vap");
    PlanPlace second = PlanPlace.InPlansFolder("checkout.vap");

    // When
    bool isSame = first == second;

    // Then
    Assert.True(isSame);
    Assert.True(first.IsInPlansFolder);
    Assert.Equal("checkout.vap", first.FileName);
  }

  [Fact]
  public void AtFile_IsNotInThePlansFolder()
  {
    // Given
    string fullPath = Path.Combine(Path.GetTempPath(), "archive", "checkout.vap");

    // When
    PlanPlace place = PlanPlace.AtFile(fullPath);

    // Then
    Assert.False(place.IsInPlansFolder);
    Assert.Equal(fullPath, place.FilePath);
    Assert.Equal("checkout.vap", place.FileName);
  }
}
