using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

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

  [Fact]
  public async Task Open_ReturnsTheLoadedSystemWithItsFolderAndNoPendingChanges()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = "/systems/shop";
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, saved);
    SystemSessions sessions = new SystemSessions(store, new FakeCodeLocationSettings());

    // When
    OpenSystem openSystem = await sessions.Open(folderPath);

    // Then
    Assert.Same(saved, openSystem.System);
    Assert.Equal(folderPath, openSystem.FolderPath);
    Assert.Empty(openSystem.PendingChanges);
  }

  [Fact]
  public async Task Open_LoadsThisMachinesCodeLocationForTheFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeCodeLocationSettings settings = new FakeCodeLocationSettings();
    string folderPath = "/systems/shop";
    string codePath = "/code/shop";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    await settings.SetPath(folderPath, codePath);
    SystemSessions sessions = new SystemSessions(store, settings);

    // When
    OpenSystem openSystem = await sessions.Open(folderPath);

    // Then
    Assert.Equal(codePath, openSystem.CodeLocation);
  }
}

