using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;
using PlanPlace = VizArchitect.Core.Planning.PlanPlace;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiPlanTests
{
  private const string SavedFolderPath = "/systems/shop";

  private static readonly ItemId PlanId = ItemId.Parse("add-payments");
  private static readonly PlanRef PlanFile = PlanRef.ForPlansFolder("add-payments.vap");
  private static readonly DateTimeOffset StartedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
  private static readonly ItemId Orders = ItemId.Parse("orders");
  private static readonly ItemId Payments = ItemId.Parse("payments");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId Bank = ItemId.Parse("bank");
  private static readonly IReadOnlyList<string> Links = new[] { "https://tickets.example/PAY-1" };
  private static readonly CodeOwnerRef ApiOwner = CodeOwnerRef.ForBuildUnit(Orders, ApiId);
  private static readonly IReadOnlyDictionary<string, string> NoDetails = new Dictionary<string, string>();
  private static readonly CodeBoxRef RunBox = CodeBoxRef.ForNode(ApiOwner, Planning.FlowPlans.RunKey);
  private static readonly CodeBoxRef LoadBox = CodeBoxRef.ForNode(ApiOwner, Planning.FlowPlans.Load.CodeKey!);

  [Fact]
  public void IsSystemOf_AsksAboutThePlanFilesSystemFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemApi api = NewSavedApi(store, system);
    PlanFileDto ownPlan = new PlanFileDto(SavedFolderPath + "/shop.vas", PlanId, "Add payments", true);
    PlanFileDto otherPlan = new PlanFileDto("/systems/billing/billing.vas", PlanId, "Add payments", true);

    // When
    bool isOwnPlansSystem = api.IsSystemOf(ownPlan);
    bool isOtherPlansSystem = api.IsSystemOf(otherPlan);

    // Then
    Assert.True(isOwnPlansSystem);
    Assert.False(isOtherPlansSystem);
  }

  [Fact]
  public void StartPlan_AddsThePlanAndOpensIt()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);

    // When
    api.StartPlan(PlanId, "Add payments", null, Links);

    // Then
    Assert.Single(openSystem.System.Plans);
    Assert.Equal(PlanId, openSystem.OpenPlanId);
    Assert.True(api.HasUnsavedChanges);
  }

  [Fact]
  public async Task StartPlan_WithAFilePath_SavesThePlanAtThatFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemApi api = NewSavedApi(store, system);
    string filePath = Path.Combine(Path.GetTempPath(), "archive", "payments.vap");

    // When
    api.StartPlan(PlanId, "Add payments", null, Links, filePath);
    await api.Save(null);

    // Then
    PlanPlace place = PlanPlace.AtFile(filePath);
    FakeSystemFolderStore.SaveCall save = Assert.Single(store.SaveCalls);
    Assert.Contains(ItemRef.ForPlan(place), save.FilesToWrite);
    Assert.Equal(PlanRef.ForFile(filePath), api.OpenPlanRef);
  }

  [Fact]
  public async Task OpenPlanFile_AFileElsewhere_AttachesAndOpensIt()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string planFile = Path.GetFullPath("/archive/payments.vap");
    store.PutPlanFile(planFile, new Core.Planning.Plan(PlanId, "Add payments", null, Links, StartedAt, StartedAt));
    OpenSystemApi api = NewSavedApi(store, new SoftwareSystem(ItemId.Parse("shop"), "Shop", null));

    // When
    await api.OpenPlanFile(planFile);

    // Then
    PlanDto plan = Assert.Single(api.Plans);
    Assert.Equal(PlanRef.ForFile(planFile), plan.Ref);
    Assert.Equal(planFile, plan.FilePath);
    Assert.Equal(PlanRef.ForFile(planFile), api.OpenPlanRef);
    Assert.False(api.HasUnsavedChanges);
  }

  [Fact]
  public async Task OpenPlanFile_AFileInThisSystemsPlansFolder_OpensThatPlan()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);
    OpenSystemApi api = NewSavedApi(new FakeSystemFolderStore(), system);
    string planFile = Path.Combine(SavedFolderPath, "plans", "add-payments.vap");

    // When
    await api.OpenPlanFile(planFile);

    // Then
    Assert.Single(api.Plans);
    Assert.Equal(PlanFile, api.OpenPlanRef);
  }

  [Fact]
  public async Task OpenPlanFile_SameIdAsAFolderPlan_ListsBoth()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    string planFile = Path.GetFullPath("/archive/add-payments.vap");
    store.PutPlanFile(planFile, new Core.Planning.Plan(PlanId, "Add payments (old)", null, Links, StartedAt, StartedAt));
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, StartedAt);
    OpenSystemApi api = NewSavedApi(store, system);

    // When
    await api.OpenPlanFile(planFile);

    // Then
    Assert.Equal(new[] { PlanFile, PlanRef.ForFile(planFile) }, api.Plans.Select(plan => plan.Ref));
    Assert.Equal(PlanRef.ForFile(planFile), api.OpenPlanRef);
  }

  [Fact]
  public void Changed_UnderAPlan_NamesThePlanIdAndTitle()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    api.AddComponent(Payments, "Payments", null);

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Added, summary.Action);
    Assert.Equal(new[] { "Payments" }, summary.ItemNames);
    Assert.Equal(PlanId, summary.PlanId);
    Assert.Equal("Add payments", summary.PlanTitle);
  }

  [Fact]
  public void EditPlan_ChangesItsDetails()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId newId = ItemId.Parse("card-payments");

    // When
    api.EditPlan(PlanFile, newId, "Card payments", "Cards only", Array.Empty<string>());

    // Then
    PlanDto plan = Assert.Single(api.Plans);
    Assert.Equal(newId, plan.Id);
    Assert.Equal("Card payments", plan.Title);
    Assert.Equal("Cards only", plan.Description);
    Assert.Empty(plan.Links);
    Assert.Equal(newId, openSystem.OpenPlanId);
  }

  [Fact]
  public void DeletePlan_RemovesItAndClosesItWhenOpen()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.DeletePlan(PlanFile);

    // Then
    Assert.Empty(api.Plans);
    Assert.Null(openSystem.OpenPlanId);
  }

  [Fact]
  public void Plans_ListsEveryPlanAsPlanDto()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    DateTimeOffset now = FakeClock.AtTen().Now;
    openSystem.System.AddPlan(PlanId, "Add payments", "Cards", Links, now);
    openSystem.System.AddPlan(ItemId.Parse("split-orders"), "Split orders", null, Array.Empty<string>(), now);
    OpenSystemApi api = NewApi(openSystem);

    // When
    IReadOnlyList<PlanDto> plans = api.Plans;

    // Then
    Assert.Equal(2, plans.Count);
    PlanDto expected = new PlanDto(PlanId, "Add payments", "Cards", Links, now, now, PlanFile, null);
    Assert.Equal(expected, plans[0]);
    Assert.Equal("Split orders", plans[1].Title);
  }

  [Fact]
  public void OpenPlan_ClosePlan_OpenPlanId_DiscardUnsavedChanges_PassThrough()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    store.PutSystem(SavedFolderPath, SystemWithPlan());
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings());
    OpenSystem openSystem = new OpenSystem(SystemWithPlan(), SavedFolderPath, ports, Editor.Desktop());
    OpenSystemApi api = NewApi(openSystem);

    // When
    api.OpenPlan(PlanFile);
    ItemId? openedId = api.OpenPlanId;
    api.ClosePlan();
    ItemId? closedId = api.OpenPlanId;
    api.DeletePlan(PlanFile);
    api.DiscardUnsavedChanges();

    // Then
    Assert.Equal(PlanId, openedId);
    Assert.Null(closedId);
    Assert.False(api.HasUnsavedChanges);
    Assert.Single(api.Plans);
  }

  [Fact]
  public void AddComponent_WithAPlanOpen_AddsAPlanEntryNotAComponent()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.AddComponent(Payments, "Payments", null);

    // Then
    Assert.Empty(openSystem.System.Components);
    Assert.Single(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Contains(api.Current.Components, component => component.Id == Payments);
  }

  [Fact]
  public void EditBuildUnit_WithAPlanOpen_ChangesThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    openSystem.System.AddBuildUnit(Orders, ApiId, "Api", null, null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, null);

    // Then
    Assert.Equal("Api", openSystem.System.BuildUnitWithId(Orders, ApiId).Name);
    Assert.Equal("Orders API", api.Current.Components[0].BuildUnits[0].Name);
  }

  [Fact]
  public void RemoveExternalSystem_WithAPlanOpen_ChangesThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddExternalSystem(Bank, "Bank", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.RemoveExternalSystem(Bank);

    // Then
    Assert.Single(openSystem.System.ExternalSystems);
    Assert.Single(api.Current.ExternalSystems);
    Assert.True(openSystem.PlannedView!.Shown.IsRemoved(Core.Planning.PlanItemRef.ForExternalSystem(Bank)));
  }

  [Fact]
  public void EditSystemDetails_WithAPlanOpen_ChangesThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.EditSystemDetails(ItemId.Parse("store"), "Store", null);

    // Then
    Assert.Equal("Shop", openSystem.System.Name);
    Assert.Equal("Store", api.Current.Name);
    Assert.Equal(ItemId.Parse("store"), api.Current.Id);
  }

  [Fact]
  public void AddIntegration_WithAPlanOpen_ChangesThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddExternalSystem(Bank, "Bank", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef link = new IntegrationRef(
      LinkEndRef.ForSystem(ItemId.Parse("shop")),
      ItemId.Parse("system-dependency"),
      LinkEndRef.ForExternalSystem(Bank),
      ItemId.Parse("system-dependency-target"),
      ItemId.Parse("calls-out-to"));

    // When
    api.AddIntegration(link);

    // Then
    Assert.Empty(openSystem.System.Integrations);
    Assert.Equal(link, Assert.Single(api.Current.Integrations).Link);
  }

  [Fact]
  public void Current_WithAPlanOpen_ShowsTheShownSystem()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    api.RemoveComponent(Orders);

    // When
    SystemDto shown = api.Current;
    api.ClosePlan();
    SystemDto actual = api.Current;

    // Then
    Assert.Equal(new[] { Orders, Payments }, shown.Components.Select(component => component.Id));
    Assert.Equal(new[] { Orders }, actual.Components.Select(component => component.Id));
  }

  [Fact]
  public void CodeMapFor_WithAPlanOpen_GivesEachBoxItsStatus()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, map.Boxes.Single(box => box.Name == "Orders").PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, map.Boxes.Single(box => box.Name == "Payments").PlanStatus?.Statuses);
  }

  [Fact]
  public void Find_WithAPlanOpen_GivesEachResultItsStatus()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    api.AddBuildUnit(Payments, ApiId, "Payments API", null, null, null);

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(new FindRequest("s", null, true));

    // Then
    Assert.Equal(new[] { PlanStatus.Unchanged }, found.Single(item => item.Name == "Orders").PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, found.Single(item => item.Name == "Payments").PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.New }, found.Single(item => item.Name == "Payments API").PlanStatus?.Statuses);
  }

  [Fact]
  public void Find_WithNoPlanOpen_LeavesStatusOut()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(new FindRequest("orders", null, true));

    // Then
    Assert.Null(Assert.Single(found).PlanStatus);
  }

  [Fact]
  public async Task GenerateCode_WithAPlanOpen_ChangesTheActualState()
  {
    // Given
    string codeLocation = Path.GetFullPath("/code/shop");
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    CodeNodeInfo service = new CodeNodeInfo(CodeKey.Parse("T:Orders.Service"), CodeNodeKind.Type, "«class»", "Service", null, null);
    adapter.Script(Path.Combine(codeLocation, "Api.csproj"), new CodeReadResult(new[] { service }, Array.Empty<CodeLinkInfo>(), Array.Empty<string>(), Array.Empty<CodePackageInfo>(), null));
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(Orders, "Orders", null);
    system.AddBuildUnit(Orders, ApiId, "Api", null, CodePath.Parse("Api.csproj"), adapter.Id);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings());
    OpenSystem openSystem = new OpenSystem(system, null, ports, Editor.Desktop(), new MachineCodeLocation(codeLocation, null));
    OpenSystemApi api = new OpenSystemApi(openSystem, new ICodeAdapter[] { adapter }, new FakeDiskProbe());
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    await api.GenerateCode(new[] { new BuildUnitRef(Orders, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.NotNull(openSystem.System.BuildUnitWithId(Orders, ApiId).Code);
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.True(api.Current.Components[0].BuildUnits[0].HasCode);
  }

  [Fact]
  public void AddCodeNode_WithNoPlan_ThrowsOpenAPlanFirst()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApiWithHelp(openSystem);

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(
      () => api.AddCodeNode(ApiOwner, null, CodeNodeKind.Type, "class", "Invoice", null, NoDetails));

    // Then
    Assert.Equal(OpenSystemApi.OpenAPlanFirstReason, exception.Message);
  }

  [Fact]
  public void AddCodeNode_UnderAPlan_UsesTheHelpsKey()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    Dictionary<string, string> details = new Dictionary<string, string> { ["modifiers"] = "sealed" };

    // When
    api.AddCodeNode(ApiOwner, CodeKey.Parse("N:Shop.Orders"), CodeNodeKind.Type, "class", "Invoice", "Bills", details);

    // Then
    CodeKey key = CodeKey.Parse("N:Shop.Orders.Invoice");
    CodeNode node = openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), key)!;
    Assert.Equal("Invoice", node.Name);
    Assert.Equal("sealed", node.Details["modifiers"]);
    Assert.Null(openSystem.System.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), key));
  }

  [Fact]
  public void AddCodeNode_AMember_HasTheHelpsName()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeKey order = CodeKey.Parse("T:Shop.Orders.Order");

    // When
    api.AddCodeNode(ApiOwner, order, CodeNodeKind.Member, "method", "Pay", null, NoDetails);

    // Then
    CodeNode node = openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), CodeKey.Parse("T:Shop.Orders.Order.Pay"))!;
    Assert.Equal("Pay()", node.Name);
  }

  [Fact]
  public void AddCodeNode_ParameterOfATypeTheSystemHas_GivesTheLanguageThatType()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    Dictionary<string, string> details = new Dictionary<string, string> { ["parameters"] = "Order" };

    // When
    api.AddCodeNode(ApiOwner, CodeKey.Parse("T:Shop.Root"), CodeNodeKind.Member, "method", "Bill", null, details);

    // Then
    CodeKey key = CodeKey.Parse("T:Shop.Root.Bill(T:Shop.Orders.Order)");
    Assert.NotNull(openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), key));
  }

  [Fact]
  public void AddCodeNode_ParameterOfAPlannedType_GivesTheLanguageThatType()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddCodeNode(ApiOwner, CodeKey.Parse("N:Shop.Orders"), CodeNodeKind.Type, "class", "Invoice", null, NoDetails);
    Dictionary<string, string> details = new Dictionary<string, string> { ["parameters"] = "Invoice" };

    // When
    api.AddCodeNode(ApiOwner, CodeKey.Parse("T:Shop.Root"), CodeNodeKind.Member, "method", "Bill", null, details);

    // Then
    CodeKey key = CodeKey.Parse("T:Shop.Root.Bill(N:Shop.Orders.Invoice)");
    Assert.NotNull(openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), key));
  }

  [Fact]
  public void CodeMapFor_MemberThePlanAddsWithDetails_GivesItsBoxTheDescriptionAndDetails()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeKey order = CodeKey.Parse("T:Shop.Orders.Order");
    Dictionary<string, string> details = new Dictionary<string, string> { [FakeCodePlanningHelp.ParametersField] = "int amount" };
    api.AddCodeNode(ApiOwner, order, CodeNodeKind.Member, "method", "Pay", "Takes money", details);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(ApiOwner, order)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto pay = map.Boxes.Single(box => box.Name == "Pay()");
    Assert.Equal("Takes money", pay.Description);
    Assert.Equal("int amount", pay.Details?[FakeCodePlanningHelp.ParametersField]);
  }

  [Fact]
  public void EditCodeNode_AMemberFromTheCodeWithOnlyANewDescription_KeepsItsNameAndKey()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeKey total = CodeKey.Parse("M:Shop.Orders.Order.Line.Total");

    // When
    api.EditCodeNode(CodeBoxRef.ForNode(ApiOwner, total), "«property»", "Total", "Sums the line", NoDetails);

    // Then
    CodeNode? node = openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), total);
    Assert.Equal("Total", node?.Name);
    Assert.Equal("Sums the line", node?.Description);
  }

  [Fact]
  public void EditCodeNode_AMemberWithItsShownName_KeepsItsKey()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeKey pay = CodeKey.Parse("T:Shop.Orders.Order.Pay");
    api.AddCodeNode(ApiOwner, CodeKey.Parse("T:Shop.Orders.Order"), CodeNodeKind.Member, "method", "Pay", null, NoDetails);

    // When
    api.EditCodeNode(CodeBoxRef.ForNode(ApiOwner, pay), "method", "Pay()", "Takes money", NoDetails);

    // Then
    CodeNode node = openSystem.PlannedView!.Shown.CodeNodeOf(CodeOwner.ForBuildUnit(Orders, ApiId), pay)!;
    Assert.Equal("Pay()", node.Name);
    Assert.Equal("Takes money", node.Description);
  }

  [Fact]
  public void EditCodeNode_MoveCodeNode_RemoveCodeNode_ChangeThePlan()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeOwner owner = CodeOwner.ForBuildUnit(Orders, ApiId);
    CodeBoxRef order = CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse("T:Shop.Orders.Order"));
    CodeBoxRef root = CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse("T:Shop.Root"));

    // When
    api.EditCodeNode(order, "«class»", "Order", "One order", NoDetails);
    api.MoveCodeNode(order, CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse("N:Shop")));
    api.RemoveCodeNode(root);

    // Then
    SoftwareSystem shown = openSystem.PlannedView!.Shown;
    CodeNode moved = shown.CodeNodeOf(owner, CodeKey.Parse("T:Shop.Orders.Order"))!;
    Assert.Equal("One order", moved.Description);
    Assert.Equal(CodeKey.Parse("N:Shop"), moved.NamespaceParent);
    Assert.True(shown.IsRemoved(Core.Planning.PlanItemRef.ForCode(ItemKind.Type, owner, CodeKey.Parse("T:Shop.Root"))));
    Assert.Null(openSystem.System.CodeNodeOf(owner, CodeKey.Parse("T:Shop.Orders.Order"))!.Description);
  }

  [Fact]
  public void AddExternalPackage_EditExternalPackage_RemoveExternalPackage_ChangeThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.AddExternalPackage("Stripe.net", "45.0.0");
    api.EditExternalPackage("stripe.net@45.0.0", "Stripe.net", "46.0.0");
    IReadOnlyList<ExternalPackageDto> afterEdit = api.Current.ExternalPackages;
    api.RemoveExternalPackage("stripe.net@46.0.0");

    // Then
    Assert.Equal("46.0.0", Assert.Single(afterEdit).Version);
    Assert.Empty(api.Current.ExternalPackages);
    Assert.Empty(openSystem.System.ExternalPackages);
  }

  [Fact]
  public void MoveBuildUnits_UnderAPlan_AddsOneEntryPerMovedUnit()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.AddComponent(Payments, "Payments", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);
    BuildUnitRef coreUnit = new BuildUnitRef(Orders, ItemId.Parse("core"));

    // When
    api.MoveBuildUnits(new[] { apiUnit, coreUnit }, Payments);

    // Then
    ComponentDto payments = api.Current.Components.Single(component => component.Id == Payments);
    Assert.Equal(2, payments.BuildUnits.Count);
    Assert.All(payments.BuildUnits, moved => Assert.Equal(new[] { PlanStatus.Moved }, moved.PlanStatus?.Statuses));
    Assert.Equal(2, openSystem.System.ComponentWithId(Orders).BuildUnits.Count);
  }

  [Fact]
  public void MoveBuildUnits_WithNoPlan_MovesInTheActualStateAsUnsavedWork()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.AddComponent(Payments, "Payments", null);
    OpenSystemApi api = NewApi(openSystem);
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);

    // When
    api.MoveBuildUnits(new[] { apiUnit }, Payments);

    // Then
    Assert.Contains(openSystem.System.ComponentWithId(Payments).BuildUnits, buildUnit => buildUnit.Id == ApiId);
    Assert.IsType<MoveBuildUnitsChange>(Assert.Single(openSystem.PendingChanges));
  }

  [Fact]
  public void MoveBuildUnits_AllAlreadyThere_ChangesNothing()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    int changesBefore = openSystem.PendingChanges.Count;
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);

    // When
    api.MoveBuildUnits(new[] { apiUnit }, Orders);

    // Then
    Assert.Equal(changesBefore, openSystem.PendingChanges.Count);
    Assert.Empty(api.PlanChanges);
  }

  [Fact]
  public void MoveBuildUnits_OneRefused_ChangesNothing()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.AddComponent(Payments, "Payments", null);
    openSystem.System.AddBuildUnit(Payments, ItemId.Parse("core"), "Payments Core", null, null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);
    BuildUnitRef coreUnit = new BuildUnitRef(Orders, ItemId.Parse("core"));

    // When
    Assert.Throws<DomainRuleException>(() => api.MoveBuildUnits(new[] { apiUnit, coreUnit }, Payments));

    // Then
    Assert.Empty(api.PlanChanges);
  }

  [Fact]
  public void BuildUnitMoveTargetsFor_GivesAReasonOnlyWhereANameIsTaken()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.AddComponent(Payments, "Payments", null);
    openSystem.System.AddComponent(Bank, "Bank", null);
    openSystem.System.AddBuildUnit(Bank, ItemId.Parse("gateway"), "Orders API", null, null);
    OpenSystemApi api = NewApi(openSystem);
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);

    // When
    BuildUnitMoveTargetsDto targets = api.BuildUnitMoveTargetsFor(new[] { apiUnit });

    // Then
    Assert.Null(targets.RefusedReasons[Orders]);
    Assert.Null(targets.RefusedReasons[Payments]);
    Assert.Equal("Another build unit in \"Bank\" is already named \"Orders API\".", targets.RefusedReasons[Bank]);
  }

  [Fact]
  public void BuildUnitMoveTargetsFor_UnderAPlan_UsesThePlannedView()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.AddComponent(Payments, "Payments", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddBuildUnit(Payments, ItemId.Parse("gateway"), "Orders API", null, null, null);
    BuildUnitRef apiUnit = new BuildUnitRef(Orders, ApiId);

    // When
    BuildUnitMoveTargetsDto targets = api.BuildUnitMoveTargetsFor(new[] { apiUnit });

    // Then
    Assert.NotNull(targets.RefusedReasons[Payments]);
  }

  [Fact]
  public void Find_WithComponentKind_FindsOnlyComponents()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    FindRequest request = new FindRequest("orders", null, true, Kinds: new[] { ItemKind.Component });

    // When
    IReadOnlyList<FoundItemDto> found = api.Find(request);

    // Then
    FoundItemDto orders = Assert.Single(found);
    Assert.Equal(Orders, orders.ItemId);
  }

  [Fact]
  public void AddIntegration_WithCodeEndsUnderAPlan_ChangesThePlan()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef calls = new IntegrationRef(
      LinkEndRef.ForCode(ItemKind.Member, ApiOwner, CodeKey.Parse("M:Shop.Orders.Order.Save")),
      ItemId.Parse("reference"),
      LinkEndRef.ForCode(ItemKind.Member, ApiOwner, CodeKey.Parse("M:Shop.Root.Run")),
      ItemId.Parse("target"),
      ItemId.Parse("calls"));

    // When
    api.AddIntegration(calls);

    // Then
    Assert.Single(openSystem.PlannedView!.Shown.AllLinks());
    Assert.Empty(openSystem.System.AllLinks());
  }

  [Fact]
  public void LinkTargetsFor_ACodeEndUnderAPlan_Answers()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    LinkEndRef save = LinkEndRef.ForCode(ItemKind.Member, ApiOwner, CodeKey.Parse("M:Shop.Orders.Order.Save"));

    // When
    LinkTargetsDto targets = api.LinkTargetsFor(save, ItemId.Parse("reference"));

    // Then
    CodeBoxRef run = CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse("M:Shop.Root.Run"));
    CodeBoxRef saveBox = CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse("M:Shop.Orders.Order.Save"));
    Assert.NotEmpty(targets.Pairs);
    Assert.NotNull(targets.CodeTargets![run].Pair);
    Assert.False(targets.CodeTargets.ContainsKey(saveBox));
  }

  [Fact]
  public void PlanningHelpFor_ABuildUnit_MapsTheHelp()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    openSystem.System.EditBuildUnit(Orders, ApiId, ApiId, "Orders API", null, null, ItemId.Parse("csharp"));
    OpenSystemApi api = NewApiWithHelp(openSystem);

    // When
    PlanningHelpDto help = api.PlanningHelpFor(ApiOwner);

    // Then
    PlanningKindDto type = help.Kinds.Single(kind => kind.Kind == CodeNodeKind.Type);
    Assert.Equal(new[] { "class", "interface" }, type.Labels);
    Assert.Equal(new PlanningDetailDto("modifiers", "Modifiers", false), Assert.Single(type.Details));
  }

  [Fact]
  public void PlanChanges_UnderAPlan_GivesTheTreeWithWhereToGo()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    api.AddBuildUnit(Payments, ApiId, "Api", null, null, null);

    // When
    IReadOnlyList<PlanChangeDto> changes = api.PlanChanges;

    // Then
    PlanChangeDto system = Assert.Single(changes);
    Assert.Equal(PlanItemRef.ForSystem(ItemId.Parse("shop")), system.Item);
    PlanChangeDto component = Assert.Single(system.Children);
    Assert.Equal(PlanItemRef.ForComponent(Payments), component.Item);
    Assert.Equal(new[] { PlanStatus.New }, component.Status.Statuses);
    Assert.Null(component.Level);
    PlanChangeDto buildUnit = Assert.Single(component.Children);
    Assert.Equal(PlanItemRef.ForBuildUnit(Payments, ApiId), buildUnit.Item);
    Assert.Equal(CodeScopeRef.ForComponent(Payments), buildUnit.Level);
  }

  [Fact]
  public void PlanChanges_CarryIsOwnChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.AddComponent(Payments, "Payments", null);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddBuildUnit(Payments, ApiId, "Api", null, null, null);

    // When
    IReadOnlyList<PlanChangeDto> changes = api.PlanChanges;

    // Then
    PlanChangeDto system = Assert.Single(changes);
    PlanChangeDto component = Assert.Single(system.Children);
    PlanChangeDto buildUnit = Assert.Single(component.Children);
    Assert.False(system.IsOwnChange);
    Assert.False(component.IsOwnChange);
    Assert.True(buildUnit.IsOwnChange);
  }

  [Fact]
  public void PlanChanges_WithNoPlan_IsEmpty()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);

    // When
    IReadOnlyList<PlanChangeDto> changes = api.PlanChanges;

    // Then
    Assert.Empty(changes);
  }

  [Fact]
  public void RevertPlanItem_UnderAPlan_DropsTheChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    api.AddBuildUnit(Payments, ApiId, "Api", null, null, null);

    // When
    api.RevertPlanItem(PlanItemRef.ForComponent(Payments));

    // Then
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.DoesNotContain(api.Current.Components, component => component.Id == Payments);
  }

  [Fact]
  public void RevertPlanItem_WithNoPlan_ThrowsOpenAPlanToRevert()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);

    // When
    Action revert = () => api.RevertPlanItem(PlanItemRef.ForComponent(Payments));

    // Then
    DomainRuleException exception = Assert.Throws<DomainRuleException>(revert);
    Assert.Equal(OpenSystemApi.OpenAPlanToRevertReason, exception.Message);
  }

  [Fact]
  public void AddFlowStep_NoPlanOpen_ThrowsDomainRuleException()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Planning.FlowPlans.Shop()));
    FlowStepDraft draft = new FlowStepDraft(RunBox, FlowNodeKind.Exit, null, "throw", null, new FlowPlace(null, 0, "0"));

    // When
    DomainRuleException exception = Assert.Throws<DomainRuleException>(() => api.AddFlowStep(draft));

    // Then
    Assert.Equal(OpenSystemApi.OpenAPlanFirstReason, exception.Message);
  }

  [Fact]
  public void AddFlowStep_UnderAPlan_ShowsInMethodFlowAsAdded()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Planning.FlowPlans.Shop()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    FlowStepDraft draft = new FlowStepDraft(RunBox, FlowNodeKind.MemberUse, LoadBox, null, null, new FlowPlace(null, 0, "0"));

    // When
    api.AddFlowStep(draft);

    // Then
    MethodFlowDto flow = api.MethodFlowFor(new MethodFlowRequest(RunBox, Array.Empty<string>(), Array.Empty<string>(), true, false));
    FlowNodeDto added = flow.Root.Branches.SelectMany(branch => branch.Nodes).Single(node => node.PlanStatus?.Statuses.Contains(PlanStatus.New) == true);
    Assert.Equal(LoadBox, added.Box);
  }

  [Fact]
  public void RevertPlanItem_AFlowStep_DropsItAndTheCallsLinkItAdded()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddFlowStep(new FlowStepDraft(RunBox, FlowNodeKind.MemberUse, LoadBox, null, null, new FlowPlace(null, 0, "0")));
    MethodFlowDto flow = api.MethodFlowFor(new MethodFlowRequest(RunBox, Array.Empty<string>(), Array.Empty<string>(), true, false));
    FlowStepRef step = flow.Root.Branches.SelectMany(branch => branch.Nodes).Single(node => node.PlanStatus?.Statuses.Contains(PlanStatus.New) == true).Step!.Value;

    // When
    api.RevertPlanItem(PlanItemRef.ForFlowStep(step.Member, step.Key));

    // Then
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  [Fact]
  public void MethodFlowFor_MethodThePlanAdds_IsAnEmptyFlow()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddCodeNode(ApiOwner, Planning.FlowPlans.ServiceKey, CodeNodeKind.Member, "method", "Pay", null, NoDetails);
    CodeBoxRef pay = CodeBoxRef.ForNode(ApiOwner, PlannedMemberNamed(openSystem, "Pay"));

    // When
    MethodFlowDto flow = api.MethodFlowFor(new MethodFlowRequest(pay, Array.Empty<string>(), Array.Empty<string>(), true, false));

    // Then
    Assert.Empty(flow.Root.Branches.SelectMany(branch => branch.Nodes));
    Assert.Equal(new[] { PlanStatus.New }, flow.Root.PlanStatus?.Statuses);
  }

  [Fact]
  public void CodeMapFor_MethodThePlanAdds_HasFlowTrue()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddCodeNode(ApiOwner, Planning.FlowPlans.ServiceKey, CodeNodeKind.Member, "method", "Pay", null, NoDetails);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForNode(ApiOwner, Planning.FlowPlans.ServiceKey)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.True(map.Boxes.Single(box => box.Name.StartsWith("Pay", StringComparison.Ordinal)).HasFlow);
  }

  [Fact]
  public void CodeMapFor_WithOpenDiffs_OpensTheDiffBoxes_AndNamesThemInOpenedDiffs()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(LoadBox, "«method»", "Load()", "Loads the order", NoDetails);
    CodeBoxRef service = CodeBoxRef.ForNode(ApiOwner, Planning.FlowPlans.ServiceKey);
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(Array.Empty<CodeBoxRef>());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Equal(new[] { service }, map.OpenedDiffs);
    Assert.True(map.Boxes.Single(box => box.Ref == service).IsExpanded);
  }

  [Fact]
  public void CodeMapFor_WithOpenDiffsFromAStartingBox_OpensOnlyTheReachedDiffs()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(ShopBox("M:Shop.Orders.Order.Save"), "«method»", "Save()", "Saves the order", NoDetails);
    api.EditCodeNode(ShopBox("M:Shop.Root.Run"), "«method»", "Run()", "Runs the shop", NoDetails);
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(new[] { ShopBox("M:Shop.Orders.Order.Line.Total") });
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Contains(ShopBox("T:Shop.Orders.Order"), map.OpenedDiffs!);
    Assert.DoesNotContain(ShopBox("T:Shop.Root"), map.OpenedDiffs!);
  }

  [Fact]
  public void CodeMapFor_WithOpenDiffsFromAStartingBox_AnswersTheCallStack()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(CodeMaps.CodeMapBuilderTests.SystemWithApiCode());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(ShopBox("M:Shop.Orders.Order.Save"), "«method»", "Save()", "Saves the order", NoDetails);
    api.EditCodeNode(ShopBox("M:Shop.Root.Run"), "«method»", "Run()", "Runs the shop", NoDetails);
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(new[] { ShopBox("M:Shop.Orders.Order.Line.Total") });
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Contains(ShopBox("T:Shop.Orders.Order"), map.CallStack!);
    Assert.Contains(ShopBox("T:Shop.Orders.Order.Line"), map.CallStack!);
    Assert.DoesNotContain(ShopBox("T:Shop.Root"), map.CallStack!);
  }

  [Fact]
  public void CodeMapFor_WithOpenDiffsAndNoStartingBoxes_AnswersAnEmptyCallStack()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(LoadBox, "«method»", "Load()", "Loads the order", NoDetails);
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(Array.Empty<CodeBoxRef>());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Empty(map.CallStack!);
  }

  [Fact]
  public void CodeMapFor_WithoutOpenDiffs_AnswersNoCallStack()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Null(map.CallStack);
  }

  [Fact]
  public void CodeMapFor_WithoutOpenDiffs_GivesNoOpenedDiffs()
  {
    // Given
    OpenSystem openSystem = OpenSystemOn(Planning.FlowPlans.Shop());
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(LoadBox, "«method»", "Load()", "Loads the order", NoDetails);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(ApiOwner)), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Null(map.OpenedDiffs);
  }

  private static CodeKey PlannedMemberNamed(OpenSystem openSystem, string name)
  {
    return openSystem.PlannedView!.Shown.Components
      .SelectMany(component => component.BuildUnits)
      .SelectMany(buildUnit => buildUnit.Code?.Nodes ?? Array.Empty<CodeNode>())
      .Single(node => node.Name.StartsWith(name, StringComparison.Ordinal))
      .Key;
  }

  private static OpenSystem OpenSystemOn(SoftwareSystem system)
  {
    return new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop());
  }

  private static OpenSystemApi NewApiWithHelp(OpenSystem openSystem)
  {
    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    Core.Planning.PlanningHelpFinder help = new Core.Planning.PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe(), help);
  }

  // Group "logging" holds Serilog and Dapper; NLog is in no group.
  private static OpenSystem OpenSystemWithLogging()
  {
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("Dapper", "2.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    openSystem.System.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog", "Dapper" }, null);
    return openSystem;
  }

  private static SoftwareSystem SystemWithPlan()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddPlan(PlanId, "Add payments", null, Links, FakeClock.AtTen().Now);
    return system;
  }

  internal static OpenSystem NewOpenSystem()
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    return new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop());
  }

  private static OpenSystemApi NewSavedApi(FakeSystemFolderStore store, SoftwareSystem system)
  {
    store.PutSystem(SavedFolderPath, system);
    OpenSystemPorts ports = CorePorts.With(store, new FakeCodeLocationSettings());
    OpenSystem openSystem = new OpenSystem(system, SavedFolderPath, ports, Editor.Desktop());
    return NewApi(openSystem);
  }

  internal static OpenSystemApi NewApi(OpenSystem openSystem)
  {
    IReadOnlyList<ICodeAdapter> adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    return new OpenSystemApi(openSystem, adapters, new FakeDiskProbe());
  }

  [Fact]
  public void EditPackageGroup_UnderAPlan_WithANewId_KeepsItsPlannedPackages()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    openSystem.System.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.MovePackagesToGroup(new[] { "NLog" }, ItemId.Parse("logging"), null);
    ItemId writersId = ItemId.Parse("log-writers");

    // When
    api.EditPackageGroup(ItemId.Parse("logging"), writersId, "Log writers", null);

    // Then
    Assert.Equal(ItemId.Parse("logging"), Assert.Single(openSystem.System.PackageGroups).Id);
    PackageGroupDto group = Assert.Single(api.Current.PackageGroups);
    Assert.Equal(writersId, group.Id);
    Assert.Equal("Log writers", group.Name);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Null(group.PlanStatus!.Value.Problem);
  }

  [Fact]
  public void RemovePackageGroup_UnderAPlanThatAddedIt_DropsItsEntryAndItsMemberships()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId loggingId = ItemId.Parse("logging");
    api.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog" }, null);

    // When
    api.RemovePackageGroup(loggingId);

    // Then
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Empty(api.Current.PackageGroups);
  }

  [Fact]
  public void RevertPlanItem_AGroup_DropsItsEntryAndItsMemberships()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId loggingId = ItemId.Parse("logging");
    api.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);

    // When
    api.RevertPlanItem(PlanItemRef.ForPackageGroup(loggingId));

    // Then
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Empty(api.Current.PackageGroups);
  }

  [Fact]
  public void RevertPlanItem_ARenamedGroupThatLostAPackage_LeavesThePackageOut()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithLogging();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId loggingId = ItemId.Parse("logging");
    ItemId logId = ItemId.Parse("log");
    api.MovePackagesToGroup(new[] { "Dapper" }, null, null);
    api.EditPackageGroup(loggingId, logId, "Logging", null);

    // When
    api.RevertPlanItem(PlanItemRef.ForPackageGroup(logId));

    // Then
    Core.Planning.Entries.PlanEntry kept = Assert.Single(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Equal(Core.Planning.PlanItemRef.ForPackageMembership("Dapper"), kept.Item);
    PackageGroupDto group = Assert.Single(api.Current.PackageGroups);
    Assert.Equal(loggingId, group.Id);
    Assert.Equal(new[] { "Serilog" }, group.PackageNames);
  }

  [Fact]
  public void RevertPlanItem_ARenamedGroupWithAPackageMovedIn_LeavesNoEntryNamingTheNewId()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithLogging();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId loggingId = ItemId.Parse("logging");
    ItemId logId = ItemId.Parse("log");
    api.MovePackagesToGroup(new[] { "NLog" }, loggingId, null);
    api.EditPackageGroup(loggingId, logId, "Logging", null);

    // When
    api.RevertPlanItem(PlanItemRef.ForPackageGroup(logId));

    // Then
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    PackageGroupDto group = Assert.Single(api.Current.PackageGroups);
    Assert.Equal(loggingId, group.Id);
    Assert.Equal(new[] { "Serilog", "Dapper" }, group.PackageNames);
  }

  [Fact]
  public void RevertPlanItem_AMembership_DropsOnlyIt()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    ItemId loggingId = ItemId.Parse("logging");
    api.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog", "NLog" }, null);

    // When
    api.RevertPlanItem(PlanItemRef.ForPackageMembership("NLog"));

    // Then
    Assert.Equal(2, openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries.Count);
    Assert.Equal(new[] { "Serilog" }, Assert.Single(api.Current.PackageGroups).PackageNames);
  }

  [Fact]
  public void RemoveItems_UnderAPlan_FoldsEveryRemovalIntoThePlan()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    ItemId componentId = ItemId.Parse("orders");
    openSystem.System.AddComponent(componentId, "Orders", null);
    openSystem.System.AddExternalSystem(ItemId.Parse("stripe"), "Stripe", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    api.RemoveItems(new[] { PlanItemRef.ForComponent(componentId), PlanItemRef.ForExternalSystem(ItemId.Parse("stripe")) });

    // Then
    Assert.Equal(2, openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries.Count);
    Assert.Contains(api.Current.Components, component => component.Id == componentId);
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Removed, summary.Action);
    Assert.Equal(2, summary.Count);
    Assert.Equal(PlanId, summary.PlanId);
  }

  [Fact]
  public void AddPackageGroup_UnderAPlan_PlansTheGroupAndEachMembershipAsOneChange()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[]
    {
      new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()),
      new ExternalPackage("NLog", "5.2.0", false, Array.Empty<CodeNode>()),
    });
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);
    ItemId loggingId = ItemId.Parse("logging");

    // When
    api.AddPackageGroup(loggingId, "Logging", null, new[] { "Serilog", "NLog" }, CodeScopeRef.ForSystem());

    // Then
    Assert.Empty(openSystem.System.PackageGroups);
    Assert.Equal(3, openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries.Count);
    PackageGroupDto group = Assert.Single(api.Current.PackageGroups);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Equal(PlanStatus.New, Assert.Single(group.PlanStatus!.Value.Statuses));
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Grouped, summary.Action);
    Assert.Equal("Logging", summary.TargetName);
    Assert.Equal(PlanId, summary.PlanId);
  }

  [Fact]
  public void MovePackagesToGroup_UnderAPlan_PlansOneMembershipPerPackageAndSumsUpTheMove()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.SetExternalPackages(new[] { new ExternalPackage("Serilog", "3.1.0", false, Array.Empty<CodeNode>()) });
    openSystem.System.AddPackageGroup(ItemId.Parse("logging"), "Logging", null, new[] { "Serilog" }, null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    api.MovePackagesToGroup(new[] { "Serilog" }, null, CodeScopeRef.ForSystem());

    // Then
    Assert.Equal(new[] { "Serilog" }, openSystem.System.PackageGroups[0].PackageNames);
    Assert.Single(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
    Assert.Empty(Assert.Single(api.Current.PackageGroups).PackageNames);
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.LeftGroup, summary.Action);
    Assert.Equal("Logging", summary.TargetName);
  }

  [Fact]
  public void CodeMapFor_UnderAPlan_MarksBoxesOutsideTheDiffs()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddComponent(Payments, "Payments", null);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.True(map.Boxes.Single(box => box.Name == "Orders").DiffMarks.Outside);
    Assert.False(map.Boxes.Single(box => box.Name == "Payments").DiffMarks.Outside);
  }

  [Fact]
  public void CodeMapFor_WithNoPlanOpen_MarksNothing()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    OpenSystemApi api = NewApi(openSystem);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.False(map.Boxes.Single(box => box.Name == "Orders").DiffMarks.Outside);
  }

  [Fact]
  public void CodeMapFor_DiffsOnly_LeavesOutOutsideBoxesAndTheirLinesAndMarksLeftOutNeighbours()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithAChainOfBuildUnits();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef apiUsesDomain = SystemMapper.ToRef(PackageReference(ApiId, ItemId.Parse("domain")));
    api.RemoveIntegration(apiUsesDomain);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(Orders), Array.Empty<CodeBoxRef>(), false, DiffsOnly: true);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Equal(new[] { "Domain", "Orders API" }, map.Boxes.Select(box => box.Name).Order());
    Assert.True(map.Boxes.Single(box => box.Name == "Domain").HasLeftOutNeighbors);
    Assert.False(map.Boxes.Single(box => box.Name == "Orders API").HasLeftOutNeighbors);
    CodeLineDto line = Assert.Single(map.Lines);
    Assert.Equal(ApiId, line.From.Owner.BuildUnit?.Id);
  }

  [Fact]
  public void CodeMapFor_UnderAPlan_MarksAnUnchangedTargetOutsidePrimaryDiffs()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithAChainOfBuildUnits();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef apiUsesDomain = SystemMapper.ToRef(PackageReference(ApiId, ItemId.Parse("domain")));
    api.RemoveIntegration(apiUsesDomain);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(Orders), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto domain = map.Boxes.Single(box => box.Name == "Domain");
    CodeBoxDto ordersApi = map.Boxes.Single(box => box.Name == "Orders API");
    Assert.False(domain.DiffMarks.Outside);
    Assert.True(domain.DiffMarks.OutsidePrimary);
    Assert.False(ordersApi.DiffMarks.OutsidePrimary);
  }

  [Fact]
  public void CodeMapFor_UnderAPlan_MarksAnUnchangedBoxJoinedOnlyByARemovedLineOutsideLessRemoved()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithAChainOfBuildUnits();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef apiUsesDomain = SystemMapper.ToRef(PackageReference(ApiId, ItemId.Parse("domain")));
    api.RemoveIntegration(apiUsesDomain);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(Orders), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto domain = map.Boxes.Single(box => box.Name == "Domain");
    CodeBoxDto ordersApi = map.Boxes.Single(box => box.Name == "Orders API");
    Assert.False(domain.DiffMarks.Outside);
    Assert.True(domain.DiffMarks.OutsideLessRemoved);
    Assert.False(ordersApi.DiffMarks.OutsideLessRemoved);
  }

  [Fact]
  public void CodeMapFor_UnderAPlan_SetsIsWhollyRemovedOnALineWhoseEveryLinkIsRemoved()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithAChainOfBuildUnits();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef apiUsesDomain = SystemMapper.ToRef(PackageReference(ApiId, ItemId.Parse("domain")));
    api.RemoveIntegration(apiUsesDomain);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(Orders), Array.Empty<CodeBoxRef>(), false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeLineDto removed = map.Lines.Single(line => line.From.Owner.BuildUnit?.Id == ApiId);
    CodeLineDto kept = map.Lines.Single(line => line.From.Owner.BuildUnit?.Id != ApiId);
    Assert.True(removed.IsWhollyRemoved);
    Assert.False(kept.IsWhollyRemoved);
  }

  [Fact]
  public void CodeMapFor_DiffsOnlyRequest_StillLeavesOutOnlyTodaysOutsideBoxes()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithAChainOfBuildUnits();
    OpenSystemApi api = NewApi(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    IntegrationRef apiUsesDomain = SystemMapper.ToRef(PackageReference(ApiId, ItemId.Parse("domain")));
    api.RemoveIntegration(apiUsesDomain);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(Orders), Array.Empty<CodeBoxRef>(), false, DiffsOnly: true);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeBoxDto domain = map.Boxes.Single(box => box.Name == "Domain");
    Assert.True(domain.DiffMarks.OutsideLessRemoved);
  }

  [Fact]
  public void MethodFlowFor_UnderAPlan_MarksARemovedStepOutsideLessRemoved()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(ShopWhereSaveUsesLoad()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.RemoveFlowStep(new FlowStepRef(RunBox, "1"));
    MethodFlowRequest request = new MethodFlowRequest(RunBox, Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    List<FlowNodeDto> steps = flow.Root.Branches.SelectMany(branch => branch.Nodes).ToList();
    FlowNodeDto removedExit = steps.Single(node => node.PlanStatus?.Statuses.Contains(PlanStatus.Removed) == true);
    Assert.False(removedExit.DiffMarks.Outside);
    Assert.True(removedExit.DiffMarks.OutsideLessRemoved);
  }

  [Fact]
  public void MethodFlowFor_UnderAPlan_MarksPrimaryDiffsLikeDiffs()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(ShopWhereSaveUsesLoad()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddFlowStep(new FlowStepDraft(RunBox, FlowNodeKind.Exit, null, "return", null, new FlowPlace(null, 0, "1")));
    MethodFlowRequest request = new MethodFlowRequest(RunBox, Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    List<FlowNodeDto> steps = flow.Root.Branches.SelectMany(branch => branch.Nodes).ToList();
    FlowNodeDto saveUse = steps.Single(node => node.Box == SaveBox);
    FlowNodeDto plannedExit = steps.Single(node => node.PlanStatus?.Statuses.Contains(PlanStatus.New) == true);
    Assert.True(saveUse.DiffMarks.OutsidePrimary);
    Assert.False(plannedExit.DiffMarks.OutsidePrimary);
  }

  [Fact]
  public void CodeMapFor_DiffsOnlyWithNoPlanOpen_IsRefused()
  {
    // Given
    OpenSystem openSystem = NewOpenSystem();
    OpenSystemApi api = NewApi(openSystem);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForSystem(), Array.Empty<CodeBoxRef>(), false, DiffsOnly: true);

    // When
    DomainRuleException thrown = Assert.Throws<DomainRuleException>(() => api.CodeMapFor(request));

    // Then
    Assert.Equal(OpenSystemApi.DiffsOnlyNeedsAPlanReason, thrown.Message);
  }

  [Fact]
  public void MethodFlowFor_UnderAPlan_MarksNodesAndDiffsOnlyLeavesThemOut()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(ShopWhereSaveUsesLoad()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.AddFlowStep(new FlowStepDraft(RunBox, FlowNodeKind.Exit, null, "return", null, new FlowPlace(null, 0, "1")));
    MethodFlowRequest marked = new MethodFlowRequest(RunBox, Array.Empty<string>(), Array.Empty<string>(), true, false);
    MethodFlowRequest diffsOnly = marked with { DiffsOnly = true };

    // When
    MethodFlowDto flow = api.MethodFlowFor(marked);
    MethodFlowDto onlyDiffs = api.MethodFlowFor(diffsOnly);

    // Then
    FlowNodeDto saveUse = flow.Root.Branches.SelectMany(branch => branch.Nodes).Single(node => node.Box == SaveBox);
    FlowNodeDto plannedExit = flow.Root.Branches.SelectMany(branch => branch.Nodes).Single(node => node.PlanStatus?.Statuses.Contains(PlanStatus.New) == true);
    Assert.True(saveUse.DiffMarks.Outside);
    Assert.False(plannedExit.DiffMarks.Outside);
    FlowNodeDto keptStep = Assert.Single(onlyDiffs.Root.Branches.SelectMany(branch => branch.Nodes));
    Assert.Equal(plannedExit.Path, keptStep.Path);
    Assert.True(onlyDiffs.Root.HasLeftOutNeighbors);
  }

  // Build units Orders API → Domain → Shared, each joined to the next by a package reference.
  private static OpenSystem OpenSystemWithAChainOfBuildUnits()
  {
    ItemId domainId = ItemId.Parse("domain");
    ItemId sharedId = ItemId.Parse("shared");
    OpenSystem openSystem = NewOpenSystem();
    openSystem.System.AddComponent(Orders, "Orders", null);
    openSystem.System.AddBuildUnit(Orders, ApiId, "Orders API", null, null);
    openSystem.System.AddBuildUnit(Orders, domainId, "Domain", null, null);
    openSystem.System.AddBuildUnit(Orders, sharedId, "Shared", null, null);
    openSystem.System.AddIntegration(PackageReference(ApiId, domainId));
    openSystem.System.AddIntegration(PackageReference(domainId, sharedId));
    return openSystem;
  }

  private static Integration PackageReference(ItemId sourceId, ItemId targetId)
  {
    LinkEnd source = LinkEnd.ForBuildUnit(Orders, sourceId);
    LinkEnd target = LinkEnd.ForBuildUnit(Orders, targetId);
    return new Integration(source, IntegrationCatalog.PackageManagerId, target, IntegrationCatalog.PackageId, IntegrationCatalog.PackageReferenceId);
  }

  private static readonly CodeBoxRef FollowRunBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.RunKey);
  private static readonly CodeBoxRef FollowLoadBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.LoadKey);
  private static readonly CodeBoxRef FollowStoreBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.StoreKey);
  private static readonly CodeBoxRef FollowCheckoutBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.CheckoutKey);

  [Fact]
  public void EditCodeNode_ChangingAMembersParameters_MarksTheLineAndCallerModified()
  {
    // Given
    OpenSystemApi api = NewFollowApiWithHelp();
    api.StartPlan(PlanId, "Add payments", null, Links);

    // When
    api.EditCodeNode(FollowLoadBox, "«method»", "Load", null, LoadParameters("int"));

    // Then
    CodeMapDto map = api.CodeMapFor(FollowShopMap());
    CodeLineDto fromRun = map.Lines.Single(line => line.From == FollowRunBox && line.To.Owner == ApiOwner);
    CodeBoxDto run = BoxesIn(map.Boxes).Single(box => box.Ref == FollowRunBox);
    List<PlanChangeDto> listed = Flattened(api.PlanChanges);
    Assert.True(fromRun.PlanStatus?.Statuses.Contains(PlanStatus.Modified));
    Assert.True(run.PlanStatus?.Statuses.Contains(PlanStatus.Modified));
    Assert.Contains(listed, change => change.Box == FollowStoreBox);
    Assert.DoesNotContain(listed, change => change.Box == FollowCheckoutBox || change.Box == FollowRunBox);
  }

  [Fact]
  public void EditCodeNode_BackToTheCode_DropsTheMarks()
  {
    // Given
    OpenSystem openSystem = FollowShopWithHelp();
    OpenSystemApi api = NewApiWithHelp(openSystem);
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(FollowLoadBox, "«method»", "Load", null, LoadParameters("int"));
    CodeLineDto markedLine = api.CodeMapFor(FollowShopMap()).Lines.Single(line => line.From == FollowRunBox && line.To.Owner == ApiOwner);
    CodeBoxRef changedLoad = markedLine.To;

    // When
    api.EditCodeNode(changedLoad, "«method»", "Load", null, NoDetails);

    // Then
    CodeMapDto map = api.CodeMapFor(FollowShopMap());
    CodeLineDto fromRun = map.Lines.Single(line => line.From == FollowRunBox && line.To.Owner == ApiOwner);
    CodeBoxDto run = BoxesIn(map.Boxes).Single(box => box.Ref == FollowRunBox);
    Assert.True(markedLine.PlanStatus?.Statuses.Contains(PlanStatus.Modified));
    Assert.Equal(new[] { PlanStatus.Unchanged }, fromRun.PlanStatus?.Statuses);
    Assert.Equal(new[] { PlanStatus.Unchanged }, run.PlanStatus?.Statuses);
    Assert.Empty(openSystem.System.PlanAt(PlanPlace.InPlansFolderFor(PlanId)).Entries);
  }

  // The follow shop's Shop namespace, with Checkout and Store open.
  private static CodeMapRequest FollowShopMap()
  {
    CodeBoxRef shopBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.ShopKey);
    return new CodeMapRequest(CodeScopeRef.ForBox(shopBox), new[] { FollowCheckoutBox, FollowStoreBox }, false);
  }

  private static IReadOnlyDictionary<string, string> LoadParameters(string parameters)
  {
    return new Dictionary<string, string> { [FakeCodePlanningHelp.ParametersField] = parameters };
  }

  // The follow shop, with the fake language help both in the open system's ports and in the API.
  private static OpenSystem FollowShopWithHelp()
  {
    Core.Planning.PlanningHelpFinder help = new Core.Planning.PlanningHelpFinder(new ICodePlanningHelp[] { new FakeCodePlanningHelp() });
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), planningHelp: help);
    return new OpenSystem(Planning.FollowPlans.Shop(), null, ports, Editor.Desktop());
  }

  private static OpenSystemApi NewFollowApiWithHelp() => NewApiWithHelp(FollowShopWithHelp());

  // Every box at any depth.
  private static List<CodeBoxDto> BoxesIn(IEnumerable<CodeBoxDto> boxes)
  {
    return boxes.SelectMany(box => BoxesIn(box.Children).Prepend(box)).ToList();
  }

  private static List<PlanChangeDto> Flattened(IEnumerable<PlanChangeDto> changes)
  {
    return changes.SelectMany(change => Flattened(change.Children).Prepend(change)).ToList();
  }

  [Fact]
  public void CodeMapFor_DiffsOnlyWithAMarkedCaller_KeepsTheCallersBox()
  {
    // Given
    OpenSystemApi api = NewFollowApiWithHelp();
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.EditCodeNode(FollowLoadBox, "«method»", "Load", null, LoadParameters("int"));
    CodeMapRequest request = FollowShopMap() with { DiffsOnly = true };

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    Assert.Contains(BoxesIn(map.Boxes), box => box.Ref == FollowRunBox);
  }

  [Fact]
  public void CodeMapFor_ShowRemovedOffWithALinkIntoARemovedType_LeavesTheLineOut()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Planning.FollowPlans.Shop()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.RemoveCodeNode(FollowStoreBox);

    // When
    CodeMapDto map = api.CodeMapFor(FollowShopMap());

    // Then
    CodeLineDto runToLoad = map.Lines.Single(line => line.From == FollowRunBox && line.To == FollowLoadBox);
    Assert.True(runToLoad.IsWhollyRemoved);
  }

  [Fact]
  public void CodeMapFor_UnderAPlanRemovingAType_MarksTheLineIntoItRemoved()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Planning.FollowPlans.Shop()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.RemoveCodeNode(FollowStoreBox);
    CodeBoxRef shopBox = CodeBoxRef.ForNode(ApiOwner, Planning.FollowPlans.ShopKey);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(shopBox), new[] { FollowCheckoutBox, FollowStoreBox }, false);

    // When
    CodeMapDto map = api.CodeMapFor(request);

    // Then
    CodeLineDto runToLoad = map.Lines.Single(line => line.From == FollowRunBox && line.To == FollowLoadBox);
    Assert.Equal(new[] { PlanStatus.Removed }, runToLoad.PlanStatus?.Statuses);
  }

  [Fact]
  public void MethodFlowFor_UnderAPlanRemovingAMember_MarksTheStepUsingItRemoved()
  {
    // Given
    OpenSystemApi api = NewApi(OpenSystemOn(Planning.FollowPlans.Shop()));
    api.StartPlan(PlanId, "Add payments", null, Links);
    api.RemoveCodeNode(FollowLoadBox);
    MethodFlowRequest request = new MethodFlowRequest(FollowRunBox, Array.Empty<string>(), Array.Empty<string>(), true, false);

    // When
    MethodFlowDto flow = api.MethodFlowFor(request);

    // Then
    FlowNodeDto usesLoad = flow.Root.Branches.SelectMany(branch => branch.Nodes).Single(node => node.Box == FollowLoadBox);
    Assert.Equal(new[] { PlanStatus.Removed }, usesLoad.PlanStatus?.Statuses);
  }

  private static readonly CodeBoxRef SaveBox = CodeBoxRef.ForNode(ApiOwner, Planning.FlowPlans.Save.CodeKey!);

  // The flow shop, with Save's own flow using Load, so Run's flow reaches two levels down.
  private static SoftwareSystem ShopWhereSaveUsesLoad()
  {
    SoftwareSystem system = Planning.FlowPlans.Shop();
    MethodFlow runFlow = new MethodFlow(new[] { FlowStep.ForMemberUse("0", Planning.FlowPlans.Save, 10), FlowStep.ForExit("1", "return", 11) });
    MethodFlow saveFlow = new MethodFlow(new[] { FlowStep.ForMemberUse("0", Planning.FlowPlans.Load, 20) });
    CodeKey serviceKey = Planning.FlowPlans.ServiceKey;
    CodeNode[] nodes =
    {
      new CodeNode(serviceKey, CodeNodeKind.Type, "«class»", "Service", null, null),
      new CodeNode(Planning.FlowPlans.RunKey, CodeNodeKind.Member, "«method»", "Run()", serviceKey, serviceKey, flow: runFlow),
      new CodeNode(Planning.FlowPlans.Save.CodeKey!, CodeNodeKind.Member, "«method»", "Save()", serviceKey, serviceKey, flow: saveFlow),
      new CodeNode(Planning.FlowPlans.Load.CodeKey!, CodeNodeKind.Member, "«method»", "Load()", serviceKey, serviceKey),
    };
    Integration[] links =
    {
      Planning.FlowPlans.Calls(Planning.FlowPlans.Run, Planning.FlowPlans.Save) with { IsFromCode = true },
      Planning.FlowPlans.Calls(Planning.FlowPlans.Save, Planning.FlowPlans.Load) with { IsFromCode = true },
    };
    DateTimeOffset generatedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    system.SetBuildUnitCode(Planning.FlowPlans.OrdersId, Planning.FlowPlans.ApiId, new BuildUnitCode(generatedAt, null, nodes, links, true));
    return system;
  }

  // A node of the Api build unit in CodeMapBuilderTests' shop.
  private static CodeBoxRef ShopBox(string key) => CodeBoxRef.ForNode(ApiOwner, CodeKey.Parse(key));
}
