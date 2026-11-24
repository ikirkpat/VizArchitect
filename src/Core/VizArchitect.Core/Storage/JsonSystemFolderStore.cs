using System.Text.Json;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps a system folder as indented JSON: <c>system.json</c> at the root, and one
/// <c>components/&lt;id&gt;.json</c> per component that records its owner's ID.
/// </summary>
public sealed class JsonSystemFolderStore : ISystemFolderStore
{
  /// <summary>The version of the folder's file format this store writes.</summary>
  public const int FormatVersion = 1;

  private const string SystemFileName = "system.json";
  private const string ComponentsFolderName = "components";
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

    try
    {
      return SoftwareSystem.Restore(
        systemId,
        systemDocument.Name,
        systemDocument.Description,
        systemDocument.CodeLocation,
        systemDocument.LastRefreshedAt,
        components);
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
}
