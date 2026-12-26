using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class ToastWordingTests
{
  [Fact]
  public void TextOf_OneItem_NamesItAndTheAction()
  {
    // Given
    ChangeSummaryDto summary = new ChangeSummaryDto(ChangeAction.LeftGroup, ItemKind.ExternalPackage, new[] { "Serilog" }, 1, "Logging", null, null, 0);

    // When
    string text = ToastWording.TextOf(summary);

    // Then
    Assert.Equal("Serilog removed from group Logging", text);
  }

  [Fact]
  public void TextOf_ARegionAdded_NamesIt()
  {
    // Given
    ChangeSummaryDto summary = new ChangeSummaryDto(ChangeAction.Added, ItemKind.Region, new[] { "Domain" }, 1, null, null, null, 0);

    // When
    string text = ToastWording.TextOf(summary);

    // Then
    Assert.Equal("Domain added", text);
  }

  [Fact]
  public void TextOf_AMoveIntoOrOutOfARegion_SaysWhichWay()
  {
    // Given
    ChangeSummaryDto placed = new ChangeSummaryDto(ChangeAction.PlacedInRegion, ItemKind.Component, new[] { "Orders" }, 1, "Domain", null, null, 0);
    ChangeSummaryDto takenOut = placed with { Action = ChangeAction.TakenOutOfRegion, TargetName = null };

    // When / Then
    Assert.Equal("Orders moved into region Domain", ToastWording.TextOf(placed));
    Assert.Equal("Orders removed from its region", ToastWording.TextOf(takenOut));
  }

  [Theory]
  [InlineData(ChangeAction.PutInMiddle, "Core moved into the middle of Ring")]
  [InlineData(ChangeAction.TakenOutOfMiddle, "Core moved out of the middle of Ring")]
  [InlineData(ChangeAction.MadeSubRegion, "Core made a sub-region")]
  [InlineData(ChangeAction.Reordered, "Core moved to a new place in its region")]
  [InlineData(ChangeAction.SharedEqually, "Core shared equally")]
  [InlineData(ChangeAction.Arranged, "Core arranged")]
  [InlineData(ChangeAction.LayoutReset, "Layout of Core reset")]
  public void TextOf_ARegionArranged_SaysHow(ChangeAction action, string expected)
  {
    // Given
    ChangeSummaryDto summary = new ChangeSummaryDto(action, ItemKind.Region, new[] { "Core" }, 1, "Ring", null, null, 0);

    // When
    string text = ToastWording.TextOf(summary);

    // Then
    Assert.Equal(expected, text);
  }

  [Fact]
  public void TextOf_UnderAPlan_EndsWithInPlanTitle()
  {
    // Given
    ChangeSummaryDto summary = new ChangeSummaryDto(ChangeAction.Added, ItemKind.Component, new[] { "Payments" }, 1, null, ItemId.Parse("next"), "Next release", 0);

    // When
    string text = ToastWording.TextOf(summary);

    // Then
    Assert.Equal("Payments added in plan Next release", text);
  }

  [Fact]
  public void TextOf_SeveralItems_SumsThemUp()
  {
    // Given
    ChangeSummaryDto summary = new ChangeSummaryDto(ChangeAction.Removed, null, new[] { "Web", "Domain", "Data" }, 3, null, null, null, 0);

    // When
    string text = ToastWording.TextOf(summary);

    // Then
    Assert.Equal("3 items removed", text);
  }
}
