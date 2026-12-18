using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class TypeScriptPlanningHelpTests
{
  private static readonly CodeKey[] NoTypes = Array.Empty<CodeKey>();

  private readonly SampleProjectsFixture samples;

  public TypeScriptPlanningHelpTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public void Help_OffersTypeScriptsKindsWithCSharpsMatchingDetails()
  {
    // Given
    TypeScriptPlanningHelp help = new TypeScriptPlanningHelp();

    // When
    CodePlanningInfo info = help.Help;

    // Then
    Assert.Equal(new TypeScriptCodeAdapter().Id, help.AdapterId);
    string[] typeLabels =
    {
      TypeScriptKindLabels.Module,
      TypeScriptKindLabels.Class,
      TypeScriptKindLabels.AbstractClass,
      TypeScriptKindLabels.Interface,
      TypeScriptKindLabels.Enum,
      TypeScriptKindLabels.TypeAlias,
      TypeScriptKindLabels.Namespace,
    };
    string[] memberLabels =
    {
      TypeScriptKindLabels.Function,
      TypeScriptKindLabels.Constant,
      TypeScriptKindLabels.Method,
      TypeScriptKindLabels.Property,
      TypeScriptKindLabels.Field,
      TypeScriptKindLabels.Constructor,
      TypeScriptKindLabels.EnumValue,
    };
    Assert.Equal(typeLabels, info.Kinds.Single(kind => kind.Kind == CodeNodeKind.Type).Labels);
    CodeKindHelp member = info.Kinds.Single(kind => kind.Kind == CodeNodeKind.Member);
    Assert.Equal(memberLabels, member.Labels);
    Assert.Contains(member.Details, detail => detail.Name == TypeScriptPlanningHelp.ParametersField && detail.IsList && detail.IsSignature);
    Assert.Contains(member.Details, detail => detail.Name == TypeScriptPlanningHelp.ReturnTypeField && !detail.IsList && detail.IsSignature);
    Assert.DoesNotContain(info.Kinds, kind => kind.Kind == CodeNodeKind.Namespace);
  }

  [Theory]
  [InlineData("Basic")]
  [InlineData("Types")]
  public async Task KeyFor_AndNameFor_GiveBackWhatTheReaderWroteForEveryMemberOfTheBasicAndTypesSamples(string sample)
  {
    // Given
    TypeScriptPlanningHelp help = new TypeScriptPlanningHelp();
    CodeReadResult result = await new TypeScriptCodeAdapter().Read(samples.PathOf(sample), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    IEnumerable<CodeNodeInfo> planned = result.Nodes.Where(node => node.Kind is CodeNodeKind.Type or CodeNodeKind.Member);

    foreach (CodeNodeInfo node in planned)
    {
      IReadOnlyDictionary<string, string> details = node.Details ?? new Dictionary<string, string>();
      string name = PlainNameOf(node.Name);

      // When
      CodeKey key = help.KeyFor(node.FolderParent, node.Kind, node.KindLabel, name, details, NoTypes);
      string shownName = help.NameFor(node.Kind, node.KindLabel, name, details);

      // Then
      Assert.Equal(node.Key, key);
      Assert.Equal(node.Name, shownName);
    }
  }

  // A member's name as a planner types it: without the parameter types the map shows after it.
  private static string PlainNameOf(string shownName)
  {
    int parametersStart = shownName.IndexOf('(', StringComparison.Ordinal);
    if (parametersStart < 0)
    {
      return shownName;
    }

    return shownName.Substring(0, parametersStart);
  }
}
