using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class CSharpFlowTests
{
  private const string FlowsProject = "Flows/Flows.csproj";
  private const string Has = "M:Flows.Stock.Has(System.String)";
  private const string Reserve = "M:Flows.Stock.Reserve(System.String)";
  private const string Count = "M:Flows.Stock.Count(System.String)";
  private const string Label = "P:Flows.Stock.Label";
  private const string Send = "M:Flows.INotifier.Send(System.String)";

  private readonly SampleProjectsFixture samples;

  public CSharpFlowTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public async Task Read_MethodWithUses_GivesMemberUsesInWrittenOrder()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeFlowInfo flow = FlowOf(result, "M:Flows.Orders.Place(System.String)");
    Assert.All(flow.Steps, step => Assert.Equal(FlowNodeKind.MemberUse, step.Kind));
    Assert.Equal(new[] { Has, Reserve, Has }, flow.Steps.Select(step => step.Target!.Key.Value));
    Assert.Equal(3, flow.Steps.Select(step => step.Key).Distinct().Count());
  }

  [Fact]
  public async Task Read_IfElseIfElse_GivesOneDecisionWithABranchPerCondition()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo decision = Assert.Single(FlowOf(result, "M:Flows.Orders.Grade(System.Int32)").Steps);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    Assert.Equal("size > 10", decision.Text);
    Assert.Equal(new[] { "size > 10", "size > 5", "else" }, decision.Branches.Select(branch => branch.Label));
    Assert.Equal(new[] { Reserve, Has, Count }, decision.Branches.Select(branch => TargetOf(Assert.Single(branch.Steps))));
  }

  [Fact]
  public async Task Read_SwitchTernaryNullConditionalAndCoalesce_GiveDecisions()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo choose = OnlyDecisionOf(result, "M:Flows.Orders.Choose(System.Int32)");
    Assert.Equal("size", choose.Text);
    Assert.Equal(new[] { "case 1", "default" }, choose.Branches.Select(branch => branch.Label));
    Assert.Equal(new[] { Reserve, Has }, choose.Branches.Select(branch => TargetOf(Assert.Single(branch.Steps))));

    CodeStepInfo size = OnlyDecisionOf(result, "M:Flows.Orders.Size(System.Int32)");
    Assert.Equal(new[] { "case 1", "default" }, size.Branches.Select(branch => branch.Label));
    Assert.Equal(Count, TargetOf(Assert.Single(size.Branches[0].Steps)));

    CodeStepInfo pick = OnlyDecisionOf(result, "M:Flows.Orders.Pick(System.Boolean)");
    Assert.Equal("urgent", pick.Text);
    Assert.Equal(new[] { "urgent", "else" }, pick.Branches.Select(branch => branch.Label));

    CodeStepInfo safe = OnlyDecisionOf(result, "M:Flows.Orders.Safe(Flows.Stock)");
    Assert.Equal("other != null", safe.Text);
    Assert.Equal(Count, TargetOf(Assert.Single(Assert.Single(safe.Branches).Steps)));

    CodeStepInfo fallback = OnlyDecisionOf(result, "M:Flows.Orders.Fallback(System.String)");
    Assert.Equal("name == null", fallback.Text);
    Assert.Equal(Label, TargetOf(Assert.Single(Assert.Single(fallback.Branches).Steps)));
  }

  [Fact]
  public async Task Read_AndAlso_IsNotADecision()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo use = Assert.Single(FlowOf(result, "M:Flows.Orders.Both(System.Boolean)").Steps);
    Assert.Equal(FlowNodeKind.MemberUse, use.Kind);
    Assert.Equal(Has, TargetOf(use));
  }

  [Fact]
  public async Task Read_Loops_GiveLoopHoldingItsBody()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeStepInfo> loops = FlowOf(result, "M:Flows.Orders.Repeat(System.Collections.Generic.List{System.String})").Steps;
    Assert.All(loops, loop => Assert.Equal(FlowNodeKind.Loop, loop.Kind));
    Assert.Equal(
      new[] { "index < 3", "string sku in skus", "stock.Has(\"while\")", "stock.Has(\"do\")" },
      loops.Select(loop => loop.Text));
    Assert.Equal(new[] { Has, Reserve }, Assert.Single(loops[2].Branches).Steps.Select(TargetOf));
    Assert.Equal(new[] { Reserve, Has }, Assert.Single(loops[3].Branches).Steps.Select(TargetOf));
  }

  [Fact]
  public async Task Read_TryCatchFinally_GivesTryBlockWithNormalCatchAndFinallyBranches()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo tryBlock = Assert.Single(FlowOf(result, "M:Flows.Orders.Guard").Steps);
    Assert.Equal(FlowNodeKind.TryBlock, tryBlock.Kind);
    Assert.Equal(
      new[] { "try", "catch (IOException)", "catch (Exception error)", "finally" },
      tryBlock.Branches.Select(branch => branch.Label));
    Assert.Equal(Reserve, TargetOf(Assert.Single(tryBlock.Branches[0].Steps)));
    Assert.Equal(Send, TargetOf(tryBlock.Branches[2].Steps[0]));
    Assert.Equal(Count, TargetOf(Assert.Single(tryBlock.Branches[3].Steps)));
  }

  [Fact]
  public async Task Read_ReturnThrowBreak_GiveExits()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeStepInfo> steps = FlowOf(result, "M:Flows.Orders.Leave(System.Collections.Generic.List{System.String})").Steps;
    Assert.Equal(new[] { "break", "throw", "return" }, AllStepsOf(steps).Where(step => step.Kind == FlowNodeKind.Exit).Select(step => step.Text));
    Assert.Equal(Count, TargetOf(steps[^2]));
    Assert.Equal(FlowNodeKind.Exit, steps[^1].Kind);
  }

  [Fact]
  public async Task Read_CallToPrivateHelper_PutsHelperStepsInLine()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeStepInfo> steps = FlowOf(result, "M:Flows.Orders.Run").Steps;
    Assert.Equal(
      new[] { FlowNodeKind.MemberUse, FlowNodeKind.MemberUse, FlowNodeKind.Decision, FlowNodeKind.MemberUse },
      steps.Select(step => step.Kind));
    Assert.Equal(new[] { Reserve, Has, null, Count }, steps.Select(TargetOf));
  }

  [Fact]
  public async Task Read_RecursivePrivateHelper_StopsAfterOneVisitPerPath()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo decision = Assert.Single(FlowOf(result, "M:Flows.Orders.Run").Steps, step => step.Kind == FlowNodeKind.Decision);
    Assert.Equal("depth > 0", decision.Text);
    Assert.Empty(Assert.Single(decision.Branches).Steps);
  }

  [Fact]
  public async Task Read_LambdaLocalFunctionAndQuery_GiveInnerFunctionsNamedAfterTheirMethod()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeStepInfo> steps = FlowOf(result, "M:Flows.Orders.Shape(System.Collections.Generic.List{System.String})").Steps;
    Assert.Equal(
      new[] { FlowNodeKind.MemberUse, FlowNodeKind.InnerFunction, FlowNodeKind.InnerFunction, FlowNodeKind.Exit },
      steps.Select(step => step.Kind));
    Assert.StartsWith("M:System.Linq.Enumerable.Where", TargetOf(steps[0]));

    CodeStepInfo lambda = Assert.Single(Assert.Single(steps[0].Branches).Steps);
    Assert.Equal(FlowNodeKind.InnerFunction, lambda.Kind);
    Assert.Equal("Shape › lambda 1", lambda.Name);
    Assert.Equal(Has, TargetOf(Assert.Single(Assert.Single(lambda.Branches).Steps)));

    Assert.Equal("Shape › Measure", steps[1].Name);
    Assert.Equal(Count, TargetOf(Assert.Single(steps[1].Branches).Steps[0]));

    Assert.Equal("Shape › query 1", steps[2].Name);
    Assert.Equal(Has, TargetOf(Assert.Single(Assert.Single(steps[2].Branches).Steps)));
  }

  [Fact]
  public async Task Read_PropertyWithCodeAndOperator_HaveFlows()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeStepInfo> total = FlowOf(result, "P:Flows.Stock.Total").Steps;
    Assert.Equal(new[] { FlowNodeKind.MemberUse, FlowNodeKind.Exit }, total.Select(step => step.Kind));
    Assert.Equal(Count, TargetOf(total[0]));

    IReadOnlyList<CodeStepInfo> merge = FlowOf(result, "M:Flows.Stock.op_Addition(Flows.Stock,Flows.Stock)").Steps;
    Assert.Equal(Reserve, TargetOf(merge[0]));
  }

  [Fact]
  public async Task Read_ConstructorAndAutoProperty_HaveNoFlow()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.NotNull(result.Flows);
    Assert.DoesNotContain(result.Flows, flow => flow.Member.Value == "M:Flows.Orders.#ctor(Flows.Stock,Flows.INotifier)");
    Assert.DoesNotContain(result.Flows, flow => flow.Member.Value == Label);
  }

  [Fact]
  public async Task Read_UseOfPackageMember_TargetsThePackage()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeStepInfo where = FlowOf(result, "M:Flows.Orders.Shape(System.Collections.Generic.List{System.String})").Steps[0];
    Assert.NotNull(where.Target!.PackageKey);
    Assert.Contains(result.Packages, package => package.Key == where.Target.PackageKey);
  }

  [Fact]
  public async Task Read_SameCodeTwice_GivesTheSameStepKeys()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string project = samples.PathOf(FlowsProject);

    // When
    CodeReadResult first = await adapter.Read(project, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    CodeReadResult second = await adapter.Read(project, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IEnumerable<string> firstKeys = first.Flows!.SelectMany(flow => AllStepsOf(flow.Steps)).Select(step => step.Key);
    IEnumerable<string> secondKeys = second.Flows!.SelectMany(flow => AllStepsOf(flow.Steps)).Select(step => step.Key);
    Assert.Equal(firstKeys, secondKeys);
    Assert.Equal("0.0.0", Assert.Single(FlowOf(first, "M:Flows.Orders.Grade(System.Int32)").Steps).Branches[0].Steps[0].Key);
  }

  private static IEnumerable<CodeStepInfo> AllStepsOf(IEnumerable<CodeStepInfo> steps)
  {
    foreach (CodeStepInfo step in steps)
    {
      yield return step;
      foreach (CodeStepInfo inner in AllStepsOf(step.Branches.SelectMany(branch => branch.Steps)))
      {
        yield return inner;
      }
    }
  }

  private static CodeFlowInfo FlowOf(CodeReadResult result, string member)
  {
    Assert.NotNull(result.Flows);
    return Assert.Single(result.Flows, flow => flow.Member.Value == member);
  }

  private static CodeStepInfo OnlyDecisionOf(CodeReadResult result, string member)
  {
    CodeStepInfo decision = Assert.Single(FlowOf(result, member).Steps);
    Assert.Equal(FlowNodeKind.Decision, decision.Kind);
    return decision;
  }

  private static string? TargetOf(CodeStepInfo step)
  {
    return step.Target?.Key.Value;
  }
}
