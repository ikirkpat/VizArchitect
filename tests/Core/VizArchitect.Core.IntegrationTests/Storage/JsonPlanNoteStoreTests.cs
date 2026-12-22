using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Feedback;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonPlanNoteStoreTests
{
  internal static readonly NoteAuthor Ian = new NoteAuthor("ian@example.com", false);
  internal static readonly DateTimeOffset Ten = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);
  internal static readonly ThreadPlace OnOrders = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(PlanItemRef.ForComponent(ItemId.Parse("orders"))) });
  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanPlace Place = PlanPlace.InPlansFolderFor(PlanId);

  [Fact]
  public async Task ThreadsIn_FileWithoutThreads_IsEmpty()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await SavedPlan(temp);
    JsonPlanNoteStore store = new JsonPlanNoteStore();

    // When
    PlanThreads threads = await store.ThreadsIn(planFile);

    // Then
    Assert.Empty(threads.All);
  }

  [Fact]
  public async Task PlanPartOf_IsTheSameBeforeAndAfterANoteWrite()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await SavedPlan(temp);
    JsonPlanNoteStore store = new JsonPlanNoteStore();
    string? before = await store.PlanPartOf(planFile);

    // When
    await store.Update(planFile, threads => threads.Start(OnOrders, "Why?", Ian, Ten));

    // Then
    string? after = await store.PlanPartOf(planFile);
    Assert.NotNull(before);
    Assert.Equal(before, after);
    Assert.DoesNotContain("Why?", after);
  }

  [Fact]
  public async Task PlanPartOf_NoFile_IsNull()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonPlanNoteStore store = new JsonPlanNoteStore();

    // When
    string? planPart = await store.PlanPartOf(temp.PathOf("missing.vap"));

    // Then
    Assert.Null(planPart);
  }

  [Fact]
  public async Task Update_StartsAThread_ThreadsInReadsItBack()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await SavedPlan(temp);
    JsonPlanNoteStore store = new JsonPlanNoteStore();
    PlanItemRef orders = PlanItemRef.ForComponent(ItemId.Parse("orders"));
    PlanItemRef billing = PlanItemRef.ForComponent(ItemId.Parse("billing"));
    CodeOwner api = CodeOwner.ForBuildUnit(ItemId.Parse("orders"), ItemId.Parse("api"));
    NoteTarget line = NoteTarget.ForLine(new NoteLine(orders, billing, IntegrationCatalog.ReferencesCodeInId));
    NoteTarget plainLine = NoteTarget.ForLine(new NoteLine(orders, billing, null));
    NoteTarget step = NoteTarget.ForItem(PlanItemRef.ForFlowStep(api, CodeKey.Parse("M:Shop.Run"), "2"));
    ThreadPlace onItems = ThreadPlace.OnItems(new[] { NoteTarget.ForItem(orders), line, plainLine, step });
    ThreadPlace inside = ThreadPlace.InsideOf(PlanItemRef.ForCode(ItemKind.Type, api, CodeKey.Parse("T:Shop.Service")));
    NoteAuthor agent = new NoteAuthor("ian@example.com", true);

    // When
    await store.Update(planFile, threads => threads
      .Start(onItems, "# Why?\n\n- this", Ian, Ten)
      .Start(inside, "Inside", agent, Ten)
      .Start(ThreadPlace.InsideWorld(), "World", Ian, Ten));
    PlanThreads read = await store.ThreadsIn(planFile);

    // Then
    Assert.Equal(3, read.All.Count);
    Assert.Equal(onItems, read.All[0].Place);
    Assert.Equal("# Why?\n\n- this", read.All[0].Comment.Text);
    Assert.Equal(Ian, read.All[0].Comment.Author);
    Assert.Equal(Ten, read.All[0].Comment.WrittenAt);
    Assert.Equal(inside, read.All[1].Place);
    Assert.Equal(agent, read.All[1].Comment.Author);
    Assert.True(read.All[2].Place.IsInsideWorld);
  }

  [Fact]
  public async Task Update_LeavesThePlanPartOfTheFileAlone()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string planFile = await SavedPlan(temp);
    JsonSystemFolderStore folderStore = new JsonSystemFolderStore();
    JsonPlanNoteStore store = new JsonPlanNoteStore();

    // When
    await store.Update(planFile, threads => threads.Start(OnOrders, "Why?", Ian, Ten));

    // Then
    SoftwareSystem loaded = await folderStore.Load(temp.Places);
    Plan plan = Assert.Single(loaded.Plans);
    Assert.Equal("Add payments", plan.Title);
    Assert.Equal("Take card payments", plan.Description);
    SavedPlanFile saved = await folderStore.PlanFileOf(planFile);
    Assert.Equal(temp.PathOf("shop.vas"), saved.SystemFilePath);
  }

  // A system "shop" saved with plan "add-payments" in its plans folder; gives the plan file's path.
  internal static async Task<string> SavedPlan(TempFolder temp)
  {
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", "Take card payments", Array.Empty<string>(), Ten);
    await store.Save(system, temp.Places, new[] { ItemRef.TheSystem, ItemRef.ForPlan(Place) }, Array.Empty<ItemRef>());
    return temp.PathOf(Path.Combine("plans", "add-payments.vap"));
  }
}
