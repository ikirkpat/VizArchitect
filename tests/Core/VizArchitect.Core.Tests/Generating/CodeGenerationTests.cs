using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Generating;

public class CodeGenerationTests
{
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId BillingId = ItemId.Parse("billing");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly ItemId CSharpId = ItemId.Parse("csharp");
  private static readonly string CodeLocation = Path.GetFullPath("/code/shop");
  private static readonly string ApiPath = FullPath("src/Orders.Api/Orders.Api.csproj");
  private static readonly string CorePath = FullPath("src/Orders.Core/Orders.Core.csproj");
  private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
  private static readonly TimeSpan NoMoreStartWait = TimeSpan.FromMilliseconds(200);

  [Fact]
  public async Task Run_ReadsTheBuildUnit_AppliesOneChange()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Service") }));
    OpenSystem openSystem = OpenSystemWithApi();
    int changedCount = 0;
    openSystem.Changed += (sender, args) => changedCount++;
    CodeGeneration generation = NewGeneration(adapter);

    // When
    await generation.Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath }, adapter.ReadPaths);
    Assert.Equal(1, changedCount);
    Assert.IsType<GenerateCodeChange>(Assert.Single(openSystem.PendingChanges));
    BuildUnitCode code = BuildUnitOf(openSystem, ApiId).Code!;
    Assert.Equal(Now, code.LastGeneratedAt);
    Assert.Equal("T:Orders.Service", Assert.Single(code.Nodes).Key.Value);
  }

  [Fact]
  public async Task Run_KeepsEachNodesSpotAsAPathInsideTheCodeLocation()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    CodeSpotInfo readSpot = new CodeSpotInfo(FullPath("src/Orders.Api/Order.cs"), 12);
    CodeNodeInfo order = new CodeNodeInfo(CodeKey.Parse("T:Orders.Order"), CodeNodeKind.Type, "«class»", "Order", null, null, readSpot);
    adapter.Script(ApiPath, Result(new[] { order }));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    CodeNode node = Assert.Single(BuildUnitOf(openSystem, ApiId).Code!.Nodes);
    Assert.Equal(new CodeSpot(CodePath.Parse("src/Orders.Api/Order.cs"), 12), node.Spot);
  }

  [Fact]
  public async Task Run_KeepsEachMembersDetails()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    Dictionary<string, string> readDetails = new Dictionary<string, string> { ["parameters"] = "int amount", ["returnType"] = "bool" };
    CodeKey orderKey = CodeKey.Parse("T:Orders.Order");
    CodeNodeInfo pay = new CodeNodeInfo(CodeKey.Parse("M:Orders.Order.Pay(System.Int32)"), CodeNodeKind.Member, "«method»", "Pay(int)", orderKey, orderKey, null, readDetails);
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Order"), pay }));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    CodeNode node = BuildUnitOf(openSystem, ApiId).Code!.Nodes.Single(candidate => candidate.Key == pay.Key);
    Assert.Equal(readDetails, node.Details);
  }

  [Fact]
  public async Task Run_WhenANodesFileIsOutsideTheCodeLocation_KeepsNoSpot()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    string outsideFile = Path.GetFullPath("/elsewhere/Generated.cs");
    CodeSpotInfo readSpot = new CodeSpotInfo(outsideFile, 3);
    CodeNodeInfo order = new CodeNodeInfo(CodeKey.Parse("T:Orders.Order"), CodeNodeKind.Type, "«class»", "Order", null, null, readSpot);
    adapter.Script(ApiPath, Result(new[] { order }));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    CodeNode node = Assert.Single(BuildUnitOf(openSystem, ApiId).Code!.Nodes);
    Assert.Null(node.Spot);
  }

  [Fact]
  public async Task Run_NoAdapter_SetsProblem()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi(languageAdapterId: null);

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(CodeGeneration.NoAdapterProblem, BuildUnitOf(openSystem, ApiId).Code!.CodeProblem);
    Assert.Empty(adapter.ReadPaths);
  }

  [Fact]
  public async Task Run_NoCodePath_SetsProblem()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi(codePath: null);

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(CodeGeneration.NoCodePathProblem, BuildUnitOf(openSystem, ApiId).Code!.CodeProblem);
  }

  [Fact]
  public async Task Run_NoCodeLocation_SetsProblem()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi(codeLocation: null);

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(CodeGeneration.NoCodeLocationProblem, BuildUnitOf(openSystem, ApiId).Code!.CodeProblem);
  }

  [Fact]
  public async Task Run_AdapterProblem_KeepsOldContents()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    DateTimeOffset earlier = Now.AddDays(-1);
    openSystem.System.SetBuildUnitCode(OrdersId, ApiId, new BuildUnitCode(earlier, null, new[] { Node(Type("T:Orders.Old")) }, Array.Empty<Integration>()));
    adapter.Script(ApiPath, CodeReadResult.WithProblem("It isn't restored."));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    BuildUnitCode code = BuildUnitOf(openSystem, ApiId).Code!;
    Assert.Equal("It isn't restored.", code.CodeProblem);
    Assert.Equal(earlier, code.LastGeneratedAt);
    Assert.Single(code.Nodes);
  }

  [Fact]
  public async Task Run_UnknownBuildUnit_Throws()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();

    // When / Then
    await Assert.ThrowsAsync<DomainRuleException>(
      () => NewGeneration(new FakeCodeAdapter()).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ItemId.Parse("nope")) }, new RecordingProgress<GenerationProgressDto>()));
  }

  [Fact]
  public async Task Run_ReferencedNeverGenerated_ReadsItToo()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(new[] { Type("T:Core.Store") }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }, adapter.ReadPaths);
    Assert.NotNull(BuildUnitOf(openSystem, ItemId.Parse("core")).Code!.LastGeneratedAt);
  }

  [Fact]
  public async Task Run_ReportsEachAdapterReportWithTheBuildUnitAndRunCounts()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Service") }));

    adapter.ScriptProgress(
      ApiPath,
      CodeReadProgress.StageStarted(GenerationStage.ReadingMembers, 1),
      CodeReadProgress.MemberReached(GenerationStage.ReadingMembers, "Service.Place", 1, 1));

    OpenSystem openSystem = OpenSystemWithApi();
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, progress);

    // Then
    GenerationProgressDto[] expected =
    {
      new GenerationProgressDto("Orders API", 1, 0, 1, GenerationStage.ReadingMembers, null, 0, 1),
      new GenerationProgressDto("Orders API", 1, 0, 1, GenerationStage.ReadingMembers, "Service.Place", 1, 1),
      new GenerationProgressDto("Orders API", 1, 1, 1, GenerationStage.Finished, null, 0, 0),
    };
    Assert.Equal(expected, progress.Reports);
  }

  [Fact]
  public async Task Run_ChainedBuildUnit_RaisesTheRunTotal()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(new[] { Type("T:Core.Store") }));
    adapter.ScriptProgress(ApiPath, CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0));
    adapter.ScriptProgress(CorePath, CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0));
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, progress);

    // Then
    GenerationProgressDto[] expected =
    {
      new GenerationProgressDto("Orders API", 1, 0, 1, GenerationStage.LoadingProject, null, 0, 0),
      new GenerationProgressDto("core", 2, 1, 2, GenerationStage.LoadingProject, null, 0, 0),
    };
    Assert.Equal(expected, progress.Reports.Where(report => report.Stage != GenerationStage.Finished));
  }

  [Fact]
  public async Task Run_ReferencedAlreadyGenerated_DoesNotReadIt()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    openSystem.System.SetBuildUnitCode(OrdersId, ItemId.Parse("core"), new BuildUnitCode(Now.AddDays(-1), null, Array.Empty<CodeNode>(), Array.Empty<Integration>()));
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath }, adapter.ReadPaths);
  }

  [Fact]
  public async Task Run_ReferencedMissing_UsesBuildUnitWithSameCodePath()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    openSystem.System.AddComponent(BillingId, "Billing", null);
    AddBuildUnit(openSystem, BillingId, "shared-core", "src/Orders.Core/Orders.Core.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Single(openSystem.System.Components[0].BuildUnits);
    Integration reference = Assert.Single(openSystem.System.Integrations);
    Assert.Equal(LinkEnd.ForBuildUnit(BillingId, ItemId.Parse("shared-core")), reference.Target);
  }

  [Fact]
  public async Task Run_ReferencedFolder_UsesBuildUnitOnAProjectFileWithTheSameProjectOf()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    openSystem.System.AddComponent(BillingId, "Billing", null);
    AddBuildUnit(openSystem, BillingId, "shared-ui", "web/ui/package.json");
    string uiFolder = FullPath("web/ui");
    string uiPackageFile = FullPath("web/ui/package.json");
    adapter.ScriptProject(uiPackageFile, uiFolder);
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { uiFolder }));
    adapter.Script(uiPackageFile, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Single(openSystem.System.Components[0].BuildUnits);
    Integration reference = Assert.Single(openSystem.System.Integrations);
    Assert.Equal(LinkEnd.ForBuildUnit(BillingId, ItemId.Parse("shared-ui")), reference.Target);
  }

  [Fact]
  public async Task Run_ReferencedFolder_MatchesABuildUnitPlannedThisRunWithTheSameProjectOf()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    string uiFolder = FullPath("web/ui");
    string uiPackageFile = FullPath("web/ui/package.json");
    adapter.ScriptProject(uiPackageFile, uiFolder);
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { uiFolder, CorePath }));
    adapter.Script(uiFolder, Result(Array.Empty<CodeNodeInfo>()));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { uiPackageFile }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    IEnumerable<string> codePaths = openSystem.System.Components[0].BuildUnits.Select(buildUnit => buildUnit.CodePath!.Value);
    Assert.Equal(new[] { "src/Orders.Api/Orders.Api.csproj", "src/Orders.Core/Orders.Core.csproj", "web/ui" }, codePaths.Order(StringComparer.Ordinal));
  }

  [Fact]
  public async Task Run_ReferencedFolderWithNoMatch_AddsABuildUnitNamedAfterTheFolder()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    string uiFolder = FullPath("web/ui");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { uiFolder }));
    adapter.Script(uiFolder, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    BuildUnit added = BuildUnitOf(openSystem, ItemId.Parse("ui"));
    Assert.Equal("ui", added.Name);
    Assert.Equal("web/ui", added.CodePath!.Value);
  }

  [Fact]
  public async Task Run_ReferencedMissing_AddsToUsersComponent()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(new[] { Type("T:Core.Store") }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    BuildUnit added = BuildUnitOf(openSystem, ItemId.Parse("orders-core"));
    Assert.Equal("Orders.Core", added.Name);
    Assert.Equal(OrdersId, added.ComponentId);
    Assert.Equal("src/Orders.Core/Orders.Core.csproj", added.CodePath!.Value);
    Assert.Equal(CSharpId, added.LanguageAdapterId);
    Assert.Single(added.Code!.Nodes);
  }

  [Fact]
  public async Task Run_ReferenceOutsideCodeLocation_BecomesExternalPackage()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    string outsidePath = Path.GetFullPath("/elsewhere/Tools/Tools.csproj");
    CodeTargetInfo target = new CodeTargetInfo(CodeKey.Parse("M:Tools.Helper.Run"), CodeNodeKind.Member, outsidePath, null);
    adapter.Script(ApiPath, Result(
      new[] { Type("T:Orders.Service"), Member("M:Orders.Service.Save", "T:Orders.Service") },
      links: new[] { new CodeLinkInfo(CodeLinkKind.Calls, CodeKey.Parse("M:Orders.Service.Save"), target) },
      projectReferences: new[] { outsidePath }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Single(openSystem.System.Components[0].BuildUnits);
    ExternalPackage package = Assert.Single(openSystem.System.ExternalPackages);
    Assert.Equal("Tools", package.Name);
    Integration call = Assert.Single(BuildUnitOf(openSystem, ApiId).Code!.Links);
    Assert.Equal(CodeOwner.ForPackage(package.Key), call.Target.CodeOwner);
    Assert.Empty(openSystem.System.Integrations);
  }

  [Fact]
  public async Task Run_ReferenceLoop_ReadsEachOnce()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { ApiPath }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }, adapter.ReadPaths);
  }

  [Fact]
  public async Task Run_ChainedBuildUnitFails_CarriesOn()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    string dataPath = FullPath("src/Orders.Data/Orders.Data.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath, dataPath }));
    adapter.Script(CorePath, CodeReadResult.WithProblem("Not restored."));
    adapter.Script(dataPath, Result(new[] { Type("T:Data.Table") }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal("Not restored.", BuildUnitOf(openSystem, ItemId.Parse("orders-core")).Code!.CodeProblem);
    Assert.Single(BuildUnitOf(openSystem, ItemId.Parse("orders-data")).Code!.Nodes);
  }

  [Fact]
  public async Task Run_ChainedBuildUnitFails_ProgressMovesOnToTheNext()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    string dataPath = FullPath("src/Orders.Data/Orders.Data.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath, dataPath }));
    adapter.Script(CorePath, CodeReadResult.WithProblem("Not restored."));
    adapter.Script(dataPath, Result(new[] { Type("T:Data.Table") }));
    adapter.ScriptProgress(dataPath, CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0));
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, progress);

    // Then
    GenerationProgressDto dataReport = Assert.Single(progress.Reports, report => report.Stage != GenerationStage.Finished);
    Assert.Equal(("Orders.Data", 3, 3, GenerationStage.LoadingProject), (dataReport.BuildUnitName, dataReport.BuildUnitNumber, dataReport.BuildUnitTotal, dataReport.Stage));
  }

  [Fact]
  public async Task Run_LinkTargets_PointAtOwningBuildUnitOrPackage()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    CodeKey save = CodeKey.Parse("M:Orders.Service.Save");
    CodeLinkInfo inProject = new CodeLinkInfo(CodeLinkKind.Calls, save, new CodeTargetInfo(CodeKey.Parse("M:Orders.Service.Load"), CodeNodeKind.Member, null, null));
    CodeLinkInfo inCore = new CodeLinkInfo(CodeLinkKind.Calls, save, new CodeTargetInfo(CodeKey.Parse("M:Core.Store.Write"), CodeNodeKind.Member, CorePath, null));
    CodeLinkInfo inPackage = new CodeLinkInfo(CodeLinkKind.Calls, save, new CodeTargetInfo(CodeKey.Parse("T:Json.Convert"), CodeNodeKind.Type, null, "json@1.0.0"));
    CodePackageInfo json = new CodePackageInfo("json@1.0.0", "Json", "1.0.0", false, new[] { Type("T:Json.Convert") });
    adapter.Script(ApiPath, new CodeReadResult(
      new[] { Type("T:Orders.Service"), Member("M:Orders.Service.Save", "T:Orders.Service"), Member("M:Orders.Service.Load", "T:Orders.Service") },
      new[] { inProject, inCore, inPackage },
      new[] { CorePath },
      new[] { json },
      null));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    IReadOnlyList<Integration> links = BuildUnitOf(openSystem, ApiId).Code!.Links;
    Assert.Equal(CodeOwner.ForBuildUnit(OrdersId, ApiId), links[0].Target.CodeOwner);
    Assert.Equal(CodeOwner.ForBuildUnit(OrdersId, ItemId.Parse("orders-core")), links[1].Target.CodeOwner);
    Assert.Equal(CodeOwner.ForPackage("json@1.0.0"), links[2].Target.CodeOwner);
    Assert.Equal(ItemKind.Type, links[2].Target.Kind);
    Assert.All(links, link => Assert.Equal(IntegrationCatalog.CallsId, link.PatternId));
    Assert.Single(openSystem.System.ExternalPackages);
  }

  [Fact]
  public async Task Run_SameLinkReadTwice_KeepsOneInTheOrderFirstRead()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    CodeKey save = CodeKey.Parse("M:Orders.Service.Save");
    CodeKey load = CodeKey.Parse("M:Orders.Service.Load");
    CodeKey check = CodeKey.Parse("M:Orders.Service.Check");
    CodeLinkInfo callsLoad = new CodeLinkInfo(CodeLinkKind.Calls, save, new CodeTargetInfo(load, CodeNodeKind.Member, null, null));
    CodeLinkInfo callsCheck = new CodeLinkInfo(CodeLinkKind.Calls, save, new CodeTargetInfo(check, CodeNodeKind.Member, null, null));
    adapter.Script(ApiPath, new CodeReadResult(
      new[] { Type("T:Orders.Service"), Member(save.Value, "T:Orders.Service"), Member(load.Value, "T:Orders.Service"), Member(check.Value, "T:Orders.Service") },
      new[] { callsLoad, callsCheck, callsLoad, callsCheck, callsLoad },
      Array.Empty<string>(),
      Array.Empty<CodePackageInfo>(),
      null));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    IReadOnlyList<Integration> links = BuildUnitOf(openSystem, ApiId).Code!.Links;
    Assert.Equal(new[] { load, check }, links.Select(link => link.Target.CodeKey));
  }

  [Fact]
  public async Task Run_ReadWithFlows_PutsEachFlowOnItsMemberNode()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    CodeKey save = CodeKey.Parse("M:Orders.Service.Save");
    CodeKey load = CodeKey.Parse("M:Orders.Service.Load");
    CodeStepInfo useLoad = new CodeStepInfo("0", FlowNodeKind.MemberUse, new CodeTargetInfo(load, CodeNodeKind.Member, null, null), null, null, 5, Array.Empty<CodeBranchInfo>());
    CodeStepInfo exit = new CodeStepInfo("1.0.0", FlowNodeKind.Exit, null, "return", null, 7, Array.Empty<CodeBranchInfo>());
    CodeStepInfo decision = new CodeStepInfo("1", FlowNodeKind.Decision, null, "ok", null, 6, new[] { new CodeBranchInfo("ok", new[] { exit }) });
    adapter.Script(ApiPath, new CodeReadResult(
      new[] { Type("T:Orders.Service"), Member(save.Value, "T:Orders.Service"), Member(load.Value, "T:Orders.Service") },
      Array.Empty<CodeLinkInfo>(),
      Array.Empty<string>(),
      Array.Empty<CodePackageInfo>(),
      null,
      new[] { new CodeFlowInfo(save, new[] { useLoad, decision }) }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    CodeOwner api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
    MethodFlow? flow = openSystem.System.FlowOf(api, save);
    Assert.NotNull(flow);
    Assert.Equal(LinkEnd.ForCode(ItemKind.Member, api, load), flow.Steps[0].Uses);
    Assert.Equal(5, flow.Steps[0].Line);
    Assert.Equal("ok", flow.Steps[1].Text);
    FlowStep inner = Assert.Single(Assert.Single(flow.Steps[1].Branches).Steps);
    Assert.Equal(FlowNodeKind.Exit, inner.Kind);
    Assert.Equal("1.0.0", inner.Key);
    Assert.Null(openSystem.System.FlowOf(api, load));
  }

  [Fact]
  public async Task Run_ReadBuildUnit_HasFlows()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    adapter.Script(ApiPath, new CodeReadResult(
      new[] { Type("T:Orders.Service") },
      Array.Empty<CodeLinkInfo>(),
      Array.Empty<string>(),
      Array.Empty<CodePackageInfo>(),
      null,
      Array.Empty<CodeFlowInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.True(BuildUnitOf(openSystem, ApiId).Code!.HasFlows);
  }

  [Fact]
  public async Task Run_InheritsAndImplements_UseTheirPatterns()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    CodeKey dog = CodeKey.Parse("T:Orders.Dog");
    CodeLinkInfo inherits = new CodeLinkInfo(CodeLinkKind.Inherits, dog, new CodeTargetInfo(CodeKey.Parse("T:Orders.Animal"), CodeNodeKind.Type, null, null));
    CodeLinkInfo implements = new CodeLinkInfo(CodeLinkKind.Implements, dog, new CodeTargetInfo(CodeKey.Parse("T:Orders.IPet"), CodeNodeKind.Type, null, null));
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Dog"), Type("T:Orders.Animal"), Type("T:Orders.IPet") }, links: new[] { inherits, implements }));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    IReadOnlyList<Integration> links = BuildUnitOf(openSystem, ApiId).Code!.Links;
    Assert.Equal(IntegrationCatalog.InheritsId, links[0].PatternId);
    Assert.Equal(IntegrationCatalog.BaseId, links[0].TargetPointId);
    Assert.Equal(IntegrationCatalog.ImplementsId, links[1].PatternId);
    Assert.Equal(IntegrationCatalog.InterfaceId, links[1].TargetPointId);
  }

  [Fact]
  public async Task Run_ProjectReferences_BecomeSourceReferenceLinks()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Integration reference = Assert.Single(openSystem.System.Integrations);
    Assert.True(reference.IsFromCode);
    Assert.Equal(LinkEnd.ForBuildUnit(OrdersId, ApiId), reference.Source);
    Assert.Equal(LinkEnd.ForBuildUnit(OrdersId, ItemId.Parse("orders-core")), reference.Target);
    Assert.Equal(IntegrationCatalog.SourceReferenceId, reference.SourcePointId);
  }

  [Fact]
  public async Task Run_MarksAddedAndChainedBuildUnitsNew_NotRequestedOnes()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "data", "src/Orders.Data/Orders.Data.csproj");
    string dataPath = FullPath("src/Orders.Data/Orders.Data.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath, dataPath }));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>()));
    adapter.Script(dataPath, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(
      new[] { new BuildUnitKey(OrdersId, ItemId.Parse("data")), new BuildUnitKey(OrdersId, ItemId.Parse("orders-core")) },
      openSystem.MarkedNew.OrderBy(key => key.Id.Value, StringComparer.Ordinal));
  }

  [Fact]
  public async Task Run_WhileRunning_IsGeneratingIsTrue()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Gate = new TaskCompletionSource();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    Task run = NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());
    bool isGeneratingDuring = openSystem.IsGenerating;
    adapter.Gate.SetResult();
    await run;

    // Then
    Assert.True(isGeneratingDuring);
    Assert.False(openSystem.IsGenerating);
  }

  [Fact]
  public async Task Run_SecondRunWhileRunning_Throws()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Gate = new TaskCompletionSource();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    OpenSystem openSystem = OpenSystemWithApi();
    CodeGeneration generation = NewGeneration(adapter);
    Task first = generation.Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // When
    DomainRuleException exception = await Assert.ThrowsAsync<DomainRuleException>(
      () => generation.Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>()));
    adapter.Gate.SetResult();
    await first;

    // Then
    Assert.Equal(OpenSystem.AlreadyGeneratingReason, exception.Message);
  }

  [Fact]
  public async Task RunAll_ReadsEveryBuildUnitWithAdapterAndPath()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    openSystem.System.AddBuildUnit(OrdersId, ItemId.Parse("docs"), "Docs", null, null, CSharpId);
    openSystem.System.AddBuildUnit(OrdersId, ItemId.Parse("scripts"), "Scripts", null, CodePath.Parse("scripts"), null);
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    adapter.Script(CorePath, Result(Array.Empty<CodeNodeInfo>()));

    // When
    await NewGeneration(adapter).RunAll(openSystem, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }.Order(), adapter.ReadPaths.Order());
    Assert.Null(BuildUnitOf(openSystem, ItemId.Parse("docs")).Code);
    Assert.Null(BuildUnitOf(openSystem, ItemId.Parse("scripts")).Code);
  }

  [Fact]
  public async Task RunAll_SetsLastRefreshedAt()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    await NewGeneration(adapter).RunAll(openSystem, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(Now, openSystem.System.LastRefreshedAt);
    GenerateCodeChange change = Assert.IsType<GenerateCodeChange>(Assert.Single(openSystem.PendingChanges));
    Assert.Contains(VizArchitect.Core.Storage.ItemRef.TheSystem, change.FilesToWrite);
  }

  [Fact]
  public async Task Run_DoesNotSetLastRefreshedAt()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    OpenSystem openSystem = OpenSystemWithApi();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Null(openSystem.System.LastRefreshedAt);
  }

  [Fact]
  public async Task Run_ReadsFinishOutOfOrder_GivesTheSameResultAsInOrder()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    AddBuildUnit(openSystem, OrdersId, "shipping", "src/Shipping/Shipping.csproj");
    string billingPath = FullPath("src/Billing/Billing.csproj");
    string shippingPath = FullPath("src/Shipping/Shipping.csproj");
    string apiShared = FullPath("src/Orders.Api/Shared/Shared.csproj");
    string billingShared = FullPath("src/Billing/Shared/Shared.csproj");
    string shippingShared = FullPath("src/Shipping/Shared/Shared.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    reads.AnswerAtOnce(apiShared, Result(Array.Empty<CodeNodeInfo>()));
    reads.AnswerAtOnce(billingShared, Result(Array.Empty<CodeNodeInfo>()));
    reads.AnswerAtOnce(shippingShared, Result(Array.Empty<CodeNodeInfo>()));
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")), new BuildUnitKey(OrdersId, ItemId.Parse("shipping")) };

    // When
    Task run = NewGeneration(reads).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(3);
    reads.Finish(shippingPath, Result(new[] { Type("T:Shipping.Box") }, projectReferences: new[] { shippingShared }));
    reads.Finish(billingPath, Result(new[] { Type("T:Billing.Bill") }, projectReferences: new[] { billingShared }));
    reads.Finish(ApiPath, Result(new[] { Type("T:Orders.Service") }, projectReferences: new[] { apiShared }));
    await run;

    // Then
    Assert.Equal("src/Orders.Api/Shared/Shared.csproj", BuildUnitOf(openSystem, ItemId.Parse("shared")).CodePath!.Value);
    Assert.Equal("src/Billing/Shared/Shared.csproj", BuildUnitOf(openSystem, ItemId.Parse("shared-2")).CodePath!.Value);
    Assert.Equal("src/Shipping/Shared/Shared.csproj", BuildUnitOf(openSystem, ItemId.Parse("shared-3")).CodePath!.Value);
    Assert.Equal("T:Billing.Bill", Assert.Single(BuildUnitOf(openSystem, ItemId.Parse("billing")).Code!.Nodes).Key.Value);
  }

  [Fact]
  public async Task Run_ThreeRequestedWithLimitTwo_ReadsTwoAtOnce()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    AddBuildUnit(openSystem, OrdersId, "shipping", "src/Shipping/Shipping.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")), new BuildUnitKey(OrdersId, ItemId.Parse("shipping")) };

    // When
    Task run = NewGeneration(reads, 2).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(2);
    await Task.Delay(NoMoreStartWait);
    int startedBeforeAnyEnded = reads.Started.Count;
    await FinishEachInTurn(reads, 3);
    await run;

    // Then
    Assert.Equal(2, startedBeforeAnyEnded);
    Assert.Equal(2, reads.MostAtOnce);
  }

  [Fact]
  public async Task Run_NoLimitGiven_UsesTheMachineSetting()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    List<BuildUnitKey> requested = new List<BuildUnitKey> { new BuildUnitKey(OrdersId, ApiId) };
    for (int number = 1; number <= 5; number++)
    {
      AddBuildUnit(openSystem, OrdersId, $"unit-{number}", $"src/Unit{number}/Unit{number}.csproj");
      requested.Add(new BuildUnitKey(OrdersId, ItemId.Parse($"unit-{number}")));
    }

    ControllableCodeReads reads = new ControllableCodeReads();

    // When
    Task run = NewGeneration(reads, 3).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await FinishEachInTurn(reads, 6);
    await run;

    // Then
    Assert.Equal(3, reads.MostAtOnce);
  }

  [Fact]
  public async Task Run_LimitGiven_OverridesTheMachineSetting()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    AddBuildUnit(openSystem, OrdersId, "shipping", "src/Shipping/Shipping.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")), new BuildUnitKey(OrdersId, ItemId.Parse("shipping")) };

    // When
    Task run = NewGeneration(reads, 5).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>(), 1);
    await FinishEachInTurn(reads, 3);
    await run;

    // Then
    Assert.Equal(1, reads.MostAtOnce);
    Assert.Equal(new[] { ApiPath, FullPath("src/Billing/Billing.csproj"), FullPath("src/Shipping/Shipping.csproj") }, reads.Started);
  }

  [Fact]
  public async Task Run_LimitBelowOne_ThrowsArgumentOutOfRange()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    ControllableCodeReads reads = new ControllableCodeReads();

    // When / Then
    await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
      () => NewGeneration(reads).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>(), 0));
    Assert.Empty(reads.Started);
    Assert.False(openSystem.IsGenerating);
  }

  [Fact]
  public async Task Run_BuildUnitWithNoCodePath_GetsItsProblemWithoutARead()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    openSystem.System.AddBuildUnit(OrdersId, ItemId.Parse("docs"), "Docs", null, null, CSharpId);
    ControllableCodeReads reads = new ControllableCodeReads();
    reads.AnswerAtOnce(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("docs")) };

    // When
    await NewGeneration(reads).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());

    // Then
    Assert.Equal(new[] { ApiPath }, reads.Started);
    Assert.Equal(CodeGeneration.NoCodePathProblem, BuildUnitOf(openSystem, ItemId.Parse("docs")).Code!.CodeProblem);
  }

  [Fact]
  public async Task Run_ProjectsFoundForANeverGeneratedBuildUnit_StartsItsReadBeforeTheFinderEnds()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();

    // When
    Task run = NewGeneration(reads).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(1);
    reads.Report(ApiPath, CodeReadProgress.ProjectsFound(new[] { CorePath }));
    await reads.WhenStarted(2);
    reads.Finish(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    reads.Finish(CorePath, Result(new[] { Type("T:Core.Store") }));
    await run;

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }, reads.Started);
    Assert.Single(BuildUnitOf(openSystem, ItemId.Parse("core")).Code!.Nodes);
  }

  [Fact]
  public async Task Run_ProjectsFoundForAnAlreadyGeneratedBuildUnit_DoesNotReadIt()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    openSystem.System.SetBuildUnitCode(OrdersId, ItemId.Parse("core"), new BuildUnitCode(Now.AddDays(-1), null, Array.Empty<CodeNode>(), Array.Empty<Integration>()));
    ControllableCodeReads reads = new ControllableCodeReads();
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    Task run = NewGeneration(reads).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, progress);
    await reads.WhenStarted(1);
    reads.Report(ApiPath, CodeReadProgress.ProjectsFound(new[] { CorePath }));
    reads.Finish(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    await run;

    // Then
    Assert.Equal(new[] { ApiPath }, reads.Started);
    Assert.All(progress.Reports, report => Assert.Equal(GenerationStage.Finished, report.Stage));
  }

  [Fact]
  public async Task Run_ProjectsFoundForAProjectWithNoBuildUnit_ReadsItOnceAndPlansItAsToday()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    ControllableCodeReads reads = new ControllableCodeReads();

    // When
    Task run = NewGeneration(reads).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(1);
    reads.Report(ApiPath, CodeReadProgress.ProjectsFound(new[] { CorePath }));
    await reads.WhenStarted(2);
    reads.Finish(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    reads.Finish(CorePath, Result(new[] { Type("T:Core.Store") }));
    await run;

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }, reads.Started);
    BuildUnit added = BuildUnitOf(openSystem, ItemId.Parse("orders-core"));
    Assert.Equal("Orders.Core", added.Name);
    Assert.Equal(OrdersId, added.ComponentId);
    Assert.Single(added.Code!.Nodes);
  }

  [Fact]
  public async Task Run_ReferenceLoopWithProjectsFound_ReadsEachOnceAndFinishes()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "core", "src/Orders.Core/Orders.Core.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();

    // When
    Task run = NewGeneration(reads, 1).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(1);
    reads.Report(ApiPath, CodeReadProgress.ProjectsFound(new[] { CorePath }));
    reads.Finish(ApiPath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { CorePath }));
    await reads.WhenStarted(2);
    reads.Report(CorePath, CodeReadProgress.ProjectsFound(new[] { ApiPath }));
    reads.Finish(CorePath, Result(Array.Empty<CodeNodeInfo>(), projectReferences: new[] { ApiPath }));
    await run.WaitAsync(TimeSpan.FromSeconds(5));

    // Then
    Assert.Equal(new[] { ApiPath, CorePath }, reads.Started);
  }

  [Fact]
  public async Task Run_OneOfSeveralReadsHasAProblem_TheOthersAreKept()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    AddBuildUnit(openSystem, OrdersId, "shipping", "src/Shipping/Shipping.csproj");
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Service") }));
    adapter.Script(FullPath("src/Billing/Billing.csproj"), CodeReadResult.WithProblem("Billing is broken."));
    adapter.Script(FullPath("src/Shipping/Shipping.csproj"), Result(new[] { Type("T:Shipping.Box") }));
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")), new BuildUnitKey(OrdersId, ItemId.Parse("shipping")) };

    // When
    await NewGeneration(adapter).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>(), 3);

    // Then
    Assert.Single(BuildUnitOf(openSystem, ApiId).Code!.Nodes);
    Assert.Equal("Billing is broken.", BuildUnitOf(openSystem, ItemId.Parse("billing")).Code!.CodeProblem);
    Assert.Single(BuildUnitOf(openSystem, ItemId.Parse("shipping")).Code!.Nodes);
  }

  [Fact]
  public async Task Run_ThrowsWhileReadsAreGoing_CancelsThemAndKeepsNothing()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    string billingPath = FullPath("src/Billing/Billing.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")) };

    // When
    Task run = NewGeneration(reads).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(2);
    reads.Fail(ApiPath, new InvalidOperationException("Something went wrong."));
    await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(TimeSpan.FromSeconds(5)));

    // Then
    Assert.True(reads.TokenOf(billingPath).IsCancellationRequested);
    Assert.Empty(openSystem.PendingChanges);
    Assert.False(openSystem.IsGenerating);
  }

  [Fact]
  public async Task Run_Fails_WaitsForCancelledReadsToStopBeforeThrowing()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    string billingPath = FullPath("src/Billing/Billing.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    reads.HoldThroughCancel(billingPath);
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")) };

    // When
    Task run = NewGeneration(reads).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(2);
    reads.Fail(ApiPath, new InvalidOperationException("Something went wrong."));
    await Task.Delay(NoMoreStartWait);
    bool hasEndedBeforeBillingStopped = run.IsCompleted;
    reads.Finish(billingPath, Result(Array.Empty<CodeNodeInfo>()));
    await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(TimeSpan.FromSeconds(5)));

    // Then
    Assert.False(hasEndedBeforeBillingStopped);
  }

  [Fact]
  public async Task GenerateCode_WhileAParallelRunIsReading_IsRefused()
  {
    // Given
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    ControllableCodeReads reads = new ControllableCodeReads();
    CodeGeneration generation = NewGeneration(reads);
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")) };
    Task first = generation.Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(2);

    // When
    DomainRuleException exception = await Assert.ThrowsAsync<DomainRuleException>(
      () => generation.Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>()));
    await FinishEachInTurn(reads, 2);
    await first;

    // Then
    Assert.Equal(OpenSystem.AlreadyGeneratingReason, exception.Message);
  }

  [Fact]
  public async Task GenerateCode_WhileReadsAreGoing_HoldsTheEditLock()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    string folderPath = "/systems/shop";
    OpenSystem withApi = OpenSystemWithApi();
    withApi.System.AddBuildUnit(OrdersId, ItemId.Parse("billing"), "billing", null, CodePath.Parse("src/Billing/Billing.csproj"), CSharpId);
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    MachineCodeLocation machine = new MachineCodeLocation(CodeLocation, null);
    OpenSystem openSystem = new OpenSystem(withApi.System, folderPath, ports, Editor.Desktop(), machine);
    ControllableCodeReads reads = new ControllableCodeReads();
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")) };

    // When
    Task run = NewGeneration(reads).Run(openSystem, requested, new RecordingProgress<GenerationProgressDto>());
    await reads.WhenStarted(2);
    EditLockRecord? whileReading = lockStore.RecordIn(folderPath);
    await FinishEachInTurn(reads, 2);
    await run;

    // Then
    Assert.NotNull(whileReading);
    Assert.Equal(EditLockRecord.DesktopHolder, whileReading!.Holder);
  }

  [Fact]
  public async Task Run_EachReport_NamesItsBuildUnitAndTheRunsDoneCount()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    AddBuildUnit(openSystem, OrdersId, "billing", "src/Billing/Billing.csproj");
    string billingPath = FullPath("src/Billing/Billing.csproj");
    adapter.Script(ApiPath, Result(Array.Empty<CodeNodeInfo>()));
    adapter.Script(billingPath, Result(Array.Empty<CodeNodeInfo>()));
    adapter.ScriptProgress(ApiPath, CodeReadProgress.StageStarted(GenerationStage.ReadingMembers, 0));
    adapter.ScriptProgress(billingPath, CodeReadProgress.StageStarted(GenerationStage.ReadingMembers, 0));
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();
    BuildUnitKey[] requested = { new BuildUnitKey(OrdersId, ApiId), new BuildUnitKey(OrdersId, ItemId.Parse("billing")) };

    // When
    await NewGeneration(adapter).Run(openSystem, requested, progress);

    // Then
    IReadOnlyList<GenerationProgressDto> reports = progress.Reports;
    GenerationStage[] eachOwnStages = { GenerationStage.ReadingMembers, GenerationStage.Finished };
    Assert.Equal(eachOwnStages, reports.Where(report => report.BuildUnitName == "Orders API").Select(report => report.Stage));
    Assert.Equal(eachOwnStages, reports.Where(report => report.BuildUnitName == "billing").Select(report => report.Stage));
    Assert.All(reports, report => Assert.Equal(2, report.BuildUnitTotal));
    Assert.Equal(2, reports.Select(report => report.BuildUnitNumber).Distinct().Count());
    Assert.Equal(2, reports.Max(report => report.BuildUnitsDone));
  }

  [Fact]
  public async Task Run_AReadEnds_ReportsFinishedForThatBuildUnit()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, CodeReadResult.WithProblem("Not restored."));
    OpenSystem openSystem = OpenSystemWithApi();
    RecordingProgress<GenerationProgressDto> progress = new RecordingProgress<GenerationProgressDto>();

    // When
    await NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, progress);

    // Then
    GenerationProgressDto expected = new GenerationProgressDto("Orders API", 1, 1, 1, GenerationStage.Finished, null, 0, 0);
    Assert.Equal(expected, Assert.Single(progress.Reports));
  }

  [Fact]
  public async Task Run_ReportsFromParallelReads_ComeOneAtATime()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    OpenSystem openSystem = OpenSystemWithApi();
    List<BuildUnitKey> requested = new List<BuildUnitKey> { new BuildUnitKey(OrdersId, ApiId) };
    List<string> paths = new List<string> { ApiPath };
    for (int number = 1; number <= 2; number++)
    {
      AddBuildUnit(openSystem, OrdersId, $"unit-{number}", $"src/Unit{number}/Unit{number}.csproj");
      requested.Add(new BuildUnitKey(OrdersId, ItemId.Parse($"unit-{number}")));
      paths.Add(FullPath($"src/Unit{number}/Unit{number}.csproj"));
    }

    CodeReadProgress[] manyMembers = Enumerable.Range(1, 30)
      .Select(member => CodeReadProgress.MemberReached(GenerationStage.ReadingMembers, $"Type.Member{member}", member, 30))
      .ToArray();
    foreach (string path in paths)
    {
      adapter.Script(path, Result(Array.Empty<CodeNodeInfo>()));
      adapter.ScriptProgress(path, manyMembers);
    }

    OverlapCheckingProgress progress = new OverlapCheckingProgress();

    // When
    await NewGeneration(adapter).Run(openSystem, requested, progress, 3);

    // Then
    Assert.False(progress.HasOverlapped);
  }

  private static CodeGeneration NewGeneration(ICodeReads reads, int buildUnitsAtOnce = JsonGenerationSettings.DefaultBuildUnitsAtOnce)
  {
    ICodeAdapter[] adapters = new ICodeAdapter[] { new FakeCodeAdapter() };
    FixedGenerationSettings settings = new FixedGenerationSettings(buildUnitsAtOnce);
    return new CodeGeneration(adapters, reads, settings, () => Now);
  }

  // Finishes each read, with nothing in it, in the order they start, waiting for each to start.
  private static async Task FinishEachInTurn(ControllableCodeReads reads, int count)
  {
    for (int finished = 0; finished < count; finished++)
    {
      await reads.WhenStarted(finished + 1);
      reads.Finish(reads.Started[finished], Result(Array.Empty<CodeNodeInfo>()));
    }
  }

  private static CodeGeneration NewGeneration(FakeCodeAdapter adapter)
  {
    ICodeAdapter[] adapters = new ICodeAdapter[] { adapter };
    TaskCodeReads reads = new TaskCodeReads(adapters);
    return new CodeGeneration(adapters, reads, new FixedGenerationSettings(), () => Now);
  }

  [Fact]
  public async Task GenerateCode_WhenAnotherAppHoldsTheLock_ThrowsBeforeReadingAnyCode()
  {
    // Given
    FakeCodeAdapter adapter = new FakeCodeAdapter();
    adapter.Script(ApiPath, Result(new[] { Type("T:Orders.Service") }));
    FakeEditLockStore lockStore = new FakeEditLockStore();
    FakeClock clock = FakeClock.AtTen();
    string folderPath = "/systems/shop";
    lockStore.Put(folderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", clock.Now, clock.Now));
    OpenSystem withApi = OpenSystemWithApi();
    OpenSystemPorts ports = CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, clock);
    MachineCodeLocation machine = new MachineCodeLocation(CodeLocation, null);
    OpenSystem openSystem = new OpenSystem(withApi.System, folderPath, ports, Editor.Desktop(), machine);

    // When / Then
    await Assert.ThrowsAsync<EditLockedException>(() => NewGeneration(adapter).Run(openSystem, new[] { new BuildUnitKey(OrdersId, ApiId) }, new RecordingProgress<GenerationProgressDto>()));
    Assert.Empty(adapter.ReadPaths);
    Assert.False(openSystem.IsGenerating);
  }

  private static OpenSystem OpenSystemWithApi(
    string? codePath = "src/Orders.Api/Orders.Api.csproj",
    string? languageAdapterId = "csharp",
    string? codeLocation = "set")
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    CodePath? path = codePath is null ? null : CodePath.Parse(codePath);
    ItemId? adapterId = languageAdapterId is null ? null : ItemId.Parse(languageAdapterId);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, path, adapterId);
    MachineCodeLocation? machine = codeLocation is null ? null : new MachineCodeLocation(CodeLocation, null);
    OpenSystem openSystem = new OpenSystem(system, null, CorePorts.With(new FakeSystemFolderStore(), new FakeCodeLocationSettings()), Editor.Desktop(), machine);
    return openSystem;
  }

  private static void AddBuildUnit(OpenSystem openSystem, ItemId componentId, string id, string codePath)
  {
    openSystem.System.AddBuildUnit(componentId, ItemId.Parse(id), id, null, CodePath.Parse(codePath), CSharpId);
  }

  private static BuildUnit BuildUnitOf(OpenSystem openSystem, ItemId id)
  {
    return openSystem.System.Components.SelectMany(component => component.BuildUnits).Single(buildUnit => buildUnit.Id == id);
  }

  private static string FullPath(string codePath)
  {
    return Path.GetFullPath(Path.Combine(CodeLocation, codePath));
  }

  private static CodeNodeInfo Type(string key)
  {
    return new CodeNodeInfo(CodeKey.Parse(key), CodeNodeKind.Type, "«class»", key, null, null);
  }

  private static CodeNodeInfo Member(string key, string typeKey)
  {
    CodeKey type = CodeKey.Parse(typeKey);
    return new CodeNodeInfo(CodeKey.Parse(key), CodeNodeKind.Member, "«method»", key, type, type);
  }

  private static CodeNode Node(CodeNodeInfo info)
  {
    return new CodeNode(info.Key, info.Kind, info.KindLabel, info.Name, info.NamespaceParent, info.FolderParent);
  }

  private static CodeReadResult Result(
    IReadOnlyList<CodeNodeInfo> nodes,
    IReadOnlyList<CodeLinkInfo>? links = null,
    IReadOnlyList<string>? projectReferences = null)
  {
    return new CodeReadResult(
      nodes,
      links ?? Array.Empty<CodeLinkInfo>(),
      projectReferences ?? Array.Empty<string>(),
      Array.Empty<CodePackageInfo>(),
      null);
  }
}

/// <summary>
/// Notes whether a report ever came in while another was still being handled, holding each one
/// briefly so overlapping reports would meet.
/// </summary>
internal sealed class OverlapCheckingProgress : IProgress<GenerationProgressDto>
{
  private int handling;

  /// <summary>Whether two reports were ever handled at the same time.</summary>
  public bool HasOverlapped { get; private set; }

  /// <inheritdoc />
  public void Report(GenerationProgressDto value)
  {
    if (Interlocked.Increment(ref handling) > 1)
    {
      HasOverlapped = true;
    }

    Thread.Sleep(1);
    Interlocked.Decrement(ref handling);
  }
}
