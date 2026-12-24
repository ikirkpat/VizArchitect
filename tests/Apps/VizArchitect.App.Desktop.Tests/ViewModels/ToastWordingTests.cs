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
