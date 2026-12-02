using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class CSharpPlanningHelpTests
{
  private const string PlannedFileName = "Planned.cs";

  private readonly SampleProjectsFixture samples;

  public CSharpPlanningHelpTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public void Help_ListsCSharpTypeAndMemberLabelsAndDetails()
  {
    // Given
    CSharpPlanningHelp help = new CSharpPlanningHelp();

    // When
    CodePlanningInfo info = help.Help;

    // Then
    Assert.Equal(new CSharpCodeAdapter().Id, help.AdapterId);
    CodeKindHelp type = info.Kinds.Single(kind => kind.Kind == CodeNodeKind.Type);
    CodeKindHelp member = info.Kinds.Single(kind => kind.Kind == CodeNodeKind.Member);
    Assert.Equal(CSharpKindLabels.Class, type.Labels[0]);
    Assert.Contains(CSharpKindLabels.Interface, type.Labels);
    Assert.Contains(CSharpKindLabels.Method, member.Labels);
    Assert.Contains(CSharpKindLabels.Property, member.Labels);
    Assert.Contains(member.Details, detail => detail.Name == CSharpPlanningHelp.ParametersField && detail.IsList);
    Assert.Contains(member.Details, detail => detail.Name == CSharpPlanningHelp.ReturnTypeField && !detail.IsList);
  }

  [Fact]
  public async Task KeyFor_APlannedClass_MatchesTheKeyTheAdapterReadsOnceWritten()
  {
    // Given
    CSharpPlanningHelp help = new CSharpPlanningHelp();
    CodeKey shapes = CodeKey.Parse("N:Shapes");
    Dictionary<string, string> noDetails = new Dictionary<string, string>();
    Dictionary<string, string> payDetails = new Dictionary<string, string>
    {
      [CSharpPlanningHelp.ParametersField] = "string reference\nint amount",
      [CSharpPlanningHelp.ReturnTypeField] = "bool",
    };
    CodeKey plannedClass = help.KeyFor(shapes, CodeNodeKind.Type, CSharpKindLabels.Class, "Planned", noDetails);
    CodeKey plannedMethod = help.KeyFor(plannedClass, CodeNodeKind.Member, CSharpKindLabels.Method, "Pay", payDetails);
    CodeKey plannedProperty = help.KeyFor(plannedClass, CodeNodeKind.Member, CSharpKindLabels.Property, "Total", noDetails);
    string projectPath = samples.PathOf("TypesAndMembers/TypesAndMembers.csproj");
    string filePath = Path.Combine(Path.GetDirectoryName(projectPath)!, PlannedFileName);

    // When
    CodeReadResult result;
    try
    {
      await File.WriteAllTextAsync(filePath, "namespace Shapes { public class Planned { public bool Pay(string reference, int amount) => true; public decimal Total { get; } } }");
      result = await new CSharpCodeAdapter().Read(projectPath);
    }
    finally
    {
      File.Delete(filePath);
    }

    // Then
    Assert.Contains(result.Nodes, node => node.Key == plannedClass);
    Assert.Contains(result.Nodes, node => node.Key == plannedMethod);
    Assert.Contains(result.Nodes, node => node.Key == plannedProperty);
  }

  [Fact]
  public async Task KeyForAndNameFor_PlannedOverloads_MatchWhatTheAdapterReadsOnceWritten()
  {
    // Given
    CSharpPlanningHelp help = new CSharpPlanningHelp();
    CodeKey shapes = CodeKey.Parse("N:Shapes");
    Dictionary<string, string> noDetails = new Dictionary<string, string>();
    CodeKey overloads = help.KeyFor(shapes, CodeNodeKind.Type, CSharpKindLabels.Class, "Overloads", noDetails);
    PlannedMember[] members =
    {
      new PlannedMember(CSharpKindLabels.Constructor, "Overloads", "int seed", null),
      new PlannedMember(CSharpKindLabels.Indexer, "this", "string key", "int"),
      new PlannedMember(CSharpKindLabels.Operator, "+", "Overloads left\nOverloads right", "Overloads"),
      new PlannedMember(CSharpKindLabels.Operator, "operator -", "Overloads value", "Overloads"),
      new PlannedMember(CSharpKindLabels.Operator, "implicit", "int value", "Overloads"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "Order order", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "List<int> ids", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "int[] amounts", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "int? amount", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "string? note", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Pay", "Dictionary<string, List<int>> amounts", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Fill", "ref int count", "void"),
      new PlannedMember(CSharpKindLabels.Method, "TryGet", "out string value", "bool"),
      new PlannedMember(CSharpKindLabels.Method, "Read", "in decimal amount", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Log", "params string[] lines", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Wait", "CancellationToken token", "void"),
      new PlannedMember(CSharpKindLabels.Method, "Echo<T>", "T item", "T"),
    };
    CodeKey box = help.KeyFor(shapes, CodeNodeKind.Type, CSharpKindLabels.Class, "Box<T>", noDetails);
    string projectPath = samples.PathOf("PlannedOverloads/PlannedOverloads.csproj");

    // When
    CodeReadResult result = await new CSharpCodeAdapter().Read(projectPath);

    // Then
    List<string> misses = new List<string>();
    foreach (PlannedMember member in members)
    {
      Dictionary<string, string> details = member.Details();
      CodeKey key = help.KeyFor(overloads, CodeNodeKind.Member, member.Label, member.Name, details);
      string name = help.NameFor(CodeNodeKind.Member, member.Label, member.Name, details);
      CodeNodeInfo? read = result.Nodes.FirstOrDefault(node => node.Key == key);
      if (read is null || read.Name != name)
      {
        misses.Add($"{member.Name}({member.Parameters}): planned {key} \"{name}\", read {read?.Name ?? "nothing"}");
      }
    }

    Assert.Empty(misses);
    Assert.Contains(result.Nodes, node => node.Key == box);
    Dictionary<string, string> putDetails = new PlannedMember(CSharpKindLabels.Method, "Put", "T item", "void").Details();
    string putName = help.NameFor(CodeNodeKind.Member, CSharpKindLabels.Method, "Put", putDetails);
    Assert.Contains(result.Nodes, node => node.NamespaceParent == box && node.Name == putName);
  }

  private sealed record PlannedMember(string Label, string Name, string Parameters, string? ReturnType)
  {
    public Dictionary<string, string> Details()
    {
      Dictionary<string, string> details = new Dictionary<string, string>
      {
        [CSharpPlanningHelp.ParametersField] = Parameters,
      };
      if (ReturnType is not null)
      {
        details[CSharpPlanningHelp.ReturnTypeField] = ReturnType;
      }

      return details;
    }
  }
}
