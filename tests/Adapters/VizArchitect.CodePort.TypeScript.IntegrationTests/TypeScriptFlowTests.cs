using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class TypeScriptFlowTests
{
  private const string FlowsProject = "Flows";
  private const string Save = "member:src/store.ts#save(string)";
  private const string Load = "member:src/store.ts#load()";

  private readonly SampleProjectsFixture samples;

  public TypeScriptFlowTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public async Task Read_Flows_GivesFlowsOnlyToMembersWithCode()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<string> withFlows = result.Flows!.Select(flow => flow.Member.Value).ToList();
    Assert.Contains("member:src/decisions.ts#ifChain(number)", withFlows);
    Assert.Contains("member:src/members.ts#Counter.increment()", withFlows);
    Assert.Contains("member:src/members.ts#Counter.double", withFlows);
    Assert.Contains("member:src/members.ts#useStudents", withFlows);
    Assert.DoesNotContain("member:src/members.ts#Counter.constructor()", withFlows);
    Assert.DoesNotContain("member:src/members.ts#Counter.count", withFlows);
    Assert.DoesNotContain("member:src/members.ts#Shape.area()", withFlows);
    Assert.DoesNotContain("member:src/members.ts#plainConstant", withFlows);
  }

  [Fact]
  public async Task Read_Flows_ReadsDecisionsWithOneLabeledBranchEach()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[]
      {
        "decision n > 1",
        "  [n > 1]",
        "    use " + Save,
        "  [n > 0]",
        "    use " + Save,
        "  [else]",
        "    use " + Load,
      },
      OutlineOf(result, "member:src/decisions.ts#ifChain(number)"));
    Assert.Equal(4, FlowOf(result, "member:src/decisions.ts#ifChain(number)").Steps[0].Line);
    Assert.Equal(
      new[]
      {
        "decision kind",
        "  [case \"a\"]",
        "    use " + Save,
        "  [case \"b\", case \"c\"]",
        "    use " + Load,
        "  [default]",
        "    use " + Save,
      },
      OutlineOf(result, "member:src/decisions.ts#switches(string)"));
    Assert.Equal(
      new[] { "decision flag", "  [flag]", "    use " + Save, "  [else]", "    use " + Load, "exit return" },
      OutlineOf(result, "member:src/decisions.ts#conditional(boolean)"));
    Assert.Equal(
      new[] { "decision store != null", "  [store != null]", "    use member:src/store.ts#Store.save(string)" },
      OutlineOf(result, "member:src/decisions.ts#optional(Store | undefined)"));
    Assert.Equal(
      new[]
      {
        "decision cache.value == null",
        "  [cache.value == null]",
        "    use " + Load,
        "decision name == null",
        "  [name == null]",
        "    use " + Load,
        "exit return",
      },
      OutlineOf(result, "member:src/decisions.ts#coalesce(string | undefined, { value?: string })"));
  }

  [Fact]
  public async Task Read_Flows_ReadsLoopsTryBlocksAndExits()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[]
      {
        "loop i < items.length",
        "  use " + Save,
        "loop const item of items",
        "  use " + Save,
        "loop const key in map",
        "  use " + Save,
        "loop items.length > 0",
        "  use " + Load,
        "loop items.length > 5",
        "  use " + Load,
      },
      OutlineOf(result, "member:src/blocks.ts#loops(string[], Record<string, string>)"));
    Assert.Equal(
      new[] { "try", "  [try]", "    use " + Load, "  [catch (error)]", "    use " + Save, "  [finally]", "    use " + Save },
      OutlineOf(result, "member:src/blocks.ts#tryBlock()"));
    Assert.Equal(
      new[]
      {
        "loop const x of [1, 2]",
        "  decision x > n",
        "    [x > n]",
        "      exit break",
        "decision n < 0",
        "  [n < 0]",
        "    exit throw",
        "use " + Load,
        "exit return",
      },
      OutlineOf(result, "member:src/blocks.ts#exits(number)"));
  }

  [Fact]
  public async Task Read_Flows_ReadsArrowFunctionsFunctionExpressionsAndNestedFunctionsAsInnerFunctions()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[]
      {
        "inner innerFunctions › lambda 1",
        "  use " + Save,
        "inner innerFunctions › lambda 2",
        "  use " + Load,
        "inner innerFunctions › nested",
        "  use " + Save,
      },
      OutlineOf(result, "member:src/blocks.ts#innerFunctions()"));
  }

  [Fact]
  public async Task Read_Flows_ReadsAJsxElementAsAMemberUse()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<string> outline = OutlineOf(result, "member:src/List.tsx#List({ items: string[]; loading: boolean; error: string })");
    Assert.Contains(outline, line => line.Trim() == "use member:src/List.tsx#Spinner()");
    Assert.Contains(outline, line => line.Trim() == "use member:src/List.tsx#Row({ item: string })");
  }

  [Fact]
  public async Task Read_Flows_ReadsAndAndOrInsideJsxAsDecisionsButNotOutside()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<string> outline = OutlineOf(result, "member:src/List.tsx#List({ items: string[]; loading: boolean; error: string })");
    string[] expectedStart =
    {
      "decision props.loading",
      "  [props.loading]",
      "    use member:src/List.tsx#Spinner()",
      "decision props.error",
      "  [else]",
      "    use member:src/List.tsx#Fallback()",
    };
    Assert.Equal(expectedStart, outline.Take(expectedStart.Length));
    Assert.Equal(new[] { "use " + Save }, OutlineOf(result, "member:src/blocks.ts#andOutsideJsx(boolean)"));
  }

  [Fact]
  public async Task Read_Flows_ReadsAnArrayIteratingMethodWithACallbackAsALoopHoldingItsSteps()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { "loop item of items", "  use " + Save }, OutlineOf(result, "member:src/blocks.ts#arrayLoops(string[])"));
    IReadOnlyList<string> list = OutlineOf(result, "member:src/List.tsx#List({ items: string[]; loading: boolean; error: string })");
    Assert.Equal(new[] { "loop item of props.items", "  use member:src/List.tsx#Row({ item: string })", "exit return" }, list.TakeLast(3));
  }

  [Fact]
  public async Task Read_Flows_PutsAHiddenHelpersStepsInLineOncePerPath()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf(FlowsProject), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { "use " + Save, "use " + Save }, OutlineOf(result, "member:src/blocks.ts#usesHelperTwice()"));
  }

  // Each step on its own line, indented by depth: "use <key>", "decision <text>", "loop <text>",
  // "try", "exit <text>" or "inner <name>", with a labeled branch as "[label]". Uses of a package
  // or platform library, such as Array.length, are left out to keep it short.
  private static IReadOnlyList<string> OutlineOf(CodeReadResult result, string member)
  {
    List<string> lines = new List<string>();
    AddOutline(FlowOf(result, member).Steps, string.Empty, lines);
    return lines;
  }

  private static void AddOutline(IEnumerable<CodeStepInfo> steps, string indent, List<string> lines)
  {
    foreach (CodeStepInfo step in steps)
    {
      if (step.Kind == FlowNodeKind.MemberUse && step.Target!.PackageKey is not null)
      {
        continue;
      }

      lines.Add(indent + Describe(step));
      foreach (CodeBranchInfo branch in step.Branches)
      {
        string stepIndent = indent + "  ";
        if (branch.Label is not null)
        {
          lines.Add(indent + "  [" + branch.Label + "]");
          stepIndent = indent + "    ";
        }

        AddOutline(branch.Steps, stepIndent, lines);
      }
    }
  }

  private static string Describe(CodeStepInfo step)
  {
    switch (step.Kind)
    {
      case FlowNodeKind.MemberUse:
        return "use " + step.Target!.Key.Value;
      case FlowNodeKind.Decision:
        return "decision " + step.Text;
      case FlowNodeKind.Loop:
        return "loop " + step.Text;
      case FlowNodeKind.TryBlock:
        return "try";
      case FlowNodeKind.Exit:
        return "exit " + step.Text;
      default:
        return "inner " + step.Name;
    }
  }

  private static CodeFlowInfo FlowOf(CodeReadResult result, string member)
  {
    return Assert.Single(result.Flows!, flow => flow.Member.Value == member);
  }
}
