using VizArchitect.Core.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Planning;

public class PlanStatusSetTests
{
  private static readonly PlanStatusSet New = new PlanStatusSet(new[] { PlanStatus.New }, null);
  private static readonly PlanStatusSet Removed = new PlanStatusSet(new[] { PlanStatus.Removed }, null);

  [Fact]
  public void Combine_OnlyNewAmongTheChanged_IsNew()
  {
    // When
    PlanStatusSet combined = PlanStatusSet.Combine(new[] { New, PlanStatusSet.Unchanged, New });

    // Then
    Assert.Equal(new[] { PlanStatus.New }, combined.Statuses);
  }

  [Fact]
  public void Combine_OnlyRemovedAmongTheChanged_IsRemoved()
  {
    // When
    PlanStatusSet combined = PlanStatusSet.Combine(new[] { Removed, PlanStatusSet.Unchanged });

    // Then
    Assert.Equal(new[] { PlanStatus.Removed }, combined.Statuses);
  }

  [Fact]
  public void Combine_MixedChanges_IsModified()
  {
    // When
    PlanStatusSet combined = PlanStatusSet.Combine(new[] { New, Removed });

    // Then
    Assert.Equal(new[] { PlanStatus.Modified }, combined.Statuses);
  }

  [Fact]
  public void Combine_NothingChanged_IsUnchanged()
  {
    // When
    PlanStatusSet combined = PlanStatusSet.Combine(new[] { PlanStatusSet.Unchanged });

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, combined.Statuses);
  }
}
