using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStorePlanTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanPlace Place = PlanPlace.InPlansFolderFor(PlanId);
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly string PlanFile = Path.Combine("plans", "add-payments.vap");
  private static readonly NoteAuthor Ian = new NoteAuthor("ian@example.com", false);
  private static readonly ThreadPlace OnShop = ThreadPlace.InsideOf(PlanItemRef.ForSystem(ItemId.Parse("shop")));

  [Fact]
  public async Task Save_APlan_WritesPlansIdVapAndLoadReadsItBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    string[] links = { "https://tickets.example/PAY-1" };
    system.AddPlan(PlanId, "Add payments", "Take card payments", links, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.True(File.Exists(temp.PathOf(PlanFile)));
    Plan plan = Assert.Single(loaded.Plans);
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal("Take card payments", plan.Description);
    Assert.Equal(links, plan.Links);
    Assert.Equal(StartedAt, plan.CreatedAt);
    Assert.Equal(StartedAt, plan.UpdatedAt);
  }

  [Fact]
  public async Task SaveThenLoad_KeepsRegionAndPlacementEntries()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add layers", null, Array.Empty<string>(), StartedAt);
    CodeOwner api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    Dictionary<string, string?> fields = new Dictionary<string, string?> { [PlanFields.Name] = "Domain", ["arrangement.x.component:orders"] = "12.5" };
    Dictionary<string, string?> inDomain = new Dictionary<string, string?> { [PlanFields.RegionId] = "domain" };
    PlacedNode[] nodes =
    {
      PlacedNode.ForComponent(ItemId.Parse("orders")),
      PlacedNode.ForPackage("Serilog"),
      PlacedNode.ForCode(api, CodeKey.Parse("T:Shop.Order")),
      PlacedNode.ForPackageGroup(ItemId.Parse("logging")),
    };
    List<PlanEntry> entries = nodes.Select(node => PlanEntry.For(PlanItemRef.ForRegionPlacement(node), PlanEntryChange.Changed, inDomain)).ToList();
    entries.Insert(0, PlanEntry.For(PlanItemRef.ForRegion(ItemId.Parse("domain")), PlanEntryChange.Added, fields));
    system.SetPlanEntries(Place, entries, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    IReadOnlyList<PlanEntry> read = Assert.Single(loaded.Plans).Entries;
    Assert.Equal(entries.Select(entry => (entry.Item, entry.Change)), read.Select(entry => (entry.Item, entry.Change)));
    Assert.Equal(fields, read[0].Fields);
    Assert.Equal(inDomain, read[1].Fields);
  }

  [Fact]
  public async Task WritePlan_KeepsTheThreadsOnDisk()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    ItemRef[] planItems = { ItemRef.TheSystem, ItemRef.ForPlan(Place) };
    await store.Save(system, temp.Places, planItems, Array.Empty<ItemRef>());
    JsonPlanNoteStore notes = new JsonPlanNoteStore();
    await notes.Update(temp.PathOf(PlanFile), threads => threads.Start(OnShop, "Why?", Ian, StartedAt));
    system.EditPlan(Place, PlanId, "Take payments", null, Array.Empty<string>(), StartedAt, Place);

    // When
    await store.Save(system, temp.Places, planItems, Array.Empty<ItemRef>());

    // Then
    PlanThreads kept = await notes.ThreadsIn(temp.PathOf(PlanFile));
    Assert.Equal("Why?", Assert.Single(kept.All).Comment.Text);
    Assert.Equal("Take payments", Assert.Single((await store.Load(temp.Places)).Plans).Title);
  }

  [Fact]
  public async Task WritePlan_FileChangedMeanwhile_RetriesAndKeepsTheNewThreads()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    ItemRef[] planItems = { ItemRef.TheSystem, ItemRef.ForPlan(Place) };
    await new JsonSystemFolderStore().Save(system, temp.Places, planItems, Array.Empty<ItemRef>());
    JsonPlanNoteStore notes = new JsonPlanNoteStore();
    bool hasWritten = false;
    async Task AnotherAppWrites()
    {
      if (hasWritten)
      {
        return;
      }

      hasWritten = true;
      await notes.Update(temp.PathOf(PlanFile), threads => threads.Start(OnShop, "Meanwhile", Ian, StartedAt));
    }

    JsonSystemFolderStore store = new JsonSystemFolderStore(new PlanFileRetry(AnotherAppWrites));

    // When
    await store.Save(system, temp.Places, planItems, Array.Empty<ItemRef>());

    // Then
    PlanThreads kept = await notes.ThreadsIn(temp.PathOf(PlanFile));
    Assert.Equal("Meanwhile", Assert.Single(kept.All).Comment.Text);
  }

  [Fact]
  public async Task Save_APlan_ItsFileNamesTheSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());

    // Then
    SavedPlanFile planFile = await store.PlanFileOf(temp.PathOf(PlanFile));
    Assert.Equal(temp.PathOf("shop.vas"), planFile.SystemFilePath);
    Assert.Equal(PlanId, planFile.PlanId);
    Assert.Contains("\"systemFile\": \"../shop.vas\"", File.ReadAllText(temp.PathOf(PlanFile)));
  }

  [Fact]
  public async Task Save_TheSystemUnderANewId_EachPlanFileNamesTheRenamedSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    system.EditDetails(ItemId.Parse("web-shop"), "Web shop", null);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    SavedPlanFile planFile = await store.PlanFileOf(temp.PathOf(PlanFile));
    Assert.Equal(temp.PathOf("web-shop.vas"), planFile.SystemFilePath);
  }

  [Fact]
  public async Task Save_APlanAtAFileElsewhere_WritesThereWithARelativePointer()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    string planFile = temp.PathOf(Path.Combine("archive", "2026", "payments.vap"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    PlanPlace place = PlanPlace.AtFile(planFile);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, place);

    // When
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(place) }, Array.Empty<ItemRef>());

    // Then
    Assert.Contains("\"systemFile\": \"../../shop/shop.vas\"", File.ReadAllText(planFile));
  }

  [Fact]
  public async Task Save_APlanOpenedFromAnotherSystem_PointsToTheSavingSystem()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string otherPlans = temp.PathOf(Path.Combine("old-shop", "plans"));
    Directory.CreateDirectory(otherPlans);
    string planFile = Path.Combine(otherPlans, "add-payments.vap");
    File.WriteAllText(planFile, PlanJson("add-payments").Replace("\"id\"", "\"systemFile\": \"../old-shop.vas\", \"id\""));
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    PlanPlace place = PlanPlace.AtFile(planFile);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, place);

    // When
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(place) }, Array.Empty<ItemRef>());

    // Then
    Assert.Contains("\"systemFile\": \"../../shop/shop.vas\"", File.ReadAllText(planFile));
  }

  [Fact]
  public async Task Save_TheSystemUnderANewId_RewritesAPlanFileElsewhere()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    string planFile = temp.PathOf(Path.Combine("archive", "payments.vap"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    PlanPlace place = PlanPlace.AtFile(planFile);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt, place);
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(place) }, Array.Empty<ItemRef>());
    system.EditDetails(ItemId.Parse("web-shop"), "Web shop", null);

    // When
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    SavedPlanFile saved = await store.PlanFileOf(planFile);
    Assert.Equal(Path.Combine(systemFolder, "web-shop.vas"), saved.SystemFilePath);
  }

  [Fact]
  public async Task CopyPlanFile_ToAnotherFolder_RewritesThePointerAndKeepsTheId()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    string copy = temp.PathOf(Path.Combine("archive", "2026", "payments.vap"));

    // When
    await store.CopyPlanFile(Path.Combine(systemFolder, PlanFile), copy, false);

    // Then
    SavedPlanFile copied = await store.PlanFileOf(copy);
    Assert.Equal((Path.Combine(systemFolder, "shop.vas"), PlanId), (copied.SystemFilePath, copied.PlanId));
  }

  [Fact]
  public async Task CopyPlanFile_FileAlreadyThere_IsRefusedWithoutOverwrite()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    string copy = temp.PathOf("payments.vap");
    File.WriteAllText(copy, "{}");

    // When
    Task copying = store.CopyPlanFile(Path.Combine(systemFolder, PlanFile), copy, false);

    // Then
    DomainRuleException refused = await Assert.ThrowsAsync<DomainRuleException>(() => copying);
    Assert.Contains("payments.vap", refused.Message);
  }

  [Fact]
  public async Task CopyPlanFile_WithOverwrite_ReplacesIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    await store.Save(system, systemPlaces, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    string copy = temp.PathOf("payments.vap");
    File.WriteAllText(copy, "{}");

    // When
    await store.CopyPlanFile(Path.Combine(systemFolder, PlanFile), copy, true);

    // Then
    SavedPlanFile copied = await store.PlanFileOf(copy);
    Assert.Equal("Add payments", copied.Title);
  }

  [Fact]
  public async Task PlanIdsIn_ListsTheIdsAndFilesInAPlansFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    ItemId refundsId = ItemId.Parse("refunds");
    PlanPlace refunds = PlanPlace.InPlansFolder("old-refunds.vap");
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    system.AddPlan(refundsId, "Refunds", null, Array.Empty<string>(), StartedAt, refunds);
    ItemRef[] written = new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place), ItemRef.ForPlan(refunds) };
    await store.Save(system, systemPlaces, written, Array.Empty<ItemRef>());
    string plansFolder = Path.Combine(systemFolder, PlanPlace.PlansFolderName);

    // When
    IReadOnlyDictionary<string, ItemId> planIds = await store.PlanIdsIn(plansFolder);

    // Then
    Dictionary<string, ItemId> expected = new Dictionary<string, ItemId>
    {
      [Path.Combine(plansFolder, "add-payments.vap")] = PlanId,
      [Path.Combine(plansFolder, "old-refunds.vap")] = refundsId,
    };
    Assert.Equal(expected, planIds);
  }

  [Fact]
  public async Task PlanFileOf_AFileThatIsNotAVap_ThrowsSystemFolderException()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteSystemFile(temp);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    Task reading = store.PlanFileOf(temp.PathOf("shop.vas"));

    // Then
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => reading);
    Assert.Contains(".vap", exception.Message);
  }

  [Fact]
  public async Task PlanFileOf_SystemFileMissing_SaysNotFoundWithItsPath()
  {
    // Given
    using TempFolder temp = new TempFolder();
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(PlanFile), """
      { "id": "add-payments", "systemFile": "../gone.vas", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00+00:00", "updatedAt": "2026-12-01T09:00:00+00:00", "entries": [] }
      """);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SavedPlanFile planFile = await store.PlanFileOf(temp.PathOf(PlanFile));

    // Then
    Assert.False(planFile.IsSystemFileFound);
    Assert.Equal(temp.PathOf("gone.vas"), planFile.SystemFilePath);
    Assert.Equal("Add payments", planFile.Title);
  }

  [Fact]
  public async Task LoadPlanFile_AFileElsewhere_GivesThePlanAtThatPlace()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = temp.PathOf(Path.Combine("archive", "payments.vap"));
    Directory.CreateDirectory(temp.PathOf("archive"));
    File.WriteAllText(planFile, PlanJson("add-payments"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    Plan plan = await store.LoadPlanFile(planFile);

    // Then
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal(PlanPlace.AtFile(planFile), plan.Place);
  }

  [Fact]
  public async Task Load_AVersion5FolderWithoutPlans_OpensWithNone()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 5, "id": "shop", "name": "Shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Assert.Empty(loaded.Plans);
  }

  [Fact]
  public async Task Load_APlanFileNamedOtherThanItsId_LoadsWithThatName()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteSystemFile(temp);
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(Path.Combine("plans", "other.vap")), PlanJson("add-payments"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    Plan plan = Assert.Single(loaded.Plans);
    Assert.Equal(PlanId, plan.Id);
    Assert.Equal(PlanPlace.InPlansFolder("other.vap"), plan.Place);
  }

  [Fact]
  public async Task Load_UnparsablePlanFile_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteSystemFile(temp);
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(PlanFile), "{ not json");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("add-payments.vap", exception.Message);
  }

  [Fact]
  public async Task Save_DeletePlan_RemovesTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    system.RemovePlan(Place);

    // When
    await store.Save(system, temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForPlan(Place) });

    // Then
    Assert.False(File.Exists(temp.PathOf(PlanFile)));
  }

  [Fact]
  public async Task Save_DeleteAPlanElsewhere_RemovesThatFileOnly()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFolder = temp.PathOf("shop");
    SystemPlaces systemPlaces = SystemPlaces.Shared(systemFolder);
    PlanPlace elsewhere = PlanPlace.AtFile(temp.PathOf(Path.Combine("archive", "add-payments.vap")));
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    system.AddPlan(PlanId, "Add payments, archived", null, Array.Empty<string>(), StartedAt, elsewhere);
    ItemRef[] written = new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place), ItemRef.ForPlan(elsewhere) };
    await store.Save(system, systemPlaces, written, Array.Empty<ItemRef>());
    system.RemovePlan(elsewhere);

    // When
    await store.Save(system, systemPlaces, Array.Empty<ItemRef>(), new[] { ItemRef.ForPlan(elsewhere) });

    // Then
    Assert.False(File.Exists(elsewhere.FilePath));
    Assert.True(File.Exists(Path.Combine(systemFolder, PlanFile)));
  }

  [Fact]
  public async Task Save_APlanWithEveryEntryKind_LoadsTheSameEntries()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    ItemId billing = ItemId.Parse("billing");
    Integration link = new Integration(
      LinkEnd.ForBuildUnit(billing, ItemId.Parse("api")),
      ItemId.Parse("out"),
      LinkEnd.ForExternalSystem(ItemId.Parse("bank")),
      ItemId.Parse("in"),
      ItemId.Parse("http"));
    Integration regionLink = new Integration(
      LinkEnd.ForRegion(ItemId.Parse("ui")),
      ItemId.Parse("dependent-region"),
      LinkEnd.ForRegion(ItemId.Parse("domain")),
      ItemId.Parse("needed-region"),
      ItemId.Parse("depends-on"));
    PlanEntry[] entries =
    {
      PlanEntry.For(PlanItemRef.ForSystem(ItemId.Parse("shop")), PlanEntryChange.Changed, Fields((PlanFields.Name, "Store"))),
      PlanEntry.For(PlanItemRef.ForComponent(billing), PlanEntryChange.Added, Fields((PlanFields.Name, "Billing"), (PlanFields.Description, null))),
      PlanEntry.For(PlanItemRef.ForBuildUnit(billing, ItemId.Parse("api")), PlanEntryChange.Changed, Fields((PlanFields.CodePath, "src/Api"))),
      PlanEntry.For(PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), PlanEntryChange.Removed, Fields()),
      PlanEntry.For(PlanItemRef.ForLink(link), PlanEntryChange.Added, Fields()),
      PlanEntry.For(PlanItemRef.ForLink(regionLink), PlanEntryChange.Added, Fields()),
    };
    system.SetPlanEntries(Place, entries, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    IReadOnlyList<PlanEntry> loadedEntries = Assert.Single(loaded.Plans).Entries;
    Assert.Equal(entries.Length, loadedEntries.Count);
    for (int index = 0; index < entries.Length; index++)
    {
      Assert.Equal(entries[index].GetType(), loadedEntries[index].GetType());
      Assert.Equal(entries[index].Item, loadedEntries[index].Item);
      Assert.Equal(entries[index].Change, loadedEntries[index].Change);
      Assert.Equal(entries[index].Fields, loadedEntries[index].Fields);
    }
  }

  [Fact]
  public async Task Save_CodeNodePackageAndCodeLinkEntries_LoadBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    CodeOwner api = CodeOwner.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("api"));
    CodeOwner stripe = CodeOwner.ForPackage("stripe.net@45.0.0");
    Integration calls = new Integration(
      LinkEnd.ForCode(ItemKind.Member, api, CodeKey.Parse("M:Billing.Pay")),
      ItemId.Parse("reference"),
      LinkEnd.ForCode(ItemKind.Member, stripe, CodeKey.Parse("M:Stripe.Charge")),
      ItemId.Parse("target"),
      ItemId.Parse("calls"));
    PlanEntry[] entries =
    {
      PlanEntry.For(PlanItemRef.ForPackage("stripe.net@45.0.0"), PlanEntryChange.Added, Fields((PlanFields.Name, "Stripe.net"), (PlanFields.Version, "45.0.0"))),
      PlanEntry.For(
        PlanItemRef.ForCode(ItemKind.Member, api, CodeKey.Parse("M:Billing.Pay")),
        PlanEntryChange.Added,
        Fields((PlanFields.Name, "Pay"), (PlanFields.KindLabel, "«method»"), (PlanFields.Parent, "T:Billing"), (PlanFields.DetailPrefix + "parameters", "int amount"))),
      PlanEntry.For(PlanItemRef.ForCode(ItemKind.Type, stripe, CodeKey.Parse("T:Stripe")), PlanEntryChange.Removed, Fields()),
      PlanEntry.For(PlanItemRef.ForLink(calls), PlanEntryChange.Added, Fields()),
    };
    system.SetPlanEntries(Place, entries, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    IReadOnlyList<PlanEntry> loadedEntries = Assert.Single(loaded.Plans).Entries;
    Assert.Equal(entries.Length, loadedEntries.Count);
    for (int index = 0; index < entries.Length; index++)
    {
      Assert.Equal(entries[index].GetType(), loadedEntries[index].GetType());
      Assert.Equal(entries[index].Item, loadedEntries[index].Item);
      Assert.Equal(entries[index].Change, loadedEntries[index].Change);
      Assert.Equal(entries[index].Fields, loadedEntries[index].Fields);
    }
  }

  [Fact]
  public async Task Save_PlanWithFlowStepEntry_LoadsItBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    CodeOwner api = CodeOwner.ForBuildUnit(ItemId.Parse("billing"), ItemId.Parse("api"));
    LinkEnd charge = LinkEnd.ForCode(ItemKind.Member, CodeOwner.ForPackage("stripe.net@45.0.0"), CodeKey.Parse("M:Stripe.Charge"));
    PlanEntry step = PlanEntry.For(
      PlanItemRef.ForFlowStep(api, CodeKey.Parse("M:Billing.Pay"), "plan-1a2b3c4d"),
      PlanEntryChange.Added,
      FlowStepEntry.FieldsFor(FlowNodeKind.MemberUse, charge, null, null, new FlowStepPlace("2", 1, "2.1.0")));
    system.SetPlanEntries(Place, new[] { step }, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    PlanEntry loadedStep = Assert.Single(Assert.Single(loaded.Plans).Entries);
    Assert.IsType<FlowStepEntry>(loadedStep);
    Assert.Equal(step.Item, loadedStep.Item);
    Assert.Equal(step.Fields, loadedStep.Fields);
  }

  [Fact]
  public async Task SaveAndLoad_KeepsGroupAndMembershipEntries()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);
    PlanEntry[] entries =
    {
      PlanEntry.For(PlanItemRef.ForPackageGroup(ItemId.Parse("logging")), PlanEntryChange.Added, Fields((PlanFields.Name, "Logging"), (PlanFields.Description, null))),
      PlanEntry.For(PlanItemRef.ForPackageMembership("Serilog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, "logging"))),
      PlanEntry.For(PlanItemRef.ForPackageMembership("NLog"), PlanEntryChange.Changed, Fields((PlanFields.GroupId, null))),
    };
    system.SetPlanEntries(Place, entries, StartedAt);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    IReadOnlyList<PlanEntry> loadedEntries = Assert.Single(loaded.Plans).Entries;
    Assert.Equal(entries.Length, loadedEntries.Count);
    for (int index = 0; index < entries.Length; index++)
    {
      Assert.Equal(entries[index].GetType(), loadedEntries[index].GetType());
      Assert.Equal(entries[index].Item, loadedEntries[index].Item);
      Assert.Equal(entries[index].Change, loadedEntries[index].Change);
      Assert.Equal(entries[index].Fields, loadedEntries[index].Fields);
    }
  }

  [Fact]
  public async Task Load_AnEntryWhoseItemIsGone_LoadsWithoutError()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteSystemFile(temp);
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(PlanFile), $$"""
      { "id": "add-payments", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00+00:00", "updatedAt": "2026-12-01T09:00:00+00:00",
        "entries": [ { "change": "removed", "item": { "kind": "component", "id": "gone" } } ] }
      """);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    PlanEntry entry = Assert.Single(Assert.Single(loaded.Plans).Entries);
    Assert.Equal(PlanItemRef.ForComponent(ItemId.Parse("gone")), entry.Item);
    Assert.Equal(PlanEntryChange.Removed, entry.Change);
  }

  private static void WriteSystemFile(TempFolder temp)
  {
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 6, "id": "shop", "name": "Shop" }""");
  }

  private static IReadOnlyDictionary<string, string?> Fields(params (string Name, string? Value)[] fields)
  {
    return fields.ToDictionary(field => field.Name, field => field.Value);
  }

  private static string PlanJson(string id)
  {
    return $$"""
      { "id": "{{id}}", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00+00:00", "updatedAt": "2026-12-01T09:00:00+00:00", "entries": [] }
      """;
  }
}
