using System.Diagnostics;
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
}
