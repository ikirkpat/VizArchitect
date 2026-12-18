using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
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
  public async Task PlanFileOf_GivesTheSystemFileAndPlanTheFileNames()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string planFilePath = Path.GetFullPath("/systems/shop/plans/add-payments.vap");
    string systemFilePath = Path.GetFullPath("/systems/shop/shop.vas");
    ItemId planId = ItemId.Parse("add-payments");
    store.PlanFiles[planFilePath] = new SavedPlanFile(systemFilePath, planId, "Add payments", true);
    SystemSessionsApi sessions = NewSessions(store);

    // When
    PlanFileDto planFile = await sessions.PlanFileOf(planFilePath);

    // Then
    Assert.Equal(systemFilePath, planFile.SystemFilePath);
    Assert.Equal(planId, planFile.PlanId);
  }

  [Fact]
  public async Task CopyPlan_IntoThePlansFolderNextToTheSameId_IsRefused()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string sourceFile = Path.GetFullPath("/archive/add-payments.vap");
    string systemFilePath = Path.GetFullPath("/systems/shop/shop.vas");
    ItemId planId = ItemId.Parse("add-payments");
    store.PlanFiles[sourceFile] = new SavedPlanFile(systemFilePath, planId, "Add payments", true);
    store.PlansFolderFiles[Path.GetFullPath("/systems/shop/plans/add-payments.vap")] = planId;
    SystemSessionsApi sessions = NewSessions(store);

    // When
    Task copying = sessions.CopyPlan(sourceFile, Path.GetFullPath("/systems/shop/plans/payments-again.vap"), false);

    // Then
    DomainRuleException refused = await Assert.ThrowsAsync<DomainRuleException>(() => copying);
    Assert.Contains("\"add-payments\"", refused.Message);
  }

  [Fact]
  public async Task CopyPlan_ToAFolder_NamesTheFileAfterTheId()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string sourceFile = Path.GetFullPath("/systems/shop/plans/add-payments.vap");
    string systemFilePath = Path.GetFullPath("/systems/shop/shop.vas");
    ItemId planId = ItemId.Parse("add-payments");
    store.PlanFiles[sourceFile] = new SavedPlanFile(systemFilePath, planId, "Add payments", true);
    SystemSessionsApi sessions = NewSessions(store);

    // When
    await sessions.CopyPlan(sourceFile, Path.GetFullPath("/archive"), false);

    // Then
    FakeSystemFolderStore.PlanCopy copy = Assert.Single(store.Copies);
    Assert.Equal(Path.GetFullPath("/archive/add-payments.vap"), copy.TargetPlanFile);
  }

  [Fact]
  public async Task CopyPlan_Elsewhere_IsNotedAsRecent()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeRecentPlans recentPlans = new FakeRecentPlans();
    string sourceFile = Path.GetFullPath("/systems/shop/plans/add-payments.vap");
    string systemFilePath = Path.GetFullPath("/systems/shop/shop.vas");
    store.PlanFiles[sourceFile] = new SavedPlanFile(systemFilePath, ItemId.Parse("add-payments"), "Add payments", true);
    SystemSessionsApi sessions = NewSessions(store, recentPlans);
    string copyFile = Path.GetFullPath("/archive/payments.vap");

    // When
    await sessions.CopyPlan(sourceFile, copyFile, false);

    // Then
    Assert.Equal(new[] { copyFile }, await recentPlans.For(systemFilePath));
  }

  [Fact]
  public async Task Open_ReturnsTheSavedSystemWithNoUnsavedWork()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string folderPath = Path.GetFullPath("/systems/shop");
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    SystemSessionsApi sessions = NewSessions(store);

    // When
    IOpenSystem openSystem = await sessions.Open(systemFilePath, null);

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
    await Assert.ThrowsAsync<SystemFolderException>(() => sessions.Open(Path.GetFullPath("/systems/none"), null));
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

  [Fact]
  public async Task Open_WithAnEditorId_OpensAsThatEditor()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    string folderPath = Path.GetFullPath("/systems/shop");
    string systemFilePath = Path.Combine(folderPath, "shop.vas");
    store.PutSystem(folderPath, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));
    lockStore.Put(folderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now));
    SystemSessions sessions = new SystemSessions(CorePorts.With(store, new FakeCodeLocationSettings(), lockStore, clock), FrontEnd.CommandLine);
    SystemSessionsApi api = ApiOver(sessions);

    // When
    IOpenSystem openSystem = await api.Open(systemFilePath, "session-1");
    openSystem.AddComponent(ItemId.Parse("orders"), "Orders", null);

    // Then
    Assert.True(openSystem.CanEdit);
    Assert.True(openSystem.EditLock?.IsMine);
    Assert.Equal(EditLockHolder.CliSession, openSystem.EditLock?.Holder);
  }

  private static SystemSessionsApi NewSessions(FakeSystemFolderStore store, FakeRecentPlans? recentPlans = null)
  {
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings(), recentPlans: recentPlans);
    SystemSessions sessions = new SystemSessions(ports, FrontEnd.Desktop);
    return ApiOver(sessions);
  }

  // The API over these sessions, with no language adapters or planning help.
  private static SystemSessionsApi ApiOver(SystemSessions sessions)
  {
    ICodeAdapter[] noAdapters = Array.Empty<ICodeAdapter>();
    ICodePlanningHelp[] noPlanningHelp = Array.Empty<ICodePlanningHelp>();
    FakeDiskProbe diskProbe = new FakeDiskProbe();
    PlanningHelpFinder planningHelp = new PlanningHelpFinder(noPlanningHelp);
    TaskCodeReads reads = new TaskCodeReads(noAdapters);
    FixedGenerationSettings generationSettings = new FixedGenerationSettings();
    return new SystemSessionsApi(sessions, noAdapters, diskProbe, planningHelp, reads, generationSettings);
  }
}
