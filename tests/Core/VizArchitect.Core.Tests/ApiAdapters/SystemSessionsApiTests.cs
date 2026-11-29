using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class SystemSessionsApiTests
{
  [Fact]
  public void CreateNew_ReturnsTheNewSystemAsUnsavedWork()
  {
    // Given
    SystemSessionsApi sessions = NewSessions(new FakeSystemFolderStore());

    // When
    IOpenSystem openSystem = sessions.CreateNew("shop", "Shop", "Online store");

    // Then
    Assert.Equal("shop", openSystem.Current.Id.Value);
    Assert.Equal("Shop", openSystem.Current.Name);
    Assert.Equal("Online store", openSystem.Current.Description);
    Assert.Null(openSystem.FolderPath);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public void CreateNew_WithABadId_ThrowsDomainRuleException()
  {
    // Given
    SystemSessionsApi sessions = NewSessions(new FakeSystemFolderStore());

    // When / Then
    Assert.Throws<DomainRuleException>(() => sessions.CreateNew("Not An Id", "Shop", null));
  }

  [Fact]
  public async Task Open_ReturnsTheSavedSystemWithNoUnsavedWork()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath("/systems/shop");
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessionsApi sessions = NewSessions(store);

    // When
    IOpenSystem openSystem = await sessions.Open(folderPath);

    // Then
    Assert.Equal("Shop", openSystem.Current.Name);
    Assert.Equal(folderPath, openSystem.FolderPath);
    Assert.False(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public async Task Open_AFolderThatCannotBeRead_ThrowsSystemFolderException()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.LoadFailure = new SystemFolderException("This folder isn't a system folder.");
    SystemSessionsApi sessions = NewSessions(store);

    // When / Then
    await Assert.ThrowsAsync<SystemFolderException>(() => sessions.Open(Path.GetFullPath("/systems/none")));
  }

  [Fact]
  public void CheckFolder_GivesTheStoresAnswer()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.AnswerFolderCheck(FolderCheck.Usable());
    store.AnswerFolderCheck(FolderCheck.NotUsable("This folder isn't empty."));
    SystemSessionsApi sessions = NewSessions(store);

    // When
    FolderCheckDto usable = sessions.CheckFolder(Path.GetFullPath("/systems/new"));
    FolderCheckDto notUsable = sessions.CheckFolder(Path.GetFullPath("/systems/full"));

    // Then
    Assert.Equal(new FolderCheckDto(true, null), usable);
    Assert.Equal(new FolderCheckDto(false, "This folder isn't empty."), notUsable);
  }

  private static SystemSessionsApi NewSessions(FakeSystemFolderStore store)
  {
    SystemSessions sessions = new SystemSessions(store, new FakeCodeLocationSettings());
    return new SystemSessionsApi(sessions, Array.Empty<ICodeAdapter>());
  }
}
