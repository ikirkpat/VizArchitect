using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Flows;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class JsonSystemFolderStoreFlowTests
{
  private static readonly ItemId ShopId = ItemId.Parse("shop");
  private static readonly ItemId OrdersId = ItemId.Parse("orders");
  private static readonly ItemId ApiId = ItemId.Parse("api");
  private static readonly CodeOwner Api = CodeOwner.ForBuildUnit(OrdersId, ApiId);
  private static readonly CodeKey ServiceKey = CodeKey.Parse("T:Orders.Service");
  private static readonly CodeKey LoadKey = CodeKey.Parse("M:Orders.Service.Load");
  private static readonly CodeKey PlaceKey = CodeKey.Parse("M:Orders.Service.Place");
  private static readonly DateTimeOffset GeneratedAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
  private static readonly string CodeFile = Path.Combine("code", "orders.api.json");
  private static readonly string FlowsFolder = Path.Combine("flows", "orders.api");

  [Fact]
  public async Task Save_MemberWithFlow_WritesItsFlowToItsOwnFileUnderFlows()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());

    // Then
    string flowFile = Path.Combine(FlowsFolder, FlowFileNames.NameOf(PlaceKey));
    using JsonDocument flow = JsonDocument.Parse(File.ReadAllText(temp.PathOf(flowFile)));
    Assert.Equal(PlaceKey.Value, flow.RootElement.GetProperty("member").GetString());
    string?[] stepKeys = flow.RootElement.GetProperty("steps").EnumerateArray().Select(step => step.GetProperty("key").GetString()).ToArray();
    Assert.Equal(new[] { "0", "1" }, stepKeys);
    Assert.Single(Directory.GetFiles(temp.PathOf(FlowsFolder)));
  }

  [Fact]
  public async Task Save_MemberWithFlow_CodeFileHoldsNoFlowAndHasFlowFiles()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());

    // Then
    using JsonDocument code = JsonDocument.Parse(File.ReadAllText(temp.PathOf(CodeFile)));
    Assert.True(code.RootElement.GetProperty("hasFlowFiles").GetBoolean());
    Assert.False(code.RootElement.TryGetProperty("hasFlows", out _));
    Assert.All(code.RootElement.GetProperty("nodes").EnumerateArray(), node => Assert.False(node.TryGetProperty("flow", out _)));
  }

  [Fact]
  public async Task Save_AFlowThatUsesAnotherMember_NamesItAndHoldsNoCopyOfItsFlow()
  {
    // Given
    using TempFolder temp = new TempFolder();
    FlowStep loadExit = new FlowStep("0", FlowNodeKind.Exit, null, "return", null, 5);
    MethodFlow loadFlow = new MethodFlow(new[] { loadExit });
    SoftwareSystem system = ShopWithFlows(PlaceFlowUsingLoad(), loadFlow);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());

    // Then
    string placeFile = Path.Combine(FlowsFolder, FlowFileNames.NameOf(PlaceKey));
    using JsonDocument place = JsonDocument.Parse(File.ReadAllText(temp.PathOf(placeFile)));
    JsonElement useOfLoad = place.RootElement.GetProperty("steps")[0];
    Assert.Equal(LoadKey.Value, useOfLoad.GetProperty("uses").GetString());
    Assert.False(useOfLoad.TryGetProperty("branches", out _));
    Assert.DoesNotContain("\"return\"", File.ReadAllText(temp.PathOf(placeFile)));
    Assert.True(File.Exists(temp.PathOf(Path.Combine(FlowsFolder, FlowFileNames.NameOf(LoadKey)))));
  }

  [Fact]
  public async Task Save_GeneratedFiles_AreMinifiedWithoutEmptyValues()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    CodeNode convert = new CodeNode(CodeKey.Parse("T:Newtonsoft.Json.JsonConvert"), CodeNodeKind.Type, "«static class»", "JsonConvert", null, null);
    ExternalPackage package = new ExternalPackage("Newtonsoft.Json", "13.0.3", false, new[] { convert });
    system.SetExternalPackages(new[] { package });
    List<ItemRef> files = AllFilesWithApiCode();
    files.Add(ItemRef.ForExternalPackage(package.Key));
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, files, Array.Empty<ItemRef>());

    // Then
    string[] generatedFiles =
    {
      temp.PathOf(CodeFile),
      temp.PathOf(Path.Combine(FlowsFolder, FlowFileNames.NameOf(PlaceKey))),
      temp.PathOf(Path.Combine("external-packages", "newtonsoft.json@13.0.3.json")),
    };
    Assert.All(generatedFiles, file => AssertMinifiedWithoutEmptyValues(File.ReadAllText(file)));
  }

  [Fact]
  public async Task Save_FilesPeopleRead_StayIndented()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());

    // Then
    string[] readableFiles =
    {
      temp.PathOf("shop.vas"),
      temp.PathOf(Path.Combine("components", "orders.json")),
      temp.PathOf(Path.Combine("build-units", "orders.api.json")),
    };
    Assert.All(readableFiles, file => Assert.Contains("\n  \"", File.ReadAllText(file)));
  }

  [Fact]
  public async Task Save_RefreshWithoutAMembersFlow_DeletesItsStaleFlowFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());
    SetApiCode(system, null, null);

    // When
    await store.Save(system, temp.Places, new[] { ItemRef.ForBuildUnitCode(OrdersId, ApiId) }, Array.Empty<ItemRef>());

    // Then
    Assert.Empty(Directory.GetFiles(temp.PathOf(FlowsFolder)));
  }

  [Fact]
  public async Task Load_AFormat9CodeFileWithInlineFlows_OpensWithFlowsNotRefreshed()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteFormat9ShopWithAnInlineFlow(temp);
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    SoftwareSystem loaded = await store.Load(temp.Places);

    // Then
    BuildUnitCode code = loaded.Components[0].BuildUnits.Single(buildUnit => buildUnit.Id == ApiId).Code!;
    Assert.False(code.HasFlows);
    Assert.Null(loaded.FlowOf(Api, PlaceKey));
  }

  [Fact]
  public async Task Load_AFormat9Folder_MethodFlowSaysRefreshThisBuildUnit()
  {
    // Given
    using TempFolder temp = new TempFolder();
    WriteFormat9ShopWithAnInlineFlow(temp);
    ServiceCollection services = new ServiceCollection();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = temp.PathOf("code-locations.json");
      options.NoteAuthorFinder = new FixedNoteAuthorFinder();
    });
    using ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    IOpenSystem system = await sessions.Open(temp.PathOf("shop.vas"), null);
    CodeBoxRef place = CodeBoxRef.ForNode(CodeOwnerRef.ForBuildUnit(OrdersId, ApiId), PlaceKey);
    MethodFlowRequest request = new MethodFlowRequest(place, Array.Empty<string>(), Array.Empty<string>(), false, false);

    // When
    Exception refusal = Assert.ThrowsAny<Exception>(() => system.MethodFlowFor(request));

    // Then
    Assert.Equal(MethodFlowBuilder.NotRefreshedReason, refusal.Message);
  }

  [Fact]
  public async Task Load_AFlowFileNamedAfterAnotherMember_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());
    string rightName = FlowFileNames.NameOf(PlaceKey);
    string wrongName = "wrong-000000000000.json";
    File.Move(temp.PathOf(Path.Combine(FlowsFolder, rightName)), temp.PathOf(Path.Combine(FlowsFolder, wrongName)));

    // When
    SystemFolderException refusal = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains(wrongName, refusal.Message);
    Assert.Contains(rightName, refusal.Message);
  }

  [Fact]
  public async Task Load_AFlowFileForAMemberNotInTheBuildUnit_ThrowsNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());
    CodeKey goneKey = CodeKey.Parse("M:Orders.Service.Gone");
    string goneFile = FlowFileNames.NameOf(goneKey);
    File.WriteAllText(temp.PathOf(Path.Combine(FlowsFolder, goneFile)), $$"""{"member":"{{goneKey.Value}}"}""");

    // When
    SystemFolderException refusal = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains(goneFile, refusal.Message);
  }

  [Fact]
  public async Task Load_AFlowsFolderWithNoCodeFile_ThrowsNamingTheFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());
    File.Delete(temp.PathOf(CodeFile));

    // When
    SystemFolderException refusal = await Assert.ThrowsAsync<SystemFolderException>(() => store.Load(temp.Places));

    // Then
    Assert.Contains("orders.api", refusal.Message);
  }

  [Fact]
  public async Task Save_DeletingABuildUnitsCode_DeletesItsFlowsFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());

    // When
    await store.Save(system, temp.Places, Array.Empty<ItemRef>(), new[] { ItemRef.ForBuildUnitCode(OrdersId, ApiId) });

    // Then
    Assert.False(File.Exists(temp.PathOf(CodeFile)));
    Assert.False(Directory.Exists(temp.PathOf(FlowsFolder)));
  }

  [Fact]
  public async Task Save_ReIdingABuildUnit_MovesItsFlowsToTheNewFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    SoftwareSystem system = ShopWhereOnlyPlaceHasAFlow();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    await store.Save(system, temp.Places, AllFilesWithApiCode(), Array.Empty<ItemRef>());
    ItemId newId = ItemId.Parse("api2");
    EditBuildUnitChange change = new EditBuildUnitChange(OrdersId, ApiId, newId, "Orders API", null, null);
    change.ApplyTo(system);

    // When
    await store.Save(system, temp.Places, change.FilesToWrite, change.FilesToDelete);

    // Then
    string newFlowFile = Path.Combine("flows", "orders.api2", FlowFileNames.NameOf(PlaceKey));
    Assert.True(File.Exists(temp.PathOf(newFlowFile)));
    Assert.False(Directory.Exists(temp.PathOf(FlowsFolder)));
  }

  // A folder as format 9 wrote it: indented, with Place's flow inside its node in the code file.
  private static void WriteFormat9ShopWithAnInlineFlow(TempFolder temp)
  {
    Directory.CreateDirectory(temp.PathOf("components"));
    Directory.CreateDirectory(temp.PathOf("build-units"));
    Directory.CreateDirectory(temp.PathOf("code"));
    File.WriteAllText(temp.PathOf("shop.vas"), """{ "formatVersion": 9, "id": "shop", "name": "Shop" }""");
    File.WriteAllText(temp.PathOf(Path.Combine("components", "orders.json")), """{ "id": "orders", "name": "Orders", "systemId": "shop" }""");
    File.WriteAllText(temp.PathOf(Path.Combine("build-units", "orders.api.json")), """{ "id": "api", "name": "Orders API", "componentId": "orders" }""");
    File.WriteAllText(temp.PathOf(CodeFile), """
      {
        "componentId": "orders",
        "buildUnitId": "api",
        "lastGeneratedAt": "2026-12-03T10:00:00+00:00",
        "codeProblem": null,
        "nodes": [
          { "key": "T:Orders.Service", "kind": "type", "kindLabel": "«class»", "name": "Service", "namespaceParent": null, "folderParent": null, "flow": null },
          {
            "key": "M:Orders.Service.Place", "kind": "member", "kindLabel": "«method»", "name": "Place",
            "namespaceParent": "T:Orders.Service", "folderParent": "T:Orders.Service",
            "flow": { "steps": [ { "key": "0", "kind": "exit", "text": "return", "line": 10, "branches": [] } ] }
          }
        ],
        "links": [],
        "hasFlows": true
      }
      """);
  }

  private static void AssertMinifiedWithoutEmptyValues(string json)
  {
    Assert.DoesNotContain("\n", json);
    Assert.DoesNotContain("null", json);
    Assert.DoesNotContain("[]", json);
  }

  // Place uses Load, then decides; Load has no flow.
  private static SoftwareSystem ShopWhereOnlyPlaceHasAFlow()
  {
    return ShopWithFlows(PlaceFlowUsingLoad(), null);
  }

  private static MethodFlow PlaceFlowUsingLoad()
  {
    LinkEnd loadEnd = LinkEnd.ForCode(ItemKind.Member, Api, LoadKey);
    FlowStep exit = new FlowStep("1.0.0", FlowNodeKind.Exit, null, "throw", null, 12);
    FlowBranch failed = new FlowBranch("failed", new[] { exit });
    FlowBranch otherwise = new FlowBranch("else", Array.Empty<FlowStep>());
    FlowStep decision = new FlowStep("1", FlowNodeKind.Decision, null, "failed", null, 11, new[] { failed, otherwise });
    FlowStep useOfLoad = FlowStep.ForMemberUse("0", loadEnd, 10);
    return new MethodFlow(new[] { useOfLoad, decision });
  }

  private static SoftwareSystem ShopWithFlows(MethodFlow? placeFlow, MethodFlow? loadFlow)
  {
    SoftwareSystem system = new SoftwareSystem(ShopId, "Shop", null);
    system.AddComponent(OrdersId, "Orders", null);
    system.AddBuildUnit(OrdersId, ApiId, "Orders API", null, null);
    SetApiCode(system, placeFlow, loadFlow);
    return system;
  }

  private static void SetApiCode(SoftwareSystem system, MethodFlow? placeFlow, MethodFlow? loadFlow)
  {
    CodeNode service = new CodeNode(ServiceKey, CodeNodeKind.Type, "«class»", "Service", null, null);
    CodeNode load = new CodeNode(LoadKey, CodeNodeKind.Member, "«method»", "Load", ServiceKey, ServiceKey, flow: loadFlow);
    CodeNode place = new CodeNode(PlaceKey, CodeNodeKind.Member, "«method»", "Place", ServiceKey, ServiceKey, flow: placeFlow);
    BuildUnitCode code = new BuildUnitCode(GeneratedAt, null, new[] { service, load, place }, Array.Empty<Integration>(), true);
    system.SetBuildUnitCode(OrdersId, ApiId, code);
  }

  private static List<ItemRef> AllFilesWithApiCode()
  {
    return new List<ItemRef>
    {
      ItemRef.TheSystem,
      ItemRef.ForComponent(OrdersId),
      ItemRef.ForBuildUnit(OrdersId, ApiId),
      ItemRef.ForBuildUnitCode(OrdersId, ApiId),
    };
  }
}
