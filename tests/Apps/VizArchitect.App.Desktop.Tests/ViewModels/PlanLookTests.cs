using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PlanLookTests
{
  [Fact]
  public void Of_New_IsNew()
  {
    // Given
    PlanStatusDto status = StatusOf(PlanStatus.New);

    // When
    PlanLook look = PlanLooks.Of(status);

    // Then
    Assert.Equal(PlanLook.New, look);
  }

  [Fact]
  public void Of_Removed_IsRemoved()
  {
    // Given
    PlanStatusDto status = StatusOf(PlanStatus.Removed);

    // When
    PlanLook look = PlanLooks.Of(status);

    // Then
    Assert.Equal(PlanLook.Removed, look);
  }

  [Fact]
  public void Of_RenamedModifiedOrMoved_IsChanged()
  {
    // Given
    PlanStatusDto renamed = StatusOf(PlanStatus.Renamed);
    PlanStatusDto modified = StatusOf(PlanStatus.Modified);
    PlanStatusDto renamedAndMoved = StatusOf(PlanStatus.Renamed, PlanStatus.Moved);

    // When
    PlanLook[] looks = { PlanLooks.Of(renamed), PlanLooks.Of(modified), PlanLooks.Of(renamedAndMoved) };

    // Then
    Assert.All(looks, look => Assert.Equal(PlanLook.Changed, look));
  }

  [Fact]
  public void Of_UnchangedOrNull_IsNone()
  {
    // Given
    PlanStatusDto unchanged = StatusOf(PlanStatus.Unchanged);

    // When
    PlanLook unchangedLook = PlanLooks.Of(unchanged);
    PlanLook noPlanLook = PlanLooks.Of(null);

    // Then
    Assert.Equal(PlanLook.None, unchangedLook);
    Assert.Equal(PlanLook.None, noPlanLook);
  }

  private static PlanStatusDto StatusOf(params PlanStatus[] statuses) => new PlanStatusDto(statuses, null);
}
