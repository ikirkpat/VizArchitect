using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStorePlanTests
{
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly string PlanFile = Path.Combine("plans", "add-payments.vap");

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
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Path);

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
  public async Task Save_APlan_ItsFileNamesTheSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Array.Empty<string>(), StartedAt);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());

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
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    system.EditDetails(ItemId.Parse("web-shop"), "Web shop", null);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem }, Array.Empty<ItemRef>());

    // Then
    SavedPlanFile planFile = await store.PlanFileOf(temp.PathOf(PlanFile));
    Assert.Equal(temp.PathOf("web-shop.vas"), planFile.SystemFilePath);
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
  public async Task PlanFileOf_ASystemFileThatIsGone_ThrowsSystemFolderExceptionNamingIt()
  {
    // Given
    using TempFolder temp = new TempFolder();
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(PlanFile), """
      { "id": "add-payments", "systemFile": "../gone.vas", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00+00:00", "updatedAt": "2026-12-01T09:00:00+00:00", "entries": [] }
      """);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    Task reading = store.PlanFileOf(temp.PathOf(PlanFile));

    // Then
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => reading);
    Assert.Contains("gone.vas", exception.Message);
  }

  [Fact]
  public async Task Load_AVersion5FolderWithoutPlans_OpensWithNone()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 5, "id": "shop", "name": "Shop" }""");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Path);

    // Then
    Assert.Empty(loaded.Plans);
  }

  [Fact]
  public async Task Load_APlanFileWhoseNameDoesNotMatchItsId_ThrowsSystemFolderExceptionNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteSystemFile(temp);
    Directory.CreateDirectory(temp.PathOf("plans"));
    File.WriteAllText(temp.PathOf(Path.Combine("plans", "other.vap")), PlanJson("add-payments"));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Path));

    // Then
    Assert.Contains("other.vap", exception.Message);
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
    SystemFolderException exception = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Path));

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
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    system.RemovePlan(PlanId);

    // When
    await store.Save(system, temp.Path, Array.Empty<ItemRef>(), new[] { ItemRef.ForPlan(PlanId) });

    // Then
    Assert.False(File.Exists(temp.PathOf(PlanFile)));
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
    PlanEntry[] entries =
    {
      PlanEntry.For(PlanItemRef.ForSystem(ItemId.Parse("shop")), PlanEntryChange.Changed, Fields((PlanFields.Name, "Store"))),
      PlanEntry.For(PlanItemRef.ForComponent(billing), PlanEntryChange.Added, Fields((PlanFields.Name, "Billing"), (PlanFields.Description, null))),
      PlanEntry.For(PlanItemRef.ForBuildUnit(billing, ItemId.Parse("api")), PlanEntryChange.Changed, Fields((PlanFields.CodePath, "src/Api"))),
      PlanEntry.For(PlanItemRef.ForExternalSystem(ItemId.Parse("bank")), PlanEntryChange.Removed, Fields()),
      PlanEntry.For(PlanItemRef.ForLink(link), PlanEntryChange.Added, Fields()),
    };
    system.SetPlanEntries(PlanId, entries, StartedAt);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Path);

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
    system.SetPlanEntries(PlanId, entries, StartedAt);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Path);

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
    system.SetPlanEntries(PlanId, new[] { step }, StartedAt);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Path);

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
    system.SetPlanEntries(PlanId, entries, StartedAt);

    // When
    await store.Save(system, temp.Path, new[] { ItemRef.TheSystem, ItemRef.ForPlan(PlanId) }, Array.Empty<ItemRef>());
    SoftwareSystem loaded = await store.Load(temp.Path);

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
    SoftwareSystem loaded = await store.Load(temp.Path);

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
