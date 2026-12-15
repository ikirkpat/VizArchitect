using VizArchitect.Core.Api;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class DiffMarksDtoTests
{
  private static readonly (bool PrimarilyNodes, bool ShowRemoved)[] AllSettings =
  {
    (false, true),
    (true, true),
    (false, false),
    (true, false),
  };

  [Theory]
  [InlineData(false, true)]
  [InlineData(true, true)]
  [InlineData(false, false)]
  [InlineData(true, false)]
  public void IsOutside_PicksTheAnswerForEachSetting(bool primarilyNodes, bool showRemoved)
  {
    // Given
    bool isOutside = !primarilyNodes && showRemoved;
    bool isOutsidePrimary = primarilyNodes && showRemoved;
    bool isOutsideLessRemoved = !primarilyNodes && !showRemoved;
    bool isOutsidePrimaryLessRemoved = primarilyNodes && !showRemoved;
    DiffMarksDto marks = new DiffMarksDto(isOutside, isOutsidePrimary, isOutsideLessRemoved, isOutsidePrimaryLessRemoved);

    // When
    bool isOutsideForSetting = marks.IsOutside(primarilyNodes, showRemoved);
    bool isOutsideForAnyOtherSetting = AllSettings
      .Where(setting => setting != (primarilyNodes, showRemoved))
      .Any(setting => marks.IsOutside(setting.PrimarilyNodes, setting.ShowRemoved));

    // Then
    Assert.True(isOutsideForSetting);
    Assert.False(isOutsideForAnyOtherSetting);
  }

  [Fact]
  public void Default_IsInsideForEverySetting()
  {
    // Given
    DiffMarksDto marks = default;

    // When
    bool isOutsideForAnySetting = AllSettings.Any(setting => marks.IsOutside(setting.PrimarilyNodes, setting.ShowRemoved));

    // Then
    Assert.False(isOutsideForAnySetting);
  }
}
