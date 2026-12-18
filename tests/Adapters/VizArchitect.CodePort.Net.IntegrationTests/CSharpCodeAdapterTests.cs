using VizArchitect.CodePort;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net.IntegrationTests;

[Collection(SampleProjectsCollection.Name)]
public class CSharpCodeAdapterTests
{
  private readonly SampleProjectsFixture samples;

  public CSharpCodeAdapterTests(SampleProjectsFixture samples)
  {
    this.samples = samples;
  }

  [Fact]
  public void NaturalGrouping_IsByNamespace()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeGrouping grouping = adapter.NaturalGrouping;

    // Then
    Assert.Equal(CodeGrouping.Namespace, grouping);
  }

  [Fact]
  public void ProjectOf_ReturnsThePathUnchanged()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string projectPath = samples.PathOf("Calls/Calls.csproj");

    // When
    string project = adapter.ProjectOf(projectPath);

    // Then
    Assert.Equal(projectPath, project);
  }

  [Fact]
  public async Task Read_MissingFile_ReturnsNotFoundProblem()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string missing = samples.PathOf("Missing/Missing.csproj");

    // When
    CodeReadResult result = await adapter.Read(missing, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(CSharpCodeAdapter.NotFoundFormat, missing), result.Problem);
    Assert.Empty(result.Nodes);
  }

  [Fact]
  public async Task Read_NotAProjectFile_ReturnsProblem()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string sourceFile = samples.PathOf("TypesAndMembers/Shapes.cs");

    // When
    CodeReadResult result = await adapter.Read(sourceFile, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(CSharpCodeAdapter.NotAProjectFormat, "Shapes.cs"), result.Problem);
  }

  [Fact]
  public async Task Read_FSharpProject_ReturnsNotCSharpProblem()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string fSharpProject = samples.PathOf("NotCSharp/NotCSharp.fsproj");

    // When
    CodeReadResult result = await adapter.Read(fSharpProject, new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(string.Format(CSharpCodeAdapter.NotCSharpFormat, "NotCSharp.fsproj"), result.Problem);
  }

  [Fact]
  public async Task Read_Calls_ReportsEachStageInOrder()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    await adapter.Read(samples.PathOf("Calls/Calls.csproj"), progress, CancellationToken.None);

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

  [Fact]
  public async Task Read_Calls_ReportsEachMemberAsTypeAndName()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    await adapter.Read(samples.PathOf("Calls/Calls.csproj"), progress, CancellationToken.None);

    // Then
    List<CodeReadProgress> readingMembers = progress.Reports
      .Where(report => report.Stage == GenerationStage.ReadingMembers)
      .ToList();
    string[] expectedNames = { "Store.Count", "Store.Store", "Store.Name", "Store.Save", "Service.Run", "Service.Countdown" };
    Assert.Equal(CodeReadProgress.StageStarted(GenerationStage.ReadingMembers, 6), readingMembers[0]);
    Assert.Equal(expectedNames, readingMembers.Skip(1).Select(report => report.MemberName));
    Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, readingMembers.Skip(1).Select(report => report.MemberNumber));
    Assert.All(readingMembers, report => Assert.Equal(6, report.MemberTotal));
  }

  [Fact]
  public async Task Read_Calls_FindingInheritanceReportsNoMembers()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    await adapter.Read(samples.PathOf("Calls/Calls.csproj"), progress, CancellationToken.None);

    // Then
    CodeReadProgress inheritance = Assert.Single(progress.Reports, report => report.Stage == GenerationStage.FindingInheritance);
    Assert.Equal(CodeReadProgress.StageStarted(GenerationStage.FindingInheritance, 0), inheritance);
  }

  [Fact]
  public async Task Read_TypesAndMembers_ReturnsOnlyPublicAndInternalOnesWithKindLabels()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("TypesAndMembers/TypesAndMembers.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Null(result.Problem);
    AssertNode(result, "T:Shapes.Circle", CodeNodeKind.Type, CSharpKindLabels.Class, "Circle");
    AssertNode(result, "T:Shapes.Shape", CodeNodeKind.Type, CSharpKindLabels.AbstractClass, "Shape");
    AssertNode(result, "T:Shapes.Point", CodeNodeKind.Type, CSharpKindLabels.Struct, "Point");
    AssertNode(result, "T:Shapes.IDrawable", CodeNodeKind.Type, CSharpKindLabels.Interface, "IDrawable");
    AssertNode(result, "T:Shapes.Label", CodeNodeKind.Type, CSharpKindLabels.Record, "Label");
    AssertNode(result, "T:Shapes.Color", CodeNodeKind.Type, CSharpKindLabels.Enum, "Color");
    AssertNode(result, "F:Shapes.Color.Red", CodeNodeKind.Member, CSharpKindLabels.EnumValue, "Red");
    AssertNode(result, "T:Shapes.Drawn", CodeNodeKind.Type, CSharpKindLabels.Delegate, "Drawn");
    AssertNode(result, "M:Shapes.Circle.Area", CodeNodeKind.Member, CSharpKindLabels.Method, "Area()");
    AssertNode(result, "P:Shapes.Circle.Radius", CodeNodeKind.Member, CSharpKindLabels.Property, "Radius");
    AssertNode(result, "F:Shapes.Circle.Pi", CodeNodeKind.Member, CSharpKindLabels.Constant, "Pi");
    AssertNode(result, "F:Shapes.Point.X", CodeNodeKind.Member, CSharpKindLabels.Field, "X");
    AssertNode(result, "M:Shapes.Circle.#ctor(System.Double)", CodeNodeKind.Member, CSharpKindLabels.Constructor, "Circle(double)");
    AssertNode(result, "E:Shapes.Circle.Changed", CodeNodeKind.Member, CSharpKindLabels.Event, "Changed");
    AssertNode(result, "P:Shapes.Circle.Item(System.Int32)", CodeNodeKind.Member, CSharpKindLabels.Indexer, "this[int]");
    AssertNode(result, "M:Shapes.Circle.op_Addition(Shapes.Circle,Shapes.Circle)", CodeNodeKind.Member, CSharpKindLabels.Operator, "operator +(Circle, Circle)");
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value.Contains("Hidden"));
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value.Contains("get_"));
  }

  [Fact]
  public async Task Read_InternalTypesAndMembers_AreShownAsPublicOnesAre()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("TypesAndMembers/TypesAndMembers.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    AssertNode(result, "M:Shapes.Circle.Notify", CodeNodeKind.Member, CSharpKindLabels.Method, "Notify()");
    AssertNode(result, "T:Shapes.Registry", CodeNodeKind.Type, CSharpKindLabels.Class, "Registry");
    AssertNode(result, "M:Shapes.Registry.Add", CodeNodeKind.Member, CSharpKindLabels.Method, "Add()");
    AssertNode(result, "T:Shapes.Unmarked", CodeNodeKind.Type, CSharpKindLabels.Class, "Unmarked");
    AssertNode(result, "F:Shapes.Unmarked.Count", CodeNodeKind.Member, CSharpKindLabels.Field, "Count");
  }

  [Fact]
  public async Task Read_Groupings_GivesNamespaceAndFolderParents()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Groupings/Groupings.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo shop = NodeOf(result, "N:Shop");
    CodeNodeInfo orders = NodeOf(result, "N:Shop.Orders");
    CodeNodeInfo pricing = NodeOf(result, "N:Shop.Orders.Pricing");
    Assert.Equal(CodeNodeKind.Namespace, shop.Kind);
    Assert.Null(shop.NamespaceParent);
    Assert.Equal("Orders", orders.Name);
    Assert.Equal(shop.Key, orders.NamespaceParent);
    Assert.Equal(orders.Key, pricing.NamespaceParent);

    CodeNodeInfo ordersFolder = NodeOf(result, "folder:Orders");
    CodeNodeInfo pricingFolder = NodeOf(result, "folder:Orders/Pricing");
    CodeNodeInfo orderFile = NodeOf(result, "file:Orders/Order.cs");
    CodeNodeInfo rootFile = NodeOf(result, "file:Root.cs");
    Assert.Equal(CodeNodeKind.Folder, ordersFolder.Kind);
    Assert.Null(ordersFolder.FolderParent);
    Assert.Equal(ordersFolder.Key, pricingFolder.FolderParent);
    Assert.Equal(CodeNodeKind.File, orderFile.Kind);
    Assert.Equal("Order.cs", orderFile.Name);
    Assert.Equal(ordersFolder.Key, orderFile.FolderParent);
    Assert.Null(rootFile.FolderParent);

    CodeNodeInfo order = NodeOf(result, "T:Shop.Orders.Order");
    Assert.Equal(orders.Key, order.NamespaceParent);
    Assert.Equal(orderFile.Key, order.FolderParent);
    CodeNodeInfo line = NodeOf(result, "T:Shop.Orders.Order.Line");
    Assert.Equal(order.Key, line.NamespaceParent);
    Assert.Equal(order.Key, line.FolderParent);
    CodeNodeInfo quantity = NodeOf(result, "P:Shop.Orders.Order.Line.Quantity");
    Assert.Equal(line.Key, quantity.NamespaceParent);
    Assert.Equal(line.Key, quantity.FolderParent);
  }

  [Fact]
  public async Task Read_PartialType_ShowsOnceUnderItsFirstFileWithAllMembers()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("PartialTypes/PartialTypes.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodeNodeInfo customer = Assert.Single(result.Nodes, node => node.Key.Value == "T:People.Customer");
    Assert.Equal(CodeKey.Parse("file:Customer.Names.cs"), customer.FolderParent);
    Assert.Equal(customer.Key, NodeOf(result, "P:People.Customer.Name").NamespaceParent);
    Assert.Equal(customer.Key, NodeOf(result, "P:People.Customer.OrderCount").NamespaceParent);
  }

  [Fact]
  public async Task Read_TypesAndMembers_GivesEachTypeAndMemberItsFileAndLine()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string shapesFile = samples.PathOf("TypesAndMembers/Shapes.cs");

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("TypesAndMembers/TypesAndMembers.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new CodeSpotInfo(shapesFile, 5), NodeOf(result, "T:Shapes.Circle").Spot);
    Assert.Equal(new CodeSpotInfo(shapesFile, 20), NodeOf(result, "M:Shapes.Circle.Area").Spot);
    Assert.Equal(new CodeSpotInfo(shapesFile, 52), NodeOf(result, "F:Shapes.Color.Red").Spot);
  }

  [Fact]
  public async Task Read_PartialType_GivesTheTypeItsFirstFileAndEachMemberItsOwnFile()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string namesFile = samples.PathOf("PartialTypes/Customer.Names.cs");
    string ordersFile = samples.PathOf("PartialTypes/Customer.Orders.cs");

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("PartialTypes/PartialTypes.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new CodeSpotInfo(namesFile, 3), NodeOf(result, "T:People.Customer").Spot);
    Assert.Equal(new CodeSpotInfo(namesFile, 5), NodeOf(result, "P:People.Customer.Name").Spot);
    Assert.Equal(new CodeSpotInfo(ordersFile, 5), NodeOf(result, "P:People.Customer.OrderCount").Spot);
  }

  [Fact]
  public async Task Read_NamespacesFoldersAndFiles_HaveNoSpot()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Groupings/Groupings.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Null(NodeOf(result, "N:Shop.Orders").Spot);
    Assert.Null(NodeOf(result, "folder:Orders").Spot);
    Assert.Null(NodeOf(result, "file:Orders/Order.cs").Spot);
  }

  [Fact]
  public async Task Read_PlannedOverloads_GivesEachMemberItsParametersAndReturnType()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("PlannedOverloads/PlannedOverloads.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Null(result.Problem);
    AssertDetails(result, "M:Shapes.Overloads.Pay(Shapes.Order)", "Order order", null);
    AssertDetails(result, "M:Shapes.Overloads.TryGet(System.String@)", "out string value", "bool");
    AssertDetails(result, "M:Shapes.Overloads.Log(System.String[])", "params string[] lines", null);
    AssertDetails(result, "M:Shapes.Overloads.Pay(System.Collections.Generic.Dictionary{System.String,System.Collections.Generic.List{System.Int32}})", "Dictionary<string, List<int>> amounts", null);
    AssertDetails(result, "M:Shapes.Overloads.#ctor(System.Int32)", "int seed", null);
    AssertDetails(result, "P:Shapes.Overloads.Item(System.String)", "string key", "int");
  }

  private static void AssertDetails(CodeReadResult result, string key, string? parameters, string? returnType)
  {
    IReadOnlyDictionary<string, string> details = NodeOf(result, key).Details ?? new Dictionary<string, string>();
    Assert.Equal(parameters, details.GetValueOrDefault(CSharpPlanningHelp.ParametersField));
    Assert.Equal(returnType, details.GetValueOrDefault(CSharpPlanningHelp.ReturnTypeField));
  }

  private static CodeNodeInfo NodeOf(CodeReadResult result, string key)
  {
    return Assert.Single(result.Nodes, node => node.Key.Value == key);
  }

  private static void AssertNode(CodeReadResult result, string key, CodeNodeKind kind, string kindLabel, string name)
  {
    CodeNodeInfo node = NodeOf(result, key);
    Assert.Equal(kind, node.Kind);
    Assert.Equal(kindLabel, node.KindLabel);
    Assert.Equal(name, node.Name);
  }

  [Fact]
  public async Task Read_ProjectThatTreatsWarningsAsErrors_StillReadsItsCode()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("WarningsAsErrors/WarningsAsErrors.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.True(result.Problem is null, result.Problem);
    Assert.Contains(result.Nodes, node => node.Key.Value == "T:WarningsAsErrors.Ledger");
  }

  [Fact]
  public async Task Read_ProjectWithAnErrorThatStopsItsBuild_ReturnsProblem()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("ErrorWhileLoading/ErrorWhileLoading.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.StartsWith("ErrorWhileLoading.csproj couldn't be loaded", result.Problem);
  }

  [Fact]
  public async Task Read_Calls_FindsMethodConstructorPropertyAndFieldUse()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls/Calls.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    IReadOnlyList<string> targets = CallTargetsFrom(result, "M:Calls.Service.Run");
    Assert.Contains("M:Calls.Store.#ctor", targets);
    Assert.Contains("M:Calls.Store.Save", targets);
    Assert.Contains("P:Calls.Store.Name", targets);
    Assert.Contains("F:Calls.Store.Count", targets);
    CodeLinkInfo save = result.Links.First(link => link.Target.Key.Value == "M:Calls.Store.Save");
    Assert.Null(save.Target.ProjectPath);
    Assert.Null(save.Target.PackageKey);
    Assert.Equal(CodeNodeKind.Member, save.Target.Kind);
  }

  [Fact]
  public async Task Read_SameMemberCalledTwice_OneLink()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls/Calls.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Single(CallTargetsFrom(result, "M:Calls.Service.Run"), target => target == "M:Calls.Store.Save");
  }

  [Fact]
  public async Task Read_SelfCall_LinksMemberToItself()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Calls/Calls.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[] { "M:Calls.Service.Countdown(System.Int32)" },
      CallTargetsFrom(result, "M:Calls.Service.Countdown(System.Int32)"));
  }

  [Fact]
  public async Task Read_PublicCallsPrivateThatCallsPublic_CreditsThePublicCaller()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("CallsThroughPrivate/CallsThroughPrivate.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { "M:Hidden.Target.Done" }, CallTargetsFrom(result, "M:Hidden.Worker.Start"));
    Assert.DoesNotContain(result.Links, link => link.SourceKey.Value.Contains("Step"));
    Assert.DoesNotContain(result.Links, link => link.Target.Key.Value.Contains("Step"));
  }

  [Fact]
  public async Task Read_PrivateMembersCallingEachOther_StopsAndCredits()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("CallsThroughPrivate/CallsThroughPrivate.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { "M:Hidden.Target.Done" }, CallTargetsFrom(result, "M:Hidden.Worker.Loop"));
  }

  [Fact]
  public async Task Read_Inheritance_BaseClassAndBaseInterfacesAreInherits()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Inheritance/Inheritance.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { "T:Animals.Animal" }, TargetsFrom(result, CodeLinkKind.Inherits, "T:Animals.Dog"));
    Assert.Equal(new[] { "T:Animals.ILiving" }, TargetsFrom(result, CodeLinkKind.Inherits, "T:Animals.IAnimal"));
    Assert.Empty(TargetsFrom(result, CodeLinkKind.Inherits, "T:Animals.Animal"));
    CodeLinkInfo inherits = result.Links.First(link => link.Kind == CodeLinkKind.Inherits);
    Assert.Equal(CodeNodeKind.Type, inherits.Target.Kind);
  }

  [Fact]
  public async Task Read_ClassAndStructInterfaces_AreImplements()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("Inheritance/Inheritance.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(
      new[] { "T:Animals.IAnimal", "T:Animals.IPet" },
      TargetsFrom(result, CodeLinkKind.Implements, "T:Animals.Dog").OrderBy(key => key, StringComparer.Ordinal));
    Assert.Equal(new[] { "T:Animals.IPet" }, TargetsFrom(result, CodeLinkKind.Implements, "T:Animals.Tag"));
    Assert.Empty(TargetsFrom(result, CodeLinkKind.Implements, "T:Animals.IAnimal"));
  }

  [Fact]
  public async Task Read_CancelledWhileReading_ThrowsOperationCanceled()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    using CancellationTokenSource cancel = new CancellationTokenSource();
    CancellingProgress progress = new CancellingProgress(GenerationStage.ReadingMembers, cancel);

    // When / Then
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => adapter.Read(samples.PathOf("Calls/Calls.csproj"), progress, cancel.Token));
  }

  [Fact]
  public async Task Read_ProjectWithAReference_ReportsProjectsFoundBeforeReadingMembers()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    RecordingProgress<CodeReadProgress> progress = new RecordingProgress<CodeReadProgress>();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("ProjectReferences/App/App.csproj"), progress, CancellationToken.None);

    // Then
    int foundAt = progress.Reports.ToList().FindIndex(report => report.ProjectPaths is not null);
    int readingMembersAt = progress.Reports.ToList().FindIndex(report => report.Stage == GenerationStage.ReadingMembers);
    Assert.InRange(foundAt, 0, readingMembersAt - 1);
    Assert.Equal(result.ProjectReferences, progress.Reports[foundAt].ProjectPaths);
  }

  [Fact]
  public async Task Read_ProjectReference_ListsItsPathAndTargetsIt()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string libPath = samples.PathOf("ProjectReferences/Lib/Lib.csproj");

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("ProjectReferences/App/App.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    Assert.Equal(new[] { libPath }, result.ProjectReferences);
    CodeLinkInfo help = Assert.Single(result.Links, link => link.Target.Key.Value == "M:Lib.Library.Help");
    Assert.Equal(libPath, help.Target.ProjectPath);
    Assert.Null(help.Target.PackageKey);
    Assert.DoesNotContain(result.Nodes, node => node.Key.Value.StartsWith("T:Lib.", StringComparison.Ordinal));
  }

  [Fact]
  public async Task Read_PackageCalls_GivesPackageWithTouchedNodesOnly()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();

    // When
    CodeReadResult result = await adapter.Read(samples.PathOf("PackageReferences/PackageReferences.csproj"), new RecordingProgress<CodeReadProgress>(), CancellationToken.None);

    // Then
    CodePackageInfo json = Assert.Single(result.Packages, package => package.Key == "newtonsoft.json@13.0.3");
    Assert.Equal("Newtonsoft.Json", json.Name);
    Assert.Equal("13.0.3", json.Version);
    Assert.False(json.IsPlatform);
    Assert.Equal(
      new[] { "M:Newtonsoft.Json.JsonConvert.SerializeObject(System.Object)", "N:Newtonsoft", "N:Newtonsoft.Json", "T:Newtonsoft.Json.JsonConvert" },
      json.Nodes.Select(node => node.Key.Value).OrderBy(key => key, StringComparer.Ordinal));
    CodeNodeInfo convert = Assert.Single(json.Nodes, node => node.Key.Value == "T:Newtonsoft.Json.JsonConvert");
    Assert.Equal(CodeKey.Parse("N:Newtonsoft.Json"), convert.NamespaceParent);

    CodePackageInfo console = Assert.Single(result.Packages, package => package.Name == "System.Console");
    Assert.True(console.IsPlatform);
    Assert.Contains(console.Nodes, node => node.Key.Value == "M:System.Console.WriteLine(System.String)");

    CodeLinkInfo serialize = Assert.Single(result.Links, link => link.Target.Key.Value.StartsWith("M:Newtonsoft.Json.JsonConvert.SerializeObject", StringComparison.Ordinal));
    Assert.Equal("newtonsoft.json@13.0.3", serialize.Target.PackageKey);
  }

  private static IReadOnlyList<string> CallTargetsFrom(CodeReadResult result, string sourceKey)
  {
    return TargetsFrom(result, CodeLinkKind.Calls, sourceKey);
  }

  private static IReadOnlyList<string> TargetsFrom(CodeReadResult result, CodeLinkKind kind, string sourceKey)
  {
    return result.Links
      .Where(link => link.Kind == kind && link.SourceKey.Value == sourceKey)
      .Select(link => link.Target.Key.Value)
      .ToList();
  }

  [Fact]
  public async Task Read_TwoProjectsAtOnce_GiveTheSameResultsAsOneAtATime()
  {
    // Given
    CSharpCodeAdapter adapter = new CSharpCodeAdapter();
    string first = samples.PathOf("Calls/Calls.csproj");
    string second = samples.PathOf("Inheritance/Inheritance.csproj");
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
