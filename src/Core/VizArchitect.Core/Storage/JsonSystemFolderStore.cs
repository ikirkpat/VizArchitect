using System.Text.Json;
using System.Text.Json.Serialization;
using VizArchitect.Core.Api;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps a system folder as indented JSON: its system file, <c>&lt;system-id&gt;.vas</c>, at the root, which records the links
/// that start at the open system, one <c>components/&lt;id&gt;.json</c> per component that records
/// its owner's ID, one <c>build-units/&lt;component-id&gt;.&lt;id&gt;.json</c> per build unit that
/// records its owner component's ID and the links that start at it, one
/// <c>external-systems/&lt;id&gt;.json</c> per external system that records its owner's ID and the
/// links that start at it, one <c>code/&lt;component-id&gt;.&lt;id&gt;.json</c> per build unit whose
/// code was generated, and one <c>external-packages/&lt;name&gt;@&lt;version&gt;.json</c> per
/// external package.
/// </summary>
/// <remarks>
/// A build unit's ID is unique only within its component, so its file name also carries the
/// component's ID. IDs can't hold a <c>.</c>, so the two parts never run together.
/// </remarks>
public sealed class JsonSystemFolderStore : ISystemFolderStore
{
  /// <summary>The version of the folder's file format this store writes.</summary>
  public const int FormatVersion = 9;

  /// <summary>
  /// The edit lock file in the root of a system folder. It isn't part of the system: the store
  /// leaves it out of stamps and of the check for an empty folder.
  /// </summary>
  public const string EditLockFileName = ".vizarchitect.lock";

  /// <summary>Why a folder with no system file can't be opened.</summary>
  public const string NoSystemFileMessage = $"This folder isn't a system folder: it has no {SystemFileExtension} system file.";

  /// <summary>Why a folder with several system files can't be opened; <c>{0}</c> is their names.</summary>
  public const string SeveralSystemFilesMessageFormat =
    $"This folder holds more than one {SystemFileExtension} system file ({{0}}), so it can't be opened. Keep only the system's own file.";

  /// <summary>Why a folder that isn't there can't be opened; <c>{0}</c> is its path.</summary>
  public const string NoFolderMessageFormat = "There's no folder {0}.";

  /// <summary>Why a file without the system file extension can't be opened; <c>{0}</c> is its name.</summary>
  public const string NotASystemFileMessageFormat = $"{{0}} isn't a system file: system files end in {SystemFileExtension}.";

  /// <summary>Why a system file that isn't there can't be opened; <c>{0}</c> is its path.</summary>
  public const string NoSuchSystemFileMessageFormat = "There's no system file {0}.";

  /// <summary>Why a file without the plan file extension can't be opened as a plan; <c>{0}</c> is its name.</summary>
  public const string NotAPlanFileMessageFormat = $"{{0}} isn't a plan file: plan files end in {PlanFileExtension}.";

  /// <summary>Why a plan file that isn't there can't be opened; <c>{0}</c> is its path.</summary>
  public const string NoSuchPlanFileMessageFormat = "There's no plan file {0}.";

  /// <summary>Why a plan file that names no system file can't be opened; <c>{0}</c> is its name.</summary>
  public const string PlanNamesNoSystemFileMessageFormat = "{0} doesn't say which system file it belongs to.";

  /// <summary>The message when a plan is copied onto a file that's there; {0} is the file.</summary>
  public const string PlanFileAlreadyThereMessageFormat = "There's already a file at {0}. Overwrite it to replace it.";

  private const char StampPathSeparator = '/';

