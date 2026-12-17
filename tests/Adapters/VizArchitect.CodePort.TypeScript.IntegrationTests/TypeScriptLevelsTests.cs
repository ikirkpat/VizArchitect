using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class TypeScriptLevelsTests
{
  private readonly SampleProjectsFixture samples;

  public TypeScriptLevelsTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public async Task Read_Basic_GivesFoldersFilesAndOneModulePerExportingFile()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Basic"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo src = NodeAt(result, "folder:src");
    Assert.Equal(CodeNodeKind.Folder, src.Kind);
    Assert.Null(src.FolderParent);
    CodeNodeInfo ui = NodeAt(result, "folder:src/ui");
    Assert.Equal("ui", ui.Name);
    Assert.Equal(CodeKey.Parse("folder:src"), ui.FolderParent);
    CodeNodeInfo studentsFile = NodeAt(result, "file:src/students.ts");
    Assert.Equal("students.ts", studentsFile.Name);
    Assert.Equal(CodeKey.Parse("folder:src"), studentsFile.FolderParent);
    CodeNodeInfo studentsModule = NodeAt(result, "module:src/students.ts");
    Assert.Equal(CodeNodeKind.Type, studentsModule.Kind);
    Assert.Equal(TypeScriptKindLabels.Module, studentsModule.KindLabel);
    Assert.Equal("students", studentsModule.Name);
    Assert.Equal(CodeKey.Parse("file:src/students.ts"), studentsModule.FolderParent);
    Assert.Equal("StudentList", NodeAt(result, "module:src/ui/StudentList.tsx").Name);
    Assert.Contains(result.Nodes, node => node.Key.Value == "file:src/internal.ts");
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value == "module:src/internal.ts");
  }

  [Fact]
  public async Task Read_Basic_GivesAModulesExportedFunctionsAndConstantsAsItsMembers()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Basic"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeKey module = CodeKey.Parse("module:src/students.ts");
    CodeNodeInfo listStudents = NodeAt(result, "member:src/students.ts#listStudents(number)");
    Assert.Equal(CodeNodeKind.Member, listStudents.Kind);
    Assert.Equal(TypeScriptKindLabels.Function, listStudents.KindLabel);
    Assert.Equal("listStudents(number)", listStudents.Name);
    Assert.Equal(module, listStudents.FolderParent);
    Assert.Equal(module, listStudents.NamespaceParent);
    CodeNodeInfo pageSize = NodeAt(result, "member:src/students.ts#pageSize");
    Assert.Equal(TypeScriptKindLabels.Constant, pageSize.KindLabel);
    Assert.Equal("pageSize", pageSize.Name);
    Assert.Equal(module, pageSize.FolderParent);
  }

  [Fact]
  public async Task Read_Basic_MirrorsEachFolderAndFileAsANamespaceNode()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Basic"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo src = NodeAt(result, "ns-folder:src");
    Assert.Equal(CodeNodeKind.Namespace, src.Kind);
    Assert.Equal("src", src.Name);
    Assert.Null(src.NamespaceParent);
    CodeNodeInfo ui = NodeAt(result, "ns-folder:src/ui");
    Assert.Equal(CodeKey.Parse("ns-folder:src"), ui.NamespaceParent);
    CodeNodeInfo studentsFile = NodeAt(result, "ns-file:src/students.ts");
    Assert.Equal(CodeNodeKind.Namespace, studentsFile.Kind);
    Assert.Equal("students.ts", studentsFile.Name);
    Assert.Equal(CodeKey.Parse("ns-folder:src"), studentsFile.NamespaceParent);
    CodeNodeInfo studentsModule = NodeAt(result, "module:src/students.ts");
    Assert.Equal(CodeKey.Parse("ns-file:src/students.ts"), studentsModule.NamespaceParent);
  }

  [Fact]
  public async Task Read_Types_GivesEachTypeKindInsideItsModule()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeKey module = CodeKey.Parse("module:src/school.ts");
    (string Key, string Label)[] expected =
    {
      ("type:src/school.ts#Student", TypeScriptKindLabels.Class),
      ("type:src/school.ts#Person", TypeScriptKindLabels.AbstractClass),
      ("type:src/school.ts#Named", TypeScriptKindLabels.Interface),
      ("type:src/school.ts#Teacher", TypeScriptKindLabels.Interface),
      ("type:src/school.ts#Term", TypeScriptKindLabels.Enum),
      ("type:src/school.ts#Address", TypeScriptKindLabels.TypeAlias),
      ("type:src/school.ts#Id", TypeScriptKindLabels.TypeAlias),
      ("type:src/school.ts#Shapes", TypeScriptKindLabels.Namespace),
    };
    foreach ((string key, string label) in expected)
    {
      CodeNodeInfo type = NodeAt(result, key);
      Assert.Equal(CodeNodeKind.Type, type.Kind);
      Assert.Equal(label, type.KindLabel);
      Assert.Equal(module, type.FolderParent);
      Assert.Equal(module, type.NamespaceParent);
    }

    Assert.DoesNotContain(result.Nodes, node => node.Name == "NotExported");
  }

  [Fact]
  public async Task Read_Types_HidesPrivateProtectedAndHashMembers()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeKey student = CodeKey.Parse("type:src/school.ts#Student");
    string[] expected =
    {
      "constructor(string)",
      "count",
      "create(string)",
      "enroll(string, number)",
      "grade",
      "name",
    };
    Assert.Equal(expected, MemberNamesOf(result, student));
    Assert.Equal(TypeScriptKindLabels.Constructor, NodeAt(result, "member:src/school.ts#Student.constructor(string)").KindLabel);
    Assert.Equal(TypeScriptKindLabels.Method, NodeAt(result, "member:src/school.ts#Student.enroll(string, number)").KindLabel);
    Assert.Equal(TypeScriptKindLabels.Field, NodeAt(result, "member:src/school.ts#Student.name").KindLabel);
  }

  [Fact]
  public async Task Read_Types_CountsAGetterAndSetterAsOneProperty()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo grade = NodeAt(result, "member:src/school.ts#Student.grade");
    Assert.Equal(TypeScriptKindLabels.Property, grade.KindLabel);
    Assert.Equal(CodeKey.Parse("type:src/school.ts#Student"), grade.FolderParent);
  }

  [Fact]
  public async Task Read_Types_GivesAnObjectShapedAliasItsPropertiesAndAUnionAliasNone()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    string[] expected = { "city", "format()", "street" };
    Assert.Equal(expected, MemberNamesOf(result, CodeKey.Parse("type:src/school.ts#Address")));
    Assert.Empty(MemberNamesOf(result, CodeKey.Parse("type:src/school.ts#Id")));
  }

  [Fact]
  public async Task Read_Types_GivesANamespaceItsExportedFunctionsConstantsAndTypes()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeKey shapes = CodeKey.Parse("type:src/school.ts#Shapes");
    string[] expected = { "area(number, number)", "sides" };
    Assert.Equal(expected, MemberNamesOf(result, shapes));
    CodeNodeInfo area = NodeAt(result, "member:src/school.ts#Shapes.area(number, number)");
    Assert.Equal(TypeScriptKindLabels.Function, area.KindLabel);
    Assert.Equal(TypeScriptKindLabels.Constant, NodeAt(result, "member:src/school.ts#Shapes.sides").KindLabel);
    CodeNodeInfo square = NodeAt(result, "type:src/school.ts#Shapes.Square");
    Assert.Equal(TypeScriptKindLabels.Interface, square.KindLabel);
    Assert.Equal(shapes, square.FolderParent);
    Assert.DoesNotContain(result.Nodes, node => node.Name.StartsWith("hidden", StringComparison.Ordinal));
  }

  [Fact]
  public async Task Read_Exports_ShowsADefaultExportUnderItsOwnNameOrItsFilesName()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Exports"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo greeter = NodeAt(result, "member:src/greeter.ts#greeter(string)");
    Assert.Equal(TypeScriptKindLabels.Function, greeter.KindLabel);
    Assert.Equal("greeter(string)", greeter.Name);
    CodeNodeInfo anon = NodeAt(result, "member:src/anon.ts#anon(number)");
    Assert.Equal(TypeScriptKindLabels.Function, anon.KindLabel);
    Assert.Equal(CodeKey.Parse("module:src/anon.ts"), anon.FolderParent);
    Assert.DoesNotContain(result.Nodes, node => node.Name.StartsWith("default", StringComparison.Ordinal));
  }

  [Fact]
  public async Task Read_Exports_ShowsAReExportOnlyWhereItsWritten()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Exports"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value == "module:src/index.ts");
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value.StartsWith("member:src/index.ts", StringComparison.Ordinal));
    Assert.Single(result.Nodes, node => node.Name == "Greeting");
  }

  [Fact]
  public async Task Read_Types_GivesEachTypeAndMemberItsFileAndLine_AndAModuleLineOne()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();
    string schoolFile = samples.PathOf("Types/src/school.ts");

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new CodeSpotInfo(schoolFile, 1), NodeAt(result, "module:src/school.ts").Spot);
    Assert.Equal(new CodeSpotInfo(schoolFile, 1), NodeAt(result, "type:src/school.ts#Student").Spot);
    Assert.Equal(new CodeSpotInfo(schoolFile, 7), NodeAt(result, "member:src/school.ts#Student.constructor(string)").Spot);
    Assert.Equal(new CodeSpotInfo(schoolFile, 11), NodeAt(result, "member:src/school.ts#Student.grade").Spot);
    Assert.Equal(new CodeSpotInfo(schoolFile, 19), NodeAt(result, "member:src/school.ts#Student.enroll(string, number)").Spot);
    Assert.Null(NodeAt(result, "file:src/school.ts").Spot);
  }

  [Fact]
  public async Task Read_Basic_GivesEachFunctionItsParametersAndReturnType()
  {
    // Given
    TypeScriptCodeAdapter adapter = new TypeScriptCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Types"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyDictionary<string, string>? enroll = NodeAt(result, "member:src/school.ts#Student.enroll(string, number)").Details;
    Assert.NotNull(enroll);
    Assert.Equal("courseId: string\nterm: number", enroll[TypeScriptPlanningHelp.ParametersField]);
    Assert.Equal("boolean", enroll[TypeScriptPlanningHelp.ReturnTypeField]);
    IReadOnlyDictionary<string, string>? constructor = NodeAt(result, "member:src/school.ts#Student.constructor(string)").Details;
    Assert.NotNull(constructor);
    Assert.Equal("name: string", constructor[TypeScriptPlanningHelp.ParametersField]);
    Assert.False(constructor.ContainsKey(TypeScriptPlanningHelp.ReturnTypeField));
    IReadOnlyDictionary<string, string>? teach = NodeAt(result, "member:src/school.ts#Teacher.teach(string)").Details;
    Assert.NotNull(teach);
    Assert.False(teach.ContainsKey(TypeScriptPlanningHelp.ReturnTypeField));
  }

  private static IReadOnlyList<string> MemberNamesOf(CodeReadResult result, CodeKey owner)
  {
    return result.Nodes
      .Where(node => node.Kind == CodeNodeKind.Member && node.FolderParent == owner)
      .Select(node => node.Name)
      .Order(StringComparer.Ordinal)
      .ToList();
  }

  private static CodeNodeInfo NodeAt(CodeReadResult result, string key)
  {
    return Assert.Single(result.Nodes, node => node.Key.Value == key);
  }
}
