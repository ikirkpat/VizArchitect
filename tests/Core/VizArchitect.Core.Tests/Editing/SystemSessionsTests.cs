using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.Core.Tests.Editing;

public class SystemSessionsTests
{
  [Fact]
  public void CreateNew_ReturnsSystemWithOneCreateSystemChangePendingAndNoFolder()
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());

    // When
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", "Online store");

    // Then
    Assert.Equal(ItemId.Parse("shop"), openSystem.System.Id);
    Assert.Equal("Shop", openSystem.System.Name);
    Assert.Equal("Online store", openSystem.System.Description);
    Assert.Null(openSystem.FolderPath);
    ISystemChange change = Assert.Single(openSystem.PendingChanges);
    Assert.IsType<CreateSystemChange>(change);
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
  }

  [Fact]
  public void CreateNew_RejectsAnInvalidId()
  {
    // Given
    SystemSessions sessions = new SystemSessions(new FakeSystemFolderStore(), new FakeCodeLocationSettings());

    // When / Then
    Assert.Throws<DomainRuleException>(() => sessions.CreateNew("Online Shop", "Shop", null));
  }
}
