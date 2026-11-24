using VizArchitect.Core.Editing;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.Core.Tests.Editing;

public class OpenSystemTests
{
  [Fact]
  public void Apply_AddsChangeToPendingAndRaisesChanged()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ChangeForTest change = new ChangeForTest(false);
    int timesChanged = 0;
    openSystem.Changed += (sender, args) => timesChanged++;

    // When
    openSystem.Apply(change);

    // Then
    Assert.Equal(new ISystemChange[] { change }, openSystem.PendingChanges);
    Assert.True(change.WasApplied);
    Assert.Equal(1, timesChanged);
  }

  [Fact]
  public void Apply_WhenChangeBreaksARule_KeepsPendingAsItWasAndRethrows()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ChangeForTest change = new ChangeForTest(true);

    // When / Then
    Assert.Throws<DomainRuleException>(() => openSystem.Apply(change));
    Assert.Empty(openSystem.PendingChanges);
  }

  [Fact]
  public void HasUnsavedChanges_IsTrueOnlyWhilePendingIsNotEmpty()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    bool hadUnsavedChangesBefore = openSystem.HasUnsavedChanges;

    // When
    openSystem.Apply(new ChangeForTest(false));

    // Then
    Assert.False(hadUnsavedChangesBefore);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  private static OpenSystem NewOpenSystem()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    return new OpenSystem(system, null, store, settings);
  }

  /// <summary>
  /// A stand-in change, so these tests don't depend on any real change. It records being applied,
  /// or breaks a rule when told to.
  /// </summary>
  private sealed class ChangeForTest : ISystemChange
  {
    private readonly bool shouldBreakARule;

    public ChangeForTest(bool shouldBreakARule)
    {
      this.shouldBreakARule = shouldBreakARule;
    }

    public bool WasApplied { get; private set; }

    public IReadOnlyList<ItemRef> FilesToWrite { get; } = new[] { ItemRef.TheSystem };

    public IReadOnlyList<ItemRef> FilesToDelete { get; } = Array.Empty<ItemRef>();

    public void ApplyTo(SoftwareSystem system)
    {
      if (shouldBreakARule)
      {
        throw new DomainRuleException("Broken on purpose.");
      }

      WasApplied = true;
    }
  }
}
