using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using VizArchitect.CodePort.Net;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long Core takes for the map's slowest actions on a system the size of MiRead, with a plan
/// open. The targets are for a Release build, so run these with
/// <c>-c Release -- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Performance")]
public class MapActionTimingTests
{
  private const int GroupCount = 20;
  private const int RemovedBuildUnitCount = 20;
  private const int RegionCount = 200;

  private static readonly TimeSpan CallTargetsTarget = TimeSpan.FromMilliseconds(500);
  private static readonly TimeSpan MapActionTarget = TimeSpan.FromMilliseconds(1000);
  private static readonly TimeSpan FirstFlowReadTarget = TimeSpan.FromMilliseconds(250);

  [Fact(Explicit = true)]
  public async Task CallTargets_FromAMethodUnderAPlan_TakeHalfASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    LinkEndRef source = MiReadCopy.SisServiceConstructor;
    miRead.System.LinkTargetsFor(source, MiReadCopy.ReferencePointId);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    LinkTargetsDto targets = miRead.System.LinkTargetsFor(source, MiReadCopy.ReferencePointId);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(targets.CodeTargets!);
    Assert.True(stopwatch.Elapsed <= CallTargetsTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {CallTargetsTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task ComponentCodeMap_ForTheCoreComponent_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.Boxes);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task MethodFlowFor_AFlowOfUpTo200Nodes_TakesOneSecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenRefreshed();
    MethodFlowRequest request = new MethodFlowRequest(MiReadCopy.CorrectGoals, Array.Empty<string>(), Array.Empty<string>(), true, false);
    miRead.System.MethodFlowFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    MethodFlowDto flow = miRead.System.MethodFlowFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(flow.Root.Branches);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task MethodFlowFor_FirstRead_OfABigFlow_TakesAQuarterSecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenRefreshed();
    MethodFlowRequest request = new MethodFlowRequest(MiReadCopy.CorrectGoals, Array.Empty<string>(), Array.Empty<string>(), false, false);
    miRead.System.MethodFlowFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    MethodFlowDto flow = miRead.System.MethodFlowFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(flow.Root.Branches);
    Assert.True(stopwatch.Elapsed <= FirstFlowReadTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {FirstFlowReadTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task FlowEditUnderPlan_ThenMethodFlowFor_TakesOneSecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenRefreshed();
    MethodFlowRequest request = new MethodFlowRequest(MiReadCopy.CorrectGoals, Array.Empty<string>(), Array.Empty<string>(), true, false);
    miRead.System.StartPlan(ItemId.Parse("tidy-goals"), "Tidy goals", null, Array.Empty<string>());
    FlowStepRef first = miRead.System.MethodFlowFor(request).Root.Branches[0].Nodes[0].Step!.Value;
    FlowStepDraft draft = new FlowStepDraft(MiReadCopy.CorrectGoals, FlowNodeKind.Exit, null, "return", null, new FlowPlace(null, 0, first.Key));

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    miRead.System.AddFlowStep(draft);
    MethodFlowDto flow = miRead.System.MethodFlowFor(request);
    stopwatch.Stop();

    // Then
    Assert.Contains(flow.Root.Branches[0].Nodes, node => node.PlanStatus?.Statuses.Contains(PlanStatus.New) == true);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task PlanChange_ThenTheShownComponentsCodeMap_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    miRead.System.AddComponent(ItemId.Parse("payments"), "Payments", null);
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.Boxes);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task ComponentCodeMap_UnderAPlanRemovingATypeAndReSigningAMember_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);
    Dictionary<string, string> parameters = new Dictionary<string, string> { [CSharpPlanningHelp.ParametersField] = "int year" };
    miRead.System.CodeMapFor(request);
    miRead.System.RemoveCodeNode(MiReadCopy.SisService);
    miRead.System.EditCodeNode(MiReadCopy.CorrectGoals, CSharpKindLabels.Method, "CorrectGoals", null, parameters);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.Boxes);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task ComponentCodeMap_UnderAPlanWithDiffMarks_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    miRead.System.AddComponent(ItemId.Parse("payments"), "Payments", null);
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);
    CodeMapRequest diffsOnlyRequest = request with { DiffsOnly = true };
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    miRead.System.CodeMapFor(diffsOnlyRequest);
    stopwatch.Stop();

    // Then
    Assert.Contains(map.Boxes, box => box.DiffMarks.Outside);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task MethodFlowFor_UnderAPlanWithDiffMarks_TakesOneSecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.OpenRefreshed();
    MethodFlowRequest request = new MethodFlowRequest(MiReadCopy.CorrectGoals, Array.Empty<string>(), Array.Empty<string>(), true, false);
    MethodFlowRequest diffsOnlyRequest = request with { DiffsOnly = true };
    FlowStepRef first = miRead.System.MethodFlowFor(request).Root.Branches[0].Nodes[0].Step!.Value;
    FlowStepDraft draft = new FlowStepDraft(MiReadCopy.CorrectGoals, FlowNodeKind.Exit, null, "return", null, new FlowPlace(null, 0, first.Key));
    miRead.System.AddFlowStep(draft);
    miRead.System.MethodFlowFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    MethodFlowDto flow = miRead.System.MethodFlowFor(request);
    miRead.System.MethodFlowFor(diffsOnlyRequest);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(flow.Root.Branches);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task CodeMapFor_WithTwentyPackageGroups_StaysUnderTheTarget()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    GroupPackages(miRead.System, GroupCount);
    CodeScopeRef busyBuildUnit = CodeScopeRef.ForBox(CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(MiReadCopy.CoreComponentId, MiReadCopy.SisAdaptersBuildUnitId)));
    CodeMapRequest componentRequest = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);
    CodeMapRequest buildUnitRequest = new CodeMapRequest(busyBuildUnit, Array.Empty<CodeBoxRef>(), false);
    miRead.System.CodeMapFor(componentRequest);

    // When
    Stopwatch componentWatch = Stopwatch.StartNew();
    CodeMapDto componentMap = miRead.System.CodeMapFor(componentRequest);
    componentWatch.Stop();
    Stopwatch buildUnitWatch = Stopwatch.StartNew();
    CodeMapDto buildUnitMap = miRead.System.CodeMapFor(buildUnitRequest);
    buildUnitWatch.Stop();

    // Then
    Assert.Contains(componentMap.Boxes, box => box.Ref.Owner.PackageGroupId is not null);
    Assert.NotEmpty(buildUnitMap.Boxes);
    Assert.True(componentWatch.Elapsed <= MapActionTarget, $"The component level took {componentWatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
    Assert.True(buildUnitWatch.Elapsed <= MapActionTarget, $"The build unit level took {buildUnitWatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task RemoveItems_TwentyBuildUnits_StaysUnderTheTarget()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    AddBuildUnitsUpTo(miRead.System, RemovedBuildUnitCount);
    List<PlanItemRef> buildUnits = miRead.System.Current.Components
      .SelectMany(component => component.BuildUnits.Select(buildUnit => PlanItemRef.ForBuildUnit(component.Id, buildUnit.Id)))
      .Take(RemovedBuildUnitCount)
      .ToList();
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false);
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    miRead.System.RemoveItems(buildUnits);
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.Equal(RemovedBuildUnitCount, buildUnits.Count);
    Assert.NotNull(map);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task CodeMap_WithManyRegions_StaysWithinTheMapTarget()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open(WriteRegionsHoldingEveryPackage);
    CodeMapRequest request = new CodeMapRequest(
      CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId),
      Array.Empty<CodeBoxRef>(),
      true,
      ShowsRegions: true);
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.Equal(RegionCount, miRead.System.Current.Regions.Count);
    CodeBoxDto outermost = Assert.Single(map.Boxes, box => box.Region is not null);
    Assert.DoesNotContain(map.Boxes, box => box.Ref.Owner.PackageKey is not null);
    Assert.NotEmpty(outermost.Children);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task CodeMapFor_OpeningEveryDiffOnTheCoreComponent_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    PlanChangesInCoreBuildUnits(miRead.System);
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(Array.Empty<CodeBoxRef>());
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.OpenedDiffs!);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task CodeMapFor_OpeningDiffsFromABuildUnitOfTheCoreComponent_TakesASecondAtMost()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    PlanChangesInCoreBuildUnits(miRead.System);
    CodeBoxRef sisAdapters = CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(MiReadCopy.CoreComponentId, MiReadCopy.SisAdaptersBuildUnitId));
    DiffOpeningRequest openDiffs = new DiffOpeningRequest(new[] { sisAdapters });
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForComponent(MiReadCopy.CoreComponentId), Array.Empty<CodeBoxRef>(), false, OpenDiffs: openDiffs);
    miRead.System.CodeMapFor(request);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    CodeMapDto map = miRead.System.CodeMapFor(request);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(map.OpenedDiffs!);
    Assert.True(stopwatch.Elapsed <= MapActionTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {MapActionTarget.TotalMilliseconds} ms.");
  }

  // Plans a change to a type in the SIS adapters build unit and to a member in the business one, so
  // the diff reaches down through several layers of each.
  private static void PlanChangesInCoreBuildUnits(IOpenSystem system)
  {
    Describe(system, MiReadCopy.SisService, "«class»");
    Describe(system, MiReadCopy.CorrectGoals, "«method»");
  }

  // Gives a code item a description under the open plan, keeping its name.
  private static void Describe(IOpenSystem system, CodeBoxRef item, string kindLabel)
  {
    CodeMapRequest request = new CodeMapRequest(CodeScopeRef.ForBox(item), Array.Empty<CodeBoxRef>(), false);
    string name = system.CodeMapFor(request).Path[^1].Name;
    system.EditCodeNode(item, kindLabel, name, "Changed by the plan", new Dictionary<string, string>());
  }

  // Plans new build units in the core component until the system has this many.
  private static void AddBuildUnitsUpTo(IOpenSystem system, int count)
  {
    int existing = system.Current.Components.Sum(component => component.BuildUnits.Count);
    for (int index = existing; index < count; index++)
    {
      system.AddBuildUnit(MiReadCopy.CoreComponentId, ItemId.Parse($"added-{index + 1}"), $"Added {index + 1}", null, null, null);
    }
  }

  // Deals the system's packages out into this many groups, in turn.
  private static void GroupPackages(IOpenSystem system, int groupCount)
  {
    List<string> names = system.Current.ExternalPackages.Select(package => package.Name).Distinct().ToList();
    for (int index = 0; index < groupCount; index++)
    {
      List<string> members = names.Where((name, position) => position % groupCount == index).ToList();
      if (members.Count == 0)
      {
        continue;
      }

      ItemId id = ItemId.Parse($"group-{index + 1}");
      system.AddPackageGroup(id, $"Group {index + 1}", null, members, null);
    }
  }

  // One region around all the others, which share out every external package between them.
  private static void WriteRegionsHoldingEveryPackage(string folderPath)
  {
    List<string> packages = Directory.GetFiles(Path.Combine(folderPath, "external-packages"))
      .Select(path => JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("name").GetString()!)
      .Distinct(StringComparer.OrdinalIgnoreCase)
      .ToList();

    string regionsPath = Path.Combine(folderPath, "regions");
    Directory.CreateDirectory(regionsPath);
    for (int index = 0; index < RegionCount; index++)
    {
      string? parent = index == 0 ? null : "region-0";
      IEnumerable<JsonNode?> nodes = packages
        .Where((name, position) => index > 0 && position % (RegionCount - 1) == index - 1)
        .Select(name => new JsonObject { ["kind"] = "package", ["package"] = name });
      JsonObject region = new JsonObject
      {
        ["id"] = $"region-{index}",
        ["name"] = $"Region {index}",
        ["shape"] = "circle",
        ["hollow"] = false,
        ["color"] = "#A8DDB5",
        ["parent"] = parent,
        ["nodes"] = new JsonArray(nodes.ToArray()),
      };
      File.WriteAllText(Path.Combine(regionsPath, $"region-{index}.json"), region.ToJsonString());
    }
  }
}
