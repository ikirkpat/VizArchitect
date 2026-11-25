using System.Text.Json;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps a system folder as indented JSON: <c>system.json</c> at the root, one
/// <c>components/&lt;id&gt;.json</c> per component that records its owner's ID, and one
/// <c>build-units/&lt;component-id&gt;.&lt;id&gt;.json</c> per build unit that records its owner
/// component's ID and the links that start at it.
/// </summary>
/// <remarks>
/// A build unit's ID is unique only within its component, so its file name also carries the
/// component's ID. IDs can't hold a <c>.</c>, so the two parts never run together.
/// </remarks>
public sealed class JsonSystemFolderStore : ISystemFolderStore
{
  /// <summary>The version of the folder's file format this store writes.</summary>
  public const int FormatVersion = 3;

  private const string SystemFileName = "system.json";
  private const string ComponentsFolderName = "components";
  private const string BuildUnitsFolderName = "build-units";
  private const string BuildUnitFileNameSeparator = ".";
  private const string ItemFileExtension = ".json";

  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
  };

  /// <inheritdoc />
  public FolderCheck CheckFolder(string folderPath)
  {
    if (!Directory.Exists(folderPath))
    {
      return FolderCheck.Usable();
    }

    if (File.Exists(Path.Combine(folderPath, SystemFileName)))
    {
      return FolderCheck.NotUsable("This folder already holds a system. Choose an empty folder or a new one.");
    }

    if (Directory.EnumerateFileSystemEntries(folderPath).Any())
    {
      return FolderCheck.NotUsable("This folder isn't empty. Choose an empty folder or a new one.");
    }

    return FolderCheck.Usable();
  }

  /// <inheritdoc />
  public async Task<SoftwareSystem> Load(string folderPath)
  {
    string systemFilePath = Path.Combine(folderPath, SystemFileName);
    if (!File.Exists(systemFilePath))
    {
      throw new SystemFolderException($"This folder isn't a system folder: it has no {SystemFileName}.");
    }

    SystemFileDocument systemDocument = await ReadDocument<SystemFileDocument>(systemFilePath);
    if (systemDocument.FormatVersion > FormatVersion)
    {
      throw new SystemFolderException("This system was saved by a newer version of VizArchitect. Update the app to open it.");
    }

    ItemId systemId = ParseId(systemDocument.Id, systemFilePath);
    List<Component> components = await LoadComponents(folderPath, systemId);
    List<Integration> integrations = new List<Integration>();
    components = await AddBuildUnits(folderPath, components, integrations);

    try
    {
      return SoftwareSystem.Restore(
        systemId,
        systemDocument.Name,
        systemDocument.Description,
        systemDocument.CodeLocation,
        systemDocument.LastRefreshedAt,
        components,
        integrations);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"The system in this folder can't be opened: {exception.Message}", exception);
    }
  }

  /// <inheritdoc />
  public async Task Save(
    SoftwareSystem system,
    string folderPath,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    Directory.CreateDirectory(folderPath);
    Directory.CreateDirectory(Path.Combine(folderPath, ComponentsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, BuildUnitsFolderName));

    foreach (ItemRef item in filesToDelete)
    {
      File.Delete(FilePathOf(folderPath, item));
    }

    foreach (ItemRef item in filesToWrite)
    {
      string json = SerializeItem(system, item);
      await SafeFileWriter.Write(FilePathOf(folderPath, item), json);
    }
  }

  private static async Task<List<Component>> LoadComponents(string folderPath, ItemId systemId)
  {
    List<Component> components = new List<Component>();
    string componentsFolder = Path.Combine(folderPath, ComponentsFolderName);
    if (!Directory.Exists(componentsFolder))
    {
      return components;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(componentsFolder, searchPattern))
    {
      ComponentFileDocument document = await ReadDocument<ComponentFileDocument>(filePath);
      ItemId componentId = ParseId(document.Id, filePath);
      ItemId ownerId = ParseId(document.SystemId, filePath);
      if (ownerId != systemId)
      {
        throw new SystemFolderException($"{Path.GetFileName(filePath)} belongs to another system, \"{ownerId}\".");
      }

      components.Add(new Component(componentId, document.Name, document.Description, ownerId));
    }

    return components;
  }

  // Reads every build unit file into its component, and the links each holds into integrations.
  private static async Task<List<Component>> AddBuildUnits(
    string folderPath,
    List<Component> components,
    List<Integration> integrations)
  {
    string buildUnitsFolder = Path.Combine(folderPath, BuildUnitsFolderName);
    if (!Directory.Exists(buildUnitsFolder))
    {
      return components;
    }

    Dictionary<ItemId, List<BuildUnit>> buildUnitsByComponent = components.ToDictionary(
      component => component.Id,
      component => new List<BuildUnit>());

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(buildUnitsFolder, searchPattern))
    {
      BuildUnitFileDocument document = await ReadDocument<BuildUnitFileDocument>(filePath);
      BuildUnit buildUnit = LoadBuildUnit(document, filePath);
      integrations.AddRange(LoadIntegrations(document, buildUnit, filePath));
      if (!buildUnitsByComponent.TryGetValue(buildUnit.ComponentId, out List<BuildUnit>? buildUnits))
      {
        throw new SystemFolderException($"{Path.GetFileName(filePath)} belongs to a component that isn't in this system, \"{buildUnit.ComponentId}\".");
      }

      buildUnits.Add(buildUnit);
    }

    return components
      .Select(component => component.WithBuildUnits(buildUnitsByComponent[component.Id]))
      .ToList();
  }

  private static BuildUnit LoadBuildUnit(BuildUnitFileDocument document, string filePath)
  {
    ItemId buildUnitId = ParseId(document.Id, filePath);
    ItemId componentId = ParseId(document.ComponentId, filePath);
    CodePath? codePath = ParseCodePath(document.CodePath, filePath);

    string expectedFileName = BuildUnitFileName(componentId, buildUnitId);
    if (Path.GetFileName(filePath) != expectedFileName)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} holds the build unit \"{buildUnitId}\" of \"{componentId}\", so it should be named {expectedFileName}.");
    }

    return new BuildUnit(buildUnitId, document.Name, document.Description, codePath, componentId);
  }

  private static IEnumerable<Integration> LoadIntegrations(BuildUnitFileDocument document, BuildUnit source, string filePath)
  {
    BuildUnitRef sourceRef = new BuildUnitRef(source.ComponentId, source.Id);
    IReadOnlyList<IntegrationFileDocument> saved = document.Integrations ?? Array.Empty<IntegrationFileDocument>();
    foreach (IntegrationFileDocument link in saved)
    {
      ItemId targetComponentId = ParseId(link.TargetComponentId, filePath);
      ItemId targetBuildUnitId = ParseId(link.TargetBuildUnitId, filePath);
      BuildUnitRef target = new BuildUnitRef(targetComponentId, targetBuildUnitId);
      ItemId sourcePoint = ParseId(link.SourcePoint, filePath);
      ItemId targetPoint = ParseId(link.TargetPoint, filePath);
      ItemId pattern = ParseId(link.Pattern, filePath);

      yield return new Integration(sourceRef, sourcePoint, target, targetPoint, pattern);
    }
  }

  private static CodePath? ParseCodePath(string? text, string filePath)
  {
    if (text is null)
    {
      return null;
    }

    try
    {
      return CodePath.Parse(text);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad code path: {exception.Message}", exception);
    }
  }

  private static string BuildUnitFileName(ItemId componentId, ItemId buildUnitId)
  {
    return componentId.Value + BuildUnitFileNameSeparator + buildUnitId.Value + ItemFileExtension;
  }

  private static async Task<T> ReadDocument<T>(string filePath)
  {
    string fileName = Path.GetFileName(filePath);

    try
    {
      string json = await File.ReadAllTextAsync(filePath);
      return JsonSerializer.Deserialize<T>(json, JsonOptions)
        ?? throw new SystemFolderException($"{fileName} is empty.");
    }
    catch (JsonException exception)
    {
      throw new SystemFolderException($"{fileName} can't be read: {exception.Message}", exception);
    }
  }

  private static ItemId ParseId(string text, string filePath)
  {
    try
    {
      return ItemId.Parse(text);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad ID: {exception.Message}", exception);
    }
  }

  private static string FilePathOf(string folderPath, ItemRef item)
  {
    if (item.IsSystem)
    {
      return Path.Combine(folderPath, SystemFileName);
    }

    if (item.IsBuildUnit)
    {
      string buildUnitFileName = BuildUnitFileName(item.ComponentId!, item.BuildUnitId!);
      return Path.Combine(folderPath, BuildUnitsFolderName, buildUnitFileName);
    }

    string fileName = item.ComponentId!.Value + ItemFileExtension;
    return Path.Combine(folderPath, ComponentsFolderName, fileName);
  }

  private static string SerializeItem(SoftwareSystem system, ItemRef item)
  {
    if (item.IsSystem)
    {
      return SerializeSystem(system);
    }

    Component component = system.Components.Single(candidate => candidate.Id == item.ComponentId);
    if (item.IsBuildUnit)
    {
      BuildUnit buildUnit = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
      return SerializeBuildUnit(buildUnit, system.Integrations);
    }

    return SerializeComponent(component);
  }

  private static string SerializeSystem(SoftwareSystem system)
  {
    SystemFileDocument document = new SystemFileDocument(
      FormatVersion,
      system.Id.Value,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      system.LastRefreshedAt);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static string SerializeComponent(Component component)
  {
    ComponentFileDocument document = new ComponentFileDocument(
      component.Id.Value,
      component.Name,
      component.Description,
      component.SystemId.Value);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static string SerializeBuildUnit(BuildUnit buildUnit, IReadOnlyList<Integration> integrations)
  {
    BuildUnitRef self = new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id);
    List<IntegrationFileDocument> outgoing = integrations
      .Where(integration => integration.Source == self)
      .Select(ToDocument)
      .ToList();

    BuildUnitFileDocument document = new BuildUnitFileDocument(
      buildUnit.Id.Value,
      buildUnit.Name,
      buildUnit.Description,
      buildUnit.CodePath?.Value,
      buildUnit.ComponentId.Value,
      outgoing);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static IntegrationFileDocument ToDocument(Integration integration)
  {
    return new IntegrationFileDocument(
      integration.SourcePointId.Value,
      integration.Target.ComponentId.Value,
      integration.Target.BuildUnitId.Value,
      integration.TargetPointId.Value,
      integration.PatternId.Value);
  }
}
