using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class TypeScriptLinksTests
{
  private readonly SampleProjectsFixture samples;

  public TypeScriptLinksTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public async Task Read_Calls_LinksCallsNewAndPropertyAndConstantUse()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeLinkInfo> links = LinksFrom(result, CodeLinkKind.Calls, "member:src/service.ts#loadStudents()");
    Assert.Contains(SameProject("member:src/api.ts#fetchStudents()", CodeNodeKind.Member), links.Select(link => link.Target));
    Assert.Contains(SameProject("member:src/store.ts#Store.constructor()", CodeNodeKind.Member), links.Select(link => link.Target));
    Assert.Contains(SameProject("member:src/store.ts#Store.name", CodeNodeKind.Member), links.Select(link => link.Target));
    Assert.Contains(SameProject("member:src/store.ts#maxItems", CodeNodeKind.Member), links.Select(link => link.Target));
  }

  [Fact]
  public async Task Read_Calls_LinksRenderingAComponentInJsxButNotAnHtmlElement()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeLinkInfo> links = LinksFrom(result, CodeLinkKind.Calls, "member:src/App.tsx#App()");
    CodeLinkInfo studentList = Assert.Single(links);
    Assert.Equal(SameProject("member:src/StudentList.tsx#StudentList()", CodeNodeKind.Member), studentList.Target);
  }

  [Fact]
  public async Task Read_Calls_CreditsAHiddenHelpersCallsToItsShownCaller()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<CodeLinkInfo> links = LinksFrom(result, CodeLinkKind.Calls, "member:src/service.ts#saveAll()");
    Assert.Contains(SameProject("member:src/store.ts#Store.save(string)", CodeNodeKind.Member), links.Select(link => link.Target));
    Assert.Contains(SameProject("member:src/store.ts#Store.constructor()", CodeNodeKind.Member), links.Select(link => link.Target));
    Assert.DoesNotContain(links, link => link.Target.Key.Value.Contains("persist", StringComparison.Ordinal));
  }

  [Fact]
  public async Task Read_Calls_LinksExtendsAndImplements()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[] { SameProject("type:src/shapes.ts#Base", CodeNodeKind.Type) },
      LinksFrom(result, CodeLinkKind.Inherits, "type:src/shapes.ts#Circle").Select(link => link.Target));
    Assert.Equal(
      new[] { SameProject("type:src/shapes.ts#Labeled", CodeNodeKind.Type) },
      LinksFrom(result, CodeLinkKind.Implements, "type:src/shapes.ts#Circle").Select(link => link.Target));
    Assert.Equal(
      new[] { SameProject("type:src/shapes.ts#Named", CodeNodeKind.Type) },
      LinksFrom(result, CodeLinkKind.Inherits, "type:src/shapes.ts#Labeled").Select(link => link.Target));
  }

  [Fact]
  public async Task Read_Packages_GivesOnePackagePerNameAndInstalledVersionWithOnlyTouchedNodes()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Packages"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodePackageInfo clsx = Assert.Single(result.Packages, package => package.Name == "clsx");
    Assert.Equal("clsx@2.1.1", clsx.Key);
    Assert.Equal("2.1.1", clsx.Version);
    Assert.False(clsx.IsPlatform);
    Assert.Equal(new[] { "member:clsx#clsx(...ClassValue[])", "module:clsx" }, KeysOf(clsx));
    CodeNodeInfo clsxModule = Assert.Single(clsx.Nodes, node => node.Key.Value == "module:clsx");
    Assert.Equal("clsx", clsxModule.Name);
    Assert.Null(clsxModule.FolderParent);
    CodePackageInfo ms = Assert.Single(result.Packages, package => package.Name == "ms");
    Assert.Equal("ms@2.1.3", ms.Key);
    Assert.Contains("member:ms#ms(ms.StringValue)", KeysOf(ms));
    Assert.DoesNotContain(result.Packages, package => package.Name.StartsWith("@types/", StringComparison.Ordinal));
    CodeLinkInfo toClsx = Assert.Single(LinksFrom(result, CodeLinkKind.Calls, "member:src/usePackages.ts#classes(boolean)"));
    Assert.Equal(new CodeTargetInfo(CodeKey.Parse("member:clsx#clsx(...ClassValue[])"), CodeNodeKind.Member, null, "clsx@2.1.1"), toClsx.Target);
  }

  [Fact]
  public async Task Read_Packages_PutsBuiltInsInTheECMAScriptDomAndNodePlatformLibraries()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Packages"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodePackageInfo ecmaScript = Assert.Single(result.Packages, package => package.Name == "ECMAScript");
    Assert.True(ecmaScript.IsPlatform);
    Assert.Contains("type:globalThis#Array", KeysOf(ecmaScript));
    Assert.Contains("member:globalThis#Array.indexOf(T, number)", KeysOf(ecmaScript));
    CodePackageInfo dom = Assert.Single(result.Packages, package => package.Name == "DOM");
    Assert.True(dom.IsPlatform);
    Assert.Contains("member:globalThis#document", KeysOf(dom));
    Assert.Contains("member:globalThis#Document.title", KeysOf(dom));
    CodePackageInfo node = Assert.Single(result.Packages, package => package.Name == "Node");
    Assert.True(node.IsPlatform);
    Assert.Contains("member:path#path.PlatformPath.join(...string[])", KeysOf(node));
    Assert.DoesNotContain(result.Packages, package => package.Name == "@types/node");
  }

  [Fact]
  public async Task Read_Workspace_ReportsEachLinkedProjectByItsFolder()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Workspace/apps/web"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    string[] expected =
    {
      samples.PathOf("Workspace/libs/util"),
      samples.PathOf("Workspace/packages/ui"),
      samples.PathOf("Workspace/shared"),
    };
    Assert.Equal(expected, result.ProjectReferences.Order(StringComparer.Ordinal));
  }

  [Fact]
  public async Task Read_Workspace_PlacesFarEndsInLinkedProjectsWithThatProjectsKeys()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Workspace/apps/web"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IEnumerable<CodeTargetInfo> targets = LinksFrom(result, CodeLinkKind.Calls, "member:src/main.ts#start()").Select(link => link.Target);
    CodeTargetInfo[] expected =
    {
      new CodeTargetInfo(CodeKey.Parse("member:src/format.ts#format(string)"), CodeNodeKind.Member, samples.PathOf("Workspace/shared"), null),
      new CodeTargetInfo(CodeKey.Parse("member:src/index.ts#label(number)"), CodeNodeKind.Member, samples.PathOf("Workspace/packages/ui"), null),
      new CodeTargetInfo(CodeKey.Parse("member:src/math.ts#add(number, number)"), CodeNodeKind.Member, samples.PathOf("Workspace/libs/util"), null),
    };
    Assert.Equal(expected, targets.OrderBy(target => target.Key.Value, StringComparer.Ordinal));
    Assert.Empty(result.Packages.Where(package => !package.IsPlatform));
  }

  private static IReadOnlyList<string> KeysOf(CodePackageInfo package)
  {
    return package.Nodes.Select(node => node.Key.Value).Order(StringComparer.Ordinal).ToList();
  }

  private static IReadOnlyList<CodeLinkInfo> LinksFrom(CodeReadResult result, CodeLinkKind kind, string sourceKey)
  {
    return result.Links
      .Where(link => link.Kind == kind && link.SourceKey.Value == sourceKey)
      .ToList();
  }

  private static CodeTargetInfo SameProject(string key, CodeNodeKind kind)
  {
    return new CodeTargetInfo(CodeKey.Parse(key), kind, null, null);
  }
}