  private const string SystemFileExtension = SystemFileFormat.Extension;
  private const string ComponentsFolderName = "components";
  private const string BuildUnitsFolderName = "build-units";
  private const string ExternalSystemsFolderName = "external-systems";
  private const string CodeFolderName = "code";
  private const string ExternalPackagesFolderName = "external-packages";
  private const string PlansFolderName = PlanPlace.PlansFolderName;
  private const string PackageGroupsFolderName = "package-groups";
  private const string BuildUnitFileNameSeparator = ".";
  private const string ItemFileExtension = ".json";
  private const string PlanFileExtension = PlanFileFormat.Extension;
  private const char PointerSeparator = '/';

  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
  };

  /// <inheritdoc />
  public FolderCheck CheckFolder(string folderPath)
  {
    if (!Directory.Exists(folderPath))
    {
      return FolderCheck.Usable();
    }

    bool hasSystemFile = SystemFilesIn(folderPath).Count > 0;
    if (hasSystemFile)
    {
      return FolderCheck.NotUsable("This folder already holds a system. Choose an empty folder or a new one.");
    }

    bool hasOtherEntries = Directory
      .EnumerateFileSystemEntries(folderPath)
      .Any(entry => Path.GetFileName(entry) != EditLockFileName);

    if (hasOtherEntries)
    {
      return FolderCheck.NotUsable("This folder isn't empty. Choose an empty folder or a new one.");
    }

    return FolderCheck.Usable();
  }

  /// <inheritdoc />
  public string SystemFileIn(string folderPath)
  {
    if (!Directory.Exists(folderPath))
    {
      throw new SystemFolderException(string.Format(NoFolderMessageFormat, folderPath));
    }

    List<string> systemFiles = SystemFilesIn(folderPath);
    if (systemFiles.Count == 0)
    {
      throw new SystemFolderException(NoSystemFileMessage);
    }

    if (systemFiles.Count > 1)
    {
      string names = string.Join(", ", systemFiles.Select(Path.GetFileName));
      throw new SystemFolderException(string.Format(SeveralSystemFilesMessageFormat, names));
    }

    return systemFiles[0];
  }

  /// <inheritdoc />
  public string FolderOf(string systemFilePath)
  {
    string fullPath = Path.GetFullPath(systemFilePath);
    if (!HasSystemFileExtension(fullPath))
    {
      string fileName = Path.GetFileName(fullPath);
      throw new SystemFolderException(string.Format(NotASystemFileMessageFormat, fileName));
    }

    if (!File.Exists(fullPath))
    {
      throw new SystemFolderException(string.Format(NoSuchSystemFileMessageFormat, systemFilePath));
    }

    // The file is there, so the folder's only system file can be no other: this throws when it
    // has company.
    string folderPath = Path.GetDirectoryName(fullPath)!;
    SystemFileIn(folderPath);
    return folderPath;
  }

  /// <inheritdoc />
  public async Task<string> SystemNameIn(string folderPath)
  {
    string systemFilePath = SystemFileIn(folderPath);
    SystemFileDocument systemDocument = await ReadDocument<SystemFileDocument>(systemFilePath);
    return systemDocument.Name;
  }

  /// <inheritdoc />
  public FolderStamp StampOf(string folderPath, IReadOnlyCollection<string> planFiles)
  {
    IEnumerable<FolderStampEntry> folderFiles = Enumerable.Empty<FolderStampEntry>();
    if (Directory.Exists(folderPath))
    {
      folderFiles = Directory
        .EnumerateFiles(folderPath, "*", SearchOption.AllDirectories)
        .Where(filePath => IsSystemFile(folderPath, filePath))
        .Select(filePath => StampEntryOf(folderPath, filePath));
    }

    IEnumerable<FolderStampEntry> outsideFiles = planFiles
      .Where(File.Exists)
      .Select(PlanFileStampEntryOf);

    return FolderStamp.Of(folderFiles.Concat(outsideFiles));
  }

  /// <inheritdoc />
  public async Task<SoftwareSystem> Load(string folderPath)
  {
    string systemFilePath = SystemFileIn(folderPath);
    SystemFileDocument systemDocument = await ReadDocument<SystemFileDocument>(systemFilePath);
    if (systemDocument.FormatVersion > FormatVersion)
    {
      throw new SystemFolderException("This system was saved by a newer version of VizArchitect. Update the app to open it.");
    }

    ItemId systemId = ParseId(systemDocument.Id, systemFilePath);
    List<Component> components = await LoadComponents(folderPath, systemId);
    List<Integration> integrations = new List<Integration>();
    components = await AddBuildUnits(folderPath, components, integrations);
    components = await AddCode(folderPath, components);
    List<ExternalPackage> externalPackages = await LoadExternalPackages(folderPath);
    List<SavedExternalSystem> savedExternalSystems = await LoadExternalSystems(folderPath, systemId);
    integrations.AddRange(LoadLinksBetweenSystems(systemDocument, systemFilePath, systemId, savedExternalSystems));
    List<ExternalSystem> externalSystems = savedExternalSystems.Select(saved => saved.ExternalSystem).ToList();
    List<Plan> plans = await LoadPlans(folderPath);
    List<PackageGroup> packageGroups = await LoadPackageGroups(folderPath);

    try
    {
      return SoftwareSystem.Restore(
        systemId,
        systemDocument.Name,
        systemDocument.Description,
        systemDocument.CodeLocation,
        systemDocument.LastRefreshedAt,
        components,
        integrations,
        externalSystems,
        externalPackages,
        systemDocument.CodeGrouping,
        plans,
        packageGroups);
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
    Directory.CreateDirectory(Path.Combine(folderPath, ExternalSystemsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, CodeFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, ExternalPackagesFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, PlansFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, PackageGroupsFolderName));

    foreach (ItemRef item in filesToDelete)
    {
      File.Delete(FilePathOf(folderPath, system, item));
    }

    foreach (ItemRef item in filesToWrite)
    {
      await WriteItem(system, folderPath, item);
    }

    if (!filesToWrite.Contains(ItemRef.TheSystem))
    {
      return;
    }

    string systemFilePath = FilePathOf(folderPath, system, ItemRef.TheSystem);
    bool isRenamed = ClearOtherSystemFiles(folderPath, systemFilePath);
    if (isRenamed)
    {
      await RewritePlanFiles(system, folderPath, filesToWrite);
    }
  }

  /// <inheritdoc />
  public async Task<SavedPlanFile> PlanFileOf(string planFilePath)
  {
    string fullPath = Path.GetFullPath(planFilePath);
    string fileName = Path.GetFileName(fullPath);
    RequirePlanFile(fullPath, planFilePath);

    PlanFileDocument document = await ReadDocument<PlanFileDocument>(fullPath);
    ItemId planId = ParseId(document.Id, fullPath);
    if (string.IsNullOrWhiteSpace(document.SystemFile))
    {
      throw new SystemFolderException(string.Format(PlanNamesNoSystemFileMessageFormat, fileName));
    }

    string planFolder = Path.GetDirectoryName(fullPath)!;
    string systemFilePath = Path.GetFullPath(Path.Combine(planFolder, document.SystemFile));
    bool isSystemFileFound = File.Exists(systemFilePath);

    return new SavedPlanFile(systemFilePath, planId, document.Title, isSystemFileFound);
  }

  /// <inheritdoc />
  public async Task CopyPlanFile(string sourcePlanFile, string targetPlanFile, bool overwrite)
  {
    string targetPath = Path.GetFullPath(targetPlanFile);
    if (File.Exists(targetPath) && !overwrite)
    {
      throw new DomainRuleException(string.Format(PlanFileAlreadyThereMessageFormat, targetPath));
    }

    SavedPlanFile source = await PlanFileOf(sourcePlanFile);
    string sourcePath = Path.GetFullPath(sourcePlanFile);
    PlanFileDocument document = await ReadDocument<PlanFileDocument>(sourcePath);

    string targetFolder = Path.GetDirectoryName(targetPath)!;
    Directory.CreateDirectory(targetFolder);
    string systemFile = PointerFrom(targetFolder, source.SystemFilePath);
    PlanFileDocument copy = document with { SystemFile = systemFile };

    string json = JsonSerializer.Serialize(copy, JsonOptions);
    await SafeFileWriter.Write(targetPath, json);
  }

  /// <inheritdoc />
  public async Task<IReadOnlyDictionary<string, ItemId>> PlanIdsIn(string plansFolder)
  {
    Dictionary<string, ItemId> planIds = new Dictionary<string, ItemId>();
    if (!Directory.Exists(plansFolder))
    {
      return planIds;
    }

    string searchPattern = "*" + PlanFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(plansFolder, searchPattern))
    {
      PlanFileDocument document = await ReadDocument<PlanFileDocument>(filePath);
      string fullPath = Path.GetFullPath(filePath);
      planIds[fullPath] = ParseId(document.Id, filePath);
    }

    return planIds;
  }

  /// <inheritdoc />
  public async Task<Plan> LoadPlanFile(string planFilePath)
  {
    string fullPath = Path.GetFullPath(planFilePath);
    RequirePlanFile(fullPath, planFilePath);

    PlanFileDocument document = await ReadDocument<PlanFileDocument>(fullPath);
    ItemId planId = ParseId(document.Id, fullPath);
    PlanPlace place = PlanPlace.AtFile(fullPath);
    return PlanOf(document, planId, place, fullPath);
  }

  private static void RequirePlanFile(string fullPath, string givenPath)
  {
    if (!PlanFileFormat.IsPlanFile(fullPath))
    {
      string fileName = Path.GetFileName(fullPath);
      throw new SystemFolderException(string.Format(NotAPlanFileMessageFormat, fileName));
    }

    if (!File.Exists(fullPath))
    {
      throw new SystemFolderException(string.Format(NoSuchPlanFileMessageFormat, givenPath));
    }
  }

  // A new system ID renames the system file, so every plan file is rewritten to name the new one,
  // wherever it is.
  private static async Task RewritePlanFiles(SoftwareSystem system, string folderPath, IReadOnlyCollection<ItemRef> written)
  {
    IEnumerable<ItemRef> planFiles = system.Plans
      .Select(plan => ItemRef.ForPlan(plan.Place))
      .Where(planFile => !written.Contains(planFile));

    foreach (ItemRef planFile in planFiles)
    {
      await WriteItem(system, folderPath, planFile);
    }
  }

  // Deletes every system file but the one just written, so the folder is left with one, named
  // after the system's ID. It runs after the write, so a save that stops part-way never leaves
  // the folder without a system file. Names are compared ignoring case: where the disk ignores
  // case too, the write keeps an existing file's spelling, and that file must not be deleted.
  // Says whether any was deleted, which means the system file was renamed.
  private static bool ClearOtherSystemFiles(string folderPath, string keptPath)
  {
    List<string> otherSystemFiles = SystemFilesIn(folderPath)
      .Where(filePath => !filePath.Equals(keptPath, StringComparison.OrdinalIgnoreCase))
      .ToList();

    foreach (string filePath in otherSystemFiles)
    {
      File.Delete(filePath);
    }

    return otherSystemFiles.Count > 0;
  }

  // The system files at the folder's top, in name order.
  private static List<string> SystemFilesIn(string folderPath)
  {
    return Directory
      .EnumerateFiles(folderPath)
      .Where(HasSystemFileExtension)
      .Order(StringComparer.Ordinal)
      .ToList();
  }

  private static bool HasSystemFileExtension(string filePath)
  {
    string extension = Path.GetExtension(filePath);
    return extension.Equals(SystemFileExtension, StringComparison.OrdinalIgnoreCase);
  }

  private static bool IsSystemFile(string folderPath, string filePath)
  {
    string relativePath = Path.GetRelativePath(folderPath, filePath);
    if (relativePath == EditLockFileName)
    {
      return false;
    }

    return !filePath.EndsWith(SafeFileWriter.TemporarySuffix, StringComparison.Ordinal);
  }

  // A plan file outside the folder is named by its full path, so it can't match a file inside.
  private static FolderStampEntry PlanFileStampEntryOf(string planFilePath)
  {
    FileInfo file = new FileInfo(planFilePath);
    string fullPath = file.FullName.Replace(Path.DirectorySeparatorChar, StampPathSeparator);
    return new FolderStampEntry(fullPath, file.Length, file.LastWriteTimeUtc);
  }

  private static FolderStampEntry StampEntryOf(string folderPath, string filePath)
  {
    FileInfo file = new FileInfo(filePath);
    string systemPath = Path.GetRelativePath(folderPath, filePath);
    string relativePath = systemPath.Replace(Path.DirectorySeparatorChar, StampPathSeparator);
    return new FolderStampEntry(relativePath, file.Length, file.LastWriteTimeUtc);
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
    ItemId? languageAdapterId = ParseOptionalId(document.LanguageAdapter, filePath);

    string expectedFileName = BuildUnitFileName(componentId, buildUnitId);
    if (Path.GetFileName(filePath) != expectedFileName)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} holds the build unit \"{buildUnitId}\" of \"{componentId}\", so it should be named {expectedFileName}.");
    }

    return new BuildUnit(buildUnitId, document.Name, document.Description, codePath, componentId, languageAdapterId);
  }

  private static IEnumerable<Integration> LoadIntegrations(BuildUnitFileDocument document, BuildUnit source, string filePath)
  {
    LinkEnd sourceEnd = LinkEnd.ForBuildUnit(source.ComponentId, source.Id);
    IReadOnlyList<IntegrationFileDocument> saved = document.Integrations ?? Array.Empty<IntegrationFileDocument>();
    foreach (IntegrationFileDocument link in saved)
    {
      ItemId targetComponentId = ParseId(link.TargetComponentId, filePath);
      ItemId targetBuildUnitId = ParseId(link.TargetBuildUnitId, filePath);
      LinkEnd target = LinkEnd.ForBuildUnit(targetComponentId, targetBuildUnitId);
      ItemId sourcePoint = ParseId(link.SourcePoint, filePath);
      ItemId targetPoint = ParseId(link.TargetPoint, filePath);
      ItemId pattern = ParseId(link.Pattern, filePath);

      yield return new Integration(sourceEnd, sourcePoint, target, targetPoint, pattern, link.FromCode);
    }
  }

  // Reads every code file into its build unit. A code file whose build unit isn't in the system,
  // or whose name doesn't match it, is refused.
  private static async Task<List<Component>> AddCode(string folderPath, List<Component> components)
  {
    string codeFolder = Path.Combine(folderPath, CodeFolderName);
    if (!Directory.Exists(codeFolder))
    {
      return components;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(codeFolder, searchPattern))
    {
      BuildUnitCodeFileDocument document = await ReadDocument<BuildUnitCodeFileDocument>(filePath);
      components = WithCodeFrom(document, components, filePath);
    }

    return components;
  }

  private static List<Component> WithCodeFrom(BuildUnitCodeFileDocument document, List<Component> components, string filePath)
  {
    ItemId componentId = ParseId(document.ComponentId, filePath);
    ItemId buildUnitId = ParseId(document.BuildUnitId, filePath);
    string fileName = Path.GetFileName(filePath);
    string expectedFileName = BuildUnitFileName(componentId, buildUnitId);
    if (fileName != expectedFileName)
    {
      throw new SystemFolderException($"{fileName} holds the code of \"{buildUnitId}\" in \"{componentId}\", so it should be named {expectedFileName}.");
    }

    Component? component = components.FirstOrDefault(candidate => candidate.Id == componentId);
    BuildUnit? buildUnit = component?.BuildUnits.FirstOrDefault(candidate => candidate.Id == buildUnitId);
    if (component is null || buildUnit is null)
    {
      throw new SystemFolderException($"{fileName} holds the code of a build unit that isn't in this system, \"{buildUnitId}\" in \"{componentId}\".");
    }

    CodeOwner owner = CodeOwner.ForBuildUnit(componentId, buildUnitId);
    BuildUnitCode code = CodeFiles.FromDocument(document, owner, filePath);
    List<BuildUnit> buildUnits = component.BuildUnits
      .Select(candidate => candidate.Id == buildUnitId ? candidate.WithCode(code) : candidate)
      .ToList();

    return components
      .Select(candidate => candidate.Id == componentId ? candidate.WithBuildUnits(buildUnits) : candidate)
      .ToList();
  }

  // Reads every external package file. A file named after another package is refused.
  private static async Task<List<ExternalPackage>> LoadExternalPackages(string folderPath)
  {
    List<ExternalPackage> packages = new List<ExternalPackage>();
    string packagesFolder = Path.Combine(folderPath, ExternalPackagesFolderName);
    if (!Directory.Exists(packagesFolder))
    {
      return packages;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(packagesFolder, searchPattern))
    {
      ExternalPackageFileDocument document = await ReadDocument<ExternalPackageFileDocument>(filePath);
      ExternalPackage package = CodeFiles.FromDocument(document, filePath);
      string fileName = Path.GetFileName(filePath);
      string expectedFileName = package.Key + ItemFileExtension;
      if (fileName != expectedFileName)
      {
        throw new SystemFolderException($"{fileName} holds the package \"{package.Name}\" {package.Version}, so it should be named {expectedFileName}.");
      }

      packages.Add(package);
    }

    return packages;
  }

  // Reads every plan file in the plans folder, whatever it's named.
  private static async Task<List<Plan>> LoadPlans(string folderPath)
  {
    List<Plan> plans = new List<Plan>();
    string plansFolder = Path.Combine(folderPath, PlansFolderName);
    if (!Directory.Exists(plansFolder))
    {
      return plans;
    }

    string searchPattern = "*" + PlanFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(plansFolder, searchPattern))
    {
      PlanFileDocument document = await ReadDocument<PlanFileDocument>(filePath);
      ItemId planId = ParseId(document.Id, filePath);
      string fileName = Path.GetFileName(filePath);
      PlanPlace place = PlanPlace.InPlansFolder(fileName);

      plans.Add(PlanOf(document, planId, place, filePath));
    }

    return plans.OrderBy(plan => plan.CreatedAt).ToList();
  }

  // Reads every package group file. A file named after another group is refused.
  private static async Task<List<PackageGroup>> LoadPackageGroups(string folderPath)
  {
    List<PackageGroup> groups = new List<PackageGroup>();
    string groupsFolder = Path.Combine(folderPath, PackageGroupsFolderName);
    if (!Directory.Exists(groupsFolder))
    {
      return groups;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(groupsFolder, searchPattern))
    {
      PackageGroupFileDocument document = await ReadDocument<PackageGroupFileDocument>(filePath);
      PackageGroup group = PackageGroupOf(document, filePath);
      string fileName = Path.GetFileName(filePath);
      string expectedFileName = group.Id.Value + ItemFileExtension;
      if (fileName != expectedFileName)
      {
        throw new SystemFolderException($"{fileName} holds the package group \"{group.Id}\", so it should be named {expectedFileName}.");
      }

      groups.Add(group);
    }

    return groups.OrderBy(group => group.Id.Value, StringComparer.Ordinal).ToList();
  }

  private static async Task<List<SavedExternalSystem>> LoadExternalSystems(string folderPath, ItemId systemId)
  {
    List<SavedExternalSystem> saved = new List<SavedExternalSystem>();
    string externalSystemsFolder = Path.Combine(folderPath, ExternalSystemsFolderName);
    if (!Directory.Exists(externalSystemsFolder))
    {
      return saved;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(externalSystemsFolder, searchPattern))
    {
      ExternalSystemFileDocument document = await ReadDocument<ExternalSystemFileDocument>(filePath);
      ExternalSystem externalSystem = LoadExternalSystem(document, systemId, filePath);
      IReadOnlyList<SystemLinkFileDocument> links = document.Integrations ?? Array.Empty<SystemLinkFileDocument>();
      saved.Add(new SavedExternalSystem(externalSystem, links, filePath));
    }

    return saved;
  }

  private static ExternalSystem LoadExternalSystem(ExternalSystemFileDocument document, ItemId systemId, string filePath)
  {
    ItemId id = ParseId(document.Id, filePath);
    ItemId ownerId = ParseId(document.SystemId, filePath);
    if (ownerId != systemId)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} belongs to another system, \"{ownerId}\".");
    }

    return new ExternalSystem(id, document.Name, document.Description, ownerId);
  }

  // The links that start at the open system, from the system file, and at each external system, from
  // its own file.
  private static IEnumerable<Integration> LoadLinksBetweenSystems(
    SystemFileDocument systemDocument,
    string systemFilePath,
    ItemId systemId,
    List<SavedExternalSystem> savedExternalSystems)
  {
    HashSet<ItemId> systemIds = savedExternalSystems.Select(saved => saved.ExternalSystem.Id).ToHashSet();
    systemIds.Add(systemId);

    LinkEnd openSystem = LinkEnd.ForSystem(systemId);
    IReadOnlyList<SystemLinkFileDocument> openSystemLinks = systemDocument.Integrations ?? Array.Empty<SystemLinkFileDocument>();
    List<Integration> integrations = LoadSystemLinks(openSystemLinks, openSystem, systemId, systemIds, systemFilePath).ToList();

    foreach (SavedExternalSystem saved in savedExternalSystems)
    {
      LinkEnd source = LinkEnd.ForExternalSystem(saved.ExternalSystem.Id);
      integrations.AddRange(LoadSystemLinks(saved.Links, source, systemId, systemIds, saved.FilePath));
    }

    return integrations;
  }

  private static IEnumerable<Integration> LoadSystemLinks(
    IReadOnlyList<SystemLinkFileDocument> links,
    LinkEnd source,
    ItemId systemId,
    HashSet<ItemId> systemIds,
    string filePath)
  {
    foreach (SystemLinkFileDocument link in links)
    {
      ItemId targetId = ParseId(link.TargetSystem, filePath);
      LinkEnd target = SystemEndOf(targetId, systemId, systemIds, filePath);
      ItemId sourcePoint = ParseId(link.SourcePoint, filePath);
      ItemId targetPoint = ParseId(link.TargetPoint, filePath);
      ItemId pattern = ParseId(link.Pattern, filePath);

      yield return new Integration(source, sourcePoint, target, targetPoint, pattern);
    }
  }

  // A link's target system is the open system or one of its external systems, told apart by ID.
  private static LinkEnd SystemEndOf(ItemId targetId, ItemId systemId, HashSet<ItemId> systemIds, string filePath)
  {
    if (!systemIds.Contains(targetId))
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} links to a system that isn't in this folder, \"{targetId}\".");
    }

    if (targetId == systemId)
    {
      return LinkEnd.ForSystem(targetId);
    }

    return LinkEnd.ForExternalSystem(targetId);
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

  private static Plan PlanOf(PlanFileDocument document, ItemId planId, PlanPlace place, string filePath)
  {
    try
    {
      return PlanFiles.FromDocument(document, planId, place);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad plan entry: {exception.Message}", exception);
    }
  }

  private static PackageGroup PackageGroupOf(PackageGroupFileDocument document, string filePath)
  {
    try
    {
      return PackageGroupFiles.FromDocument(document);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad package group: {exception.Message}", exception);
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

  private static ItemId? ParseOptionalId(string? text, string filePath)
  {
    if (text is null)
    {
      return null;
    }

    return ParseId(text, filePath);
  }

  private static string FilePathOf(string folderPath, SoftwareSystem system, ItemRef item)
  {
    if (item.IsPlan)
    {
      return item.PlanPlace!.FullPathIn(folderPath)!;
    }

    if (item.IsPackageGroup)
    {
      string groupFileName = item.PackageGroupId!.Value + ItemFileExtension;
      return Path.Combine(folderPath, PackageGroupsFolderName, groupFileName);
    }

    if (item.IsExternalPackage)
    {
      string packageFileName = item.PackageKey + ItemFileExtension;
      return Path.Combine(folderPath, ExternalPackagesFolderName, packageFileName);
    }

    if (item.IsBuildUnitCode)
    {
      string codeFileName = BuildUnitFileName(item.ComponentId!, item.BuildUnitId!);
      return Path.Combine(folderPath, CodeFolderName, codeFileName);
    }

    if (item.IsExternalSystem)
    {
      string externalSystemFileName = item.ExternalSystemId!.Value + ItemFileExtension;
      return Path.Combine(folderPath, ExternalSystemsFolderName, externalSystemFileName);
    }

    if (item.IsSystem)
    {
      string systemFileName = system.Id.Value + SystemFileExtension;
      return Path.Combine(folderPath, systemFileName);
    }

    if (item.IsBuildUnit)
    {
      string buildUnitFileName = BuildUnitFileName(item.ComponentId!, item.BuildUnitId!);
      return Path.Combine(folderPath, BuildUnitsFolderName, buildUnitFileName);
    }

    string fileName = item.ComponentId!.Value + ItemFileExtension;
    return Path.Combine(folderPath, ComponentsFolderName, fileName);
  }

  private static async Task WriteItem(SoftwareSystem system, string folderPath, ItemRef item)
  {
    string filePath = FilePathOf(folderPath, system, item);
    if (item.IsPlan)
    {
      await WritePlan(system, folderPath, item.PlanPlace!, filePath);
      return;
    }

    string json = SerializeItem(system, item);
    await SafeFileWriter.Write(filePath, json);
  }

  // A plan file may be anywhere, so its folder is made if it isn't there, and it names the system
  // saving it by its path from the plan file's folder.
  private static async Task WritePlan(SoftwareSystem system, string folderPath, PlanPlace place, string planFilePath)
  {
    string planFolder = Path.GetDirectoryName(planFilePath)!;
    Directory.CreateDirectory(planFolder);

    string systemFilePath = FilePathOf(folderPath, system, ItemRef.TheSystem);
    string systemFile = PointerFrom(planFolder, systemFilePath);
    Plan plan = system.PlanAt(place);
    PlanFileDocument document = PlanFiles.ToDocument(plan, systemFile);

    string json = JsonSerializer.Serialize(document, JsonOptions);
    await SafeFileWriter.Write(planFilePath, json);
  }

  // A plan file names its system file by the path from the plan file's folder, with / between
  // folders on every platform.
  private static string PointerFrom(string planFolder, string systemFilePath)
  {
    string relativePath = Path.GetRelativePath(planFolder, systemFilePath);
    return relativePath.Replace(Path.DirectorySeparatorChar, PointerSeparator);
  }

  private static string SerializeItem(SoftwareSystem system, ItemRef item)
  {
    if (item.IsPackageGroup)
    {
      PackageGroup group = system.PackageGroups.Single(candidate => candidate.Id == item.PackageGroupId);
      return JsonSerializer.Serialize(PackageGroupFiles.ToDocument(group), JsonOptions);
    }

    if (item.IsExternalPackage)
    {
      ExternalPackage package = system.ExternalPackages.Single(candidate => candidate.Key == item.PackageKey);
      return JsonSerializer.Serialize(CodeFiles.ToDocument(package), JsonOptions);
    }

    if (item.IsExternalSystem)
    {
      ExternalSystem externalSystem = system.ExternalSystems.Single(candidate => candidate.Id == item.ExternalSystemId);
      return SerializeExternalSystem(externalSystem, system.Integrations);
    }

    if (item.IsSystem)
    {
      return SerializeSystem(system);
    }

    Component component = system.Components.Single(candidate => candidate.Id == item.ComponentId);
    if (item.IsBuildUnitCode)
    {
      BuildUnit generated = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
      return JsonSerializer.Serialize(CodeFiles.ToDocument(generated, generated.Code!), JsonOptions);
    }

    if (item.IsBuildUnit)
    {
      BuildUnit buildUnit = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
      return SerializeBuildUnit(buildUnit, system.Integrations);
    }

    return SerializeComponent(component);
  }

  private static string SerializeSystem(SoftwareSystem system)
  {
    LinkEnd self = LinkEnd.ForSystem(system.Id);
    List<SystemLinkFileDocument> outgoing = SystemLinksFrom(self, system.Integrations);

    SystemFileDocument document = new SystemFileDocument(
      FormatVersion,
      system.Id.Value,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      system.LastRefreshedAt,
      outgoing,
      system.CodeGrouping);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static string SerializeExternalSystem(ExternalSystem externalSystem, IReadOnlyList<Integration> integrations)
  {
    LinkEnd self = LinkEnd.ForExternalSystem(externalSystem.Id);
    List<SystemLinkFileDocument> outgoing = SystemLinksFrom(self, integrations);

    ExternalSystemFileDocument document = new ExternalSystemFileDocument(
      externalSystem.Id.Value,
      externalSystem.Name,
      externalSystem.Description,
      externalSystem.SystemId.Value,
      outgoing);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static List<SystemLinkFileDocument> SystemLinksFrom(LinkEnd source, IReadOnlyList<Integration> integrations)
  {
    return integrations
      .Where(integration => integration.Source == source)
      .Select(ToSystemLinkDocument)
      .ToList();
  }

  private static SystemLinkFileDocument ToSystemLinkDocument(Integration integration)
  {
    return new SystemLinkFileDocument(
      integration.SourcePointId.Value,
      integration.Target.Id!.Value,
      integration.TargetPointId.Value,
      integration.PatternId.Value);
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
    LinkEnd self = LinkEnd.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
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
      outgoing,
      buildUnit.LanguageAdapterId?.Value);

    return JsonSerializer.Serialize(document, JsonOptions);
  }

  private static IntegrationFileDocument ToDocument(Integration integration)
  {
    return new IntegrationFileDocument(
      integration.SourcePointId.Value,
      integration.Target.ComponentId!.Value,
      integration.Target.Id!.Value,
      integration.TargetPointId.Value,
      integration.PatternId.Value,
      integration.IsFromCode);
  }

  // An external system read from its file, with the links that start at it, not yet resolved.
  private sealed record SavedExternalSystem(
    ExternalSystem ExternalSystem,
    IReadOnlyList<SystemLinkFileDocument> Links,
    string FilePath);
}
