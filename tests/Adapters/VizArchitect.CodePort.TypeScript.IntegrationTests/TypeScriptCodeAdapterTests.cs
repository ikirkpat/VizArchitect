using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class TypeScriptCodeAdapterTests
{
  private readonly SampleProjectsFixture samples;

  public TypeScriptCodeAdapterTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public async Task Read_MissingPath_ReturnsNotFoundProblem()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string missing = samples.PathOf("Missing");

    // When
    CodeReadResult result = await adapter.Read(missing, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(TypeScriptCodeAdapter.NotFoundFormat, missing), result.Problem);
    Assert.Empty(result.Nodes);
  }

  [Fact]
  public async Task Read_AFileThatIsNotAProject_ReturnsNotAProjectProblem()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string sourceFile = samples.PathOf("Basic/src/students.ts");

    // When
    CodeReadResult result = await adapter.Read(sourceFile, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(TypeScriptCodeAdapter.NotAProjectFormat, sourceFile), result.Problem);
  }

  [Fact]
  public async Task Read_AFolderWithNoProject_ReturnsNoProjectProblem()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("EmptyFolder");

    // When
    CodeReadResult result = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(TypeScriptCodeAdapter.NoProjectFormat, folder), result.Problem);
  }

  [Fact]
  public async Task Read_Basic_ReturnsNoProblem()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("Basic");

    // When
    CodeReadResult result = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Null(result.Problem);
  }

  [Fact]
  public async Task Read_PointedAtPackageJson_ReadsTheSameFilesAsItsFolder()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("Basic");
    string packageFile = samples.PathOf("Basic/package.json");

    // When
    CodeReadResult fromFolder = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    CodeReadResult fromPackageFile = await adapter.Read(packageFile, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Contains(FileKeys(fromFolder), key => key == "file:src/students.ts");
    Assert.Equal(FileKeys(fromFolder), FileKeys(fromPackageFile));
  }

  [Fact]
  public async Task Read_PointedAtTsconfig_ReadsTheSameFilesAsItsFolder()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("Basic");
    string projectFile = samples.PathOf("Basic/tsconfig.json");

    // When
    CodeReadResult fromFolder = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    CodeReadResult fromProjectFile = await adapter.Read(projectFile, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Contains(FileKeys(fromFolder), key => key == "file:src/students.ts");
    Assert.Equal(FileKeys(fromFolder), FileKeys(fromProjectFile));
  }

  [Fact]
  public async Task Read_TsconfigThatOnlyReferencesOthers_ReadsEveryReferencedProjectAsOne()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("SolutionStyle");

    // When
    CodeReadResult result = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Null(result.Problem);
    Assert.Equal(new[] { "file:build.config.ts", "file:src/app.ts" }, FileKeys(result));
  }

  [Fact]
  public async Task Read_FileKinds_ReadsTestsStoriesJavaScriptAndDeclarationFiles()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("FileKinds");

    // When
    CodeReadResult result = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    string[] expected =
    {
      "file:src/Card.stories.tsx",
      "file:src/Card.tsx",
      "file:src/declared.d.ts",
      "file:src/legacy.js",
      "file:src/plain.test.ts",
      "file:src/plain.ts",
    };
    Assert.Equal(expected, FileKeys(result));
  }

  [Fact]
  public async Task Read_PackagesNotInstalled_ReturnsCannotLoadProblemNamingThePackages()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string folder = samples.PathOf("PackagesNotInstalled");

    // When
    CodeReadResult result = await adapter.Read(folder, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    string format = TypeScriptCodeAdapter.CannotLoadFormat;
    string start = format.Substring(0, format.IndexOf("{1}", StringComparison.Ordinal)).Replace("{0}", "PackagesNotInstalled");
    Assert.NotNull(result.Problem);
    Assert.StartsWith(start, result.Problem);
    Assert.Contains("left-pad", result.Problem);
  }

  [Fact]
  public async Task Read_CancelledWhileReading_ThrowsOperationCanceled()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    using CancellationTokenSource cancel = new CancellationTokenSource();
    CancellingProgress progress = new CancellingProgress(GenerationStage.ReadingMembers, cancel);

    // When / Then
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => adapter.Read(samples.PathOf("Basic"), progress, cancel.Token));
  }

  [Fact]
  public async Task Read_ProjectWithAReference_ReportsProjectsFoundBeforeReadingMembers()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Workspace/apps/web"), progress, CancellationToken.None);

    // Then
    List<CodeReadProgress> reports = progress.Reports.ToList();
    int foundAt = reports.FindIndex(report => report.ProjectPaths is not null);
    int readingMembersAt = reports.FindIndex(report => report.Stage == GenerationStage.ReadingMembers);
    Assert.InRange(foundAt, 0, readingMembersAt - 1);
    Assert.NotEmpty(reports[foundAt].ProjectPaths!);
    HashSet<string> referenced = result.ProjectReferences.ToHashSet();
    HashSet<string> found = reports[foundAt].ProjectPaths!.ToHashSet();
    Assert.Subset(referenced, found);
  }

  [Fact]
  public async Task Read_Basic_ReportsEachStageInOrder()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    await adapter.Read(samples.PathOf("Basic"), progress, CancellationToken.None);

    // Then
    List<GenerationStage> started = progress.Reports
      .Where(report => report.MemberName is null)
      .Select(report => report.Stage)
      .ToList();
    GenerationStage[] expected =
    {
      GenerationStage.LoadingProject,
      GenerationStage.ReadingMembers,
      GenerationStage.FindingCalls,
      GenerationStage.FindingInheritance,
      GenerationStage.ReadingMethodFlows,
    };
    Assert.Equal(expected, started);
    Assert.Equal(CodeReadProgress.StageStarted(GenerationStage.LoadingProject, 0), progress.Reports[0]);
  }

  [Theory]
  [InlineData("Basic")]
  [InlineData("Basic/package.json")]
  [InlineData("Basic/tsconfig.json")]
  [InlineData("SolutionStyle/tsconfig.app.json")]
  public void ProjectOf_GivesTheFolderForAFolderPackageJsonOrTsconfig(string codePath)
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string fullPath = samples.PathOf(codePath);
    string folder = samples.PathOf(codePath.Split('/')[0]);

    // When
    string project = adapter.ProjectOf(fullPath);

    // Then
    Assert.Equal(folder, project);
  }

  private static IReadOnlyList<string> FileKeys(CodeReadResult result)
  {
    return result.Nodes
      .Where(node => node.Kind == CodeNodeKind.File)
      .Select(node => node.Key.Value)
      .Order(StringComparer.Ordinal)
      .ToList();
  }

  [Fact]
  public async Task Read_TwoProjectsAtOnce_GiveTheSameResultsAsOneAtATime()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string first = samples.PathOf("Basic");
    string second = samples.PathOf("Calls");
    CodeReadResult firstAlone = await adapter.Read(first, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    CodeReadResult secondAlone = await adapter.Read(second, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);
    RecordingProgress<CodeReadProgress> firstProgress = new RecordingProgress<CodeReadProgress>();
    RecordingProgress<CodeReadProgress> secondProgress = new RecordingProgress<CodeReadProgress>();

    // When
    Task<CodeReadResult> firstTogether = Task.Run(() => adapter.Read(first, firstProgress, CancellationToken.None));
    Task<CodeReadResult> secondTogether = Task.Run(() => adapter.Read(second, secondProgress, CancellationToken.None));
    await Task.WhenAll(firstTogether, secondTogether);

    // Then
    Assert.Equal(SummaryOf(firstAlone), SummaryOf(await firstTogether));
    Assert.Equal(SummaryOf(secondAlone), SummaryOf(await secondTogether));
  }

  // What a read found, as plain text that two reads can be compared by: each node's key and each
  // link's kind and ends, in order, and the projects referenced.
  private static string[] SummaryOf(CodeReadResult result)
  {
    IEnumerable<string> nodes = result.Nodes.Select(node => $"node {node.Key.Value}");
    IEnumerable<string> links = result.Links.Select(link => $"link {link.Kind} {link.SourceKey.Value} -> {link.Target.Key.Value}");
    IEnumerable<string> projects = result.ProjectReferences.Select(project => $"project {project}");
    return nodes.Concat(links).Concat(projects).ToArray();
  }
}
