using VizArchitect.Core.Storage;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Planning;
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
    SystemSessions sessions = new SystemSessions(CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), FrontEnd.Desktop);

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
  public void CreateNew_StartsAsThisMachineOnly()
  {
    // Given
    SystemSessions sessions = new SystemSessions(CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, openSystem.System.CodeArtifactsStorage);
  }

  [Fact]
  public async Task Open_AMachineOnlySystem_UsesItsCodeArtifactsFolderOnThisMachine()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath("/systems/shop");
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    string artifactsFolder = Path.GetFullPath("/elsewhere/shop-code");
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    await folders.Set(systemFilePath, artifactsFolder);
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), CorePorts.ArtifactsRoot);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), codeArtifactsPlaces: places), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

    // Then
    Assert.Equal(SystemPlaces.Apart(folderPath, artifactsFolder), openSystem.Places);
  }

  [Fact]
  public async Task Open_AThisSystemsFilesSystem_KeepsEverythingInTheSystemFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath("/systems/shop");
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    saved.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);
    store.PutSystem(folderPath, saved);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(Path.Combine(folderPath, "shop.vas"));

    // Then
    Assert.Equal(SystemPlaces.Shared(folderPath), openSystem.Places);
  }

  [Fact]
  public void CreateNew_RejectsAnInvalidId()
  {
    // Given
    SystemSessions sessions = new SystemSessions(CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When / Then
    Assert.Throws<DomainRuleException>(() => sessions.CreateNew("Online Shop", "Shop", null));
  }

  [Fact]
  public async Task Open_AttachesTheRecentPlansThatExist_AfterTheFolderPlans()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string folderPath = Path.GetFullPath("/systems/shop");
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    DateTimeOffset startedAt = FakeClock.AtTen().Now;
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    saved.AddPlan(ItemId.Parse("cache"), "Add a cache", null, Array.Empty<string>(), startedAt);
    store.PutSystem(folderPath, saved);
    string older = Path.GetFullPath("/archive/older.vap");
    string newer = Path.GetFullPath("/archive/newer.vap");
    store.PutPlanFile(older, new Plan(ItemId.Parse("older"), "Older", null, Array.Empty<string>(), startedAt, startedAt));
    store.PutPlanFile(newer, new Plan(ItemId.Parse("newer"), "Newer", null, Array.Empty<string>(), startedAt, startedAt));
    await recentPlans.Note(systemFilePath, older);
    await recentPlans.Note(systemFilePath, newer);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

    // Then
    PlanPlace[] expected = { PlanPlace.InPlansFolder("cache.vap"), PlanPlace.AtFile(newer), PlanPlace.AtFile(older) };
    Assert.Equal(expected, openSystem.System.Plans.Select(plan => plan.Place));
    Assert.Empty(openSystem.PendingChanges);
  }

  [Fact]
  public async Task Open_ARecentPlanThatCantBeRead_IsForgotten()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string folderPath = Path.GetFullPath("/systems/shop");
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    string gone = Path.GetFullPath("/archive/gone.vap");
    await recentPlans.Note(systemFilePath, gone);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

    // Then
    Assert.Empty(openSystem.System.Plans);
    Assert.Empty(await recentPlans.For(systemFilePath));
  }

  [Fact]
  public async Task Open_ReturnsTheLoadedSystemWithItsFolderAndNoPendingChanges()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = "/systems/shop";
    string systemFilePath = "/systems/shop/shop.vas";
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem(folderPath, saved);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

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
    string systemFilePath = "/systems/shop/shop.vas";
    string codePath = "/code/shop";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    await settings.SetPath(folderPath, codePath);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, settings), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

    // Then
    Assert.Equal(codePath, openSystem.CodeLocation);
  }

  [Fact]
  public async Task Open_WhenTheFolderChangesWhileItsRead_ReadsItAgain()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = "/systems/shop";
    string systemFilePath = "/systems/shop/shop.vas";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    FolderStamp beforeSave = FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", 10, DateTime.UnixEpoch) });
    FolderStamp afterSave = FolderStamp.Of(new[] { new FolderStampEntry("shop.vas", 20, DateTime.UnixEpoch) });
    store.ScriptStamps(beforeSave, afterSave, afterSave, afterSave);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open(systemFilePath);

    // Then
    Assert.Equal(2, store.LoadCount);
    Assert.Equal(afterSave, openSystem.LoadedStamp);
  }

  [Fact]
  public async Task StartEditSession_TakesASessionLockAndGivesItsToken()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    string folderPath = "/systems/shop";
    string systemFilePath = "/systems/shop/shop.vas";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), lockStore), FrontEnd.CommandLine);

    // When
    string token = await sessions.StartEditSession(systemFilePath);

    // Then
    EditLockRecord? record = lockStore.RecordIn(folderPath);
    Assert.Equal(EditLockRecord.SessionHolder, record?.Holder);
    Assert.Equal(token, record?.HolderId);
    Assert.False(string.IsNullOrWhiteSpace(token));
  }

  [Fact]
  public async Task EndEditSession_LetsGoOnlyWithThatToken()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    string folderPath = "/systems/shop";
    string systemFilePath = "/systems/shop/shop.vas";
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), lockStore), FrontEnd.CommandLine);
    string token = await sessions.StartEditSession(systemFilePath);

    // When
    Assert.Throws<EditLockedException>(() => sessions.EndEditSession(systemFilePath, "another-session"));
    bool isHeldAfterWrongToken = lockStore.RecordIn(folderPath) is not null;
    sessions.EndEditSession(systemFilePath, token);

    // Then
    Assert.True(isHeldAfterWrongToken);
    Assert.Null(lockStore.RecordIn(folderPath));
  }

  [Fact]
  public async Task Open_ASystemFile_OpensTheSystemInItsFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem saved = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    store.PutSystem("/s", saved);
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    OpenSystem openSystem = await sessions.Open("/s/shop.vas");

    // Then
    Assert.Same(saved, openSystem.System);
    Assert.Equal("/s", openSystem.FolderPath);
  }

  [Fact]
  public async Task Open_WhenFolderOfRefusesTheFile_ThrowsItsSystemFolderException()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SystemFolderException refusal = new SystemFolderException("system.json isn't a system file: system files end in .vas.");
    store.SystemFileFailure = refusal;
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    SystemFolderException failure = await Assert.ThrowsAsync<SystemFolderException>(() => sessions.Open("/s/system.json"));

    // Then
    Assert.Same(refusal, failure);
  }

  [Fact]
  public async Task StartEditSession_ASystemFile_TakesTheLockInItsFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    store.PutSystem("/s", new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), lockStore), FrontEnd.CommandLine);

    // When
    string token = await sessions.StartEditSession("/s/shop.vas");

    // Then
    EditLockRecord? record = lockStore.RecordIn("/s");
    Assert.Equal(token, record?.HolderId);
  }

  [Fact]
  public async Task EndEditSession_ASystemFile_LetsGoOfTheLockInItsFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    store.PutSystem("/s", new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), lockStore), FrontEnd.CommandLine);
    string token = await sessions.StartEditSession("/s/shop.vas");

    // When
    sessions.EndEditSession("/s/shop.vas", token);

    // Then
    Assert.Null(lockStore.RecordIn("/s"));
  }

  [Fact]
  public void SystemFileIn_AFolder_GivesTheStoresAnswer()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem("/s", new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.CommandLine);

    // When
    string systemFilePath = sessions.SystemFileIn("/s");

    // Then
    Assert.Equal(Path.Combine("/s", "shop.vas"), systemFilePath);
  }

  [Fact]
  public async Task SystemNameIn_ASystemFile_GivesTheNameFromItsFolder()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem("/s", new SoftwareSystem(ItemId.Parse("shop"), "Online Shop", null));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings()), FrontEnd.Desktop);

    // When
    string name = await sessions.SystemNameIn("/s/shop.vas");

    // Then
    Assert.Equal("Online Shop", name);
  }
}
