using System.Text.Json;
using System.Text.Json.Serialization;
using VizArchitect.Core.Api;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Keeps a system folder as JSON: its system file, <c>&lt;system-id&gt;.vas</c>, at the root, which records the links
/// that start at the open system, one <c>components/&lt;id&gt;.json</c> per component that records
/// its owner's ID, one <c>build-units/&lt;component-id&gt;.&lt;id&gt;.json</c> per build unit that
/// records its owner component's ID and the links that start at it, one
/// <c>external-systems/&lt;id&gt;.json</c> per external system that records its owner's ID and the
/// links that start at it, one <c>code/&lt;component-id&gt;.&lt;id&gt;.json</c> per build unit whose
/// code was generated, with one <c>flows/&lt;component-id&gt;.&lt;id&gt;/</c> folder beside it holding
/// a file per member with a method flow, and one <c>external-packages/&lt;name&gt;@&lt;version&gt;.json</c>
/// per external package, and one <c>regions/&lt;id&gt;.json</c> per region. Files people read and review are indented; the files written from reading
/// code (code, flow and external package files) are compact, with empty values left out, so they
/// stay small enough to share.
/// </summary>
/// <remarks>
/// The code artifacts (code and flow files, external packages, package groups and the last
/// refreshed time) are kept in the code artifacts folder a <see cref="SystemPlaces"/> names. When it
/// isn't the system folder, the folder also holds <c>code-artifacts.json</c>, with the last
/// refreshed time, and the system file leaves that time out.
/// </remarks>
/// <remarks>
/// A build unit's ID is unique only within its component, so its file name also carries the
/// component's ID. IDs can't hold a <c>.</c>, so the two parts never run together.
/// </remarks>
public sealed class JsonSystemFolderStore : ISystemFolderStore
{
  /// <summary>The version of the folder's file format this store writes.</summary>
  public const int FormatVersion = 12;

  /// <summary>
  /// The file at the top of a code artifacts folder kept apart from the system folder, holding its
  /// format version, its system's ID and when that system's code was last read.
  /// </summary>
  public const string CodeArtifactsFileName = "code-artifacts.json";

  /// <summary>Why a code artifacts folder written by a newer app can't be read.</summary>
  public const string NewerCodeArtifactsMessage = "This system's code artifacts were saved by a newer version of VizArchitect. Update the app to open it.";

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

  /// <summary>
  /// Why a build unit's flows can't be saved when two members' flow files would share a name;
  /// <c>{0}</c> is the second member's key and <c>{1}</c> the file name.
  /// </summary>
  public const string FlowFileNameTakenMessageFormat = "The method flow of {0} can't be saved: another member's flow already has the file name {1}.";

  /// <summary>
  /// Why a flow file named for another member can't be read; <c>{0}</c> is the file, <c>{1}</c> the
  /// member whose flow it holds and <c>{2}</c> the name it should have.
  /// </summary>
  public const string FlowFileMisnamedMessageFormat = "{0} holds the method flow of {1}, so it should be named {2}.";

  /// <summary>
  /// Why a flow file for a member its build unit doesn't have can't be read; <c>{0}</c> is the file,
  /// <c>{1}</c> the member, <c>{2}</c> the build unit's ID and <c>{3}</c> its component's ID.
  /// </summary>
  public const string FlowFileForMissingMemberMessageFormat = "{0} holds the method flow of {1}, which isn't in \"{2}\" in \"{3}\".";

  /// <summary>
  /// Why a flows folder whose build unit has no code file can't be read; <c>{0}</c> is the folder,
  /// such as <c>flows/orders.api</c>.
  /// </summary>
  public const string FlowsFolderWithoutCodeMessageFormat = "{0} holds method flows of a build unit with no generated code.";


  private const string SystemFileExtension = SystemFileFormat.Extension;
  private const string ComponentsFolderName = "components";
  private const string BuildUnitsFolderName = "build-units";
  private const string ExternalSystemsFolderName = "external-systems";
  private const string CodeFolderName = "code";
  private const string FlowsFolderName = "flows";
  private const string ExternalPackagesFolderName = "external-packages";
  private const char PackageScopeSeparator = '/';
  private const char PackageScopeFileSeparator = '+';
  private const string PlansFolderName = PlanPlace.PlansFolderName;
  private const string PackageGroupsFolderName = "package-groups";
  private const string RegionsFolderName = "regions";

  // The folders code artifacts are kept in, in the system folder or a folder apart.
  private static readonly string[] CodeArtifactKindFolderNames =
  {
    CodeFolderName,
    FlowsFolderName,
    ExternalPackagesFolderName,
    PackageGroupsFolderName,
  };
  private const string BuildUnitFileNameSeparator = ".";
  internal const string ItemFileExtension = ".json";
  private const string PlanFileExtension = PlanFileFormat.Extension;
  private const char PointerSeparator = '/';

  // Shared with PlanFileRetry, which writes plan files too.
  internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
    IndentSize = 2,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
  };

  private static readonly JsonSerializerOptions CompactJsonOptions = new JsonSerializerOptions(JsonOptions)
  {
    WriteIndented = false,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  };

  private readonly PlanFileRetry planRetry;

  /// <summary>
  /// Creates a store that writes plan files through <paramref name="planRetry"/>, or an ordinary
  /// one, so a plan save keeps the threads another app wrote meanwhile.
  /// </summary>
  public JsonSystemFolderStore(PlanFileRetry? planRetry = null)
  {
    this.planRetry = planRetry ?? new PlanFileRetry();
  }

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
  public async Task<CodeArtifactsChoice> CodeArtifactsChoiceIn(string folderPath)
  {
    string systemFilePath = SystemFileIn(folderPath);
    SystemFileDocument systemDocument = await ReadDocument<SystemFileDocument>(systemFilePath);
    ItemId systemId = ItemId.Parse(systemDocument.Id);
    CodeArtifactsStorage storage = systemDocument.CodeArtifacts ?? CodeArtifactsStorage.SystemFiles;
    return new CodeArtifactsChoice(systemId, storage);
  }

  /// <inheritdoc />
  public async Task<CodeArtifactsHeld> CodeArtifactsHeldIn(string folderPath)
  {
    bool hasData = CodeArtifactFilesIn(folderPath).Any();
    string documentPath = Path.Combine(folderPath, CodeArtifactsFileName);
    if (!File.Exists(documentPath))
    {
      return new CodeArtifactsHeld(hasData, null);
    }

    CodeArtifactsFileDocument document = await ReadDocument<CodeArtifactsFileDocument>(documentPath);
    ItemId savedFor = ItemId.Parse(document.SystemId);
    return new CodeArtifactsHeld(hasData, savedFor);
  }

  /// <inheritdoc />
  public long CodeArtifactsSize(string folderPath)
  {
    return CodeArtifactFilesIn(folderPath).Sum(filePath => new FileInfo(filePath).Length);
  }

  /// <inheritdoc />
  public void MoveCodeArtifacts(string fromFolder, string toFolder)
  {
    Directory.CreateDirectory(toFolder);
    foreach (string kindFolderName in CodeArtifactKindFolderNames)
    {
      string from = Path.Combine(fromFolder, kindFolderName);
      if (!Directory.Exists(from))
      {
        continue;
      }

      string to = Path.Combine(toFolder, kindFolderName);
      DeleteFolderIfThere(to);
      Directory.Move(from, to);
    }

    DeleteFileIfThere(Path.Combine(fromFolder, CodeArtifactsFileName));
    DeleteFolderIfEmpty(fromFolder);
  }

  /// <inheritdoc />
  public void DeleteCodeArtifacts(string folderPath)
  {
    foreach (string kindFolderName in CodeArtifactKindFolderNames)
    {
      DeleteFolderIfThere(Path.Combine(folderPath, kindFolderName));
    }

    DeleteFileIfThere(Path.Combine(folderPath, CodeArtifactsFileName));
    DeleteFolderIfEmpty(folderPath);
  }

  /// <inheritdoc />
  public FolderStamp StampOf(SystemPlaces places, IReadOnlyCollection<string> planFiles)
  {
    string folderPath = places.SystemFolder;
    IEnumerable<FolderStampEntry> folderFiles = Enumerable.Empty<FolderStampEntry>();
    if (Directory.Exists(folderPath))
    {
      folderFiles = Directory
        .EnumerateFiles(folderPath, "*", SearchOption.AllDirectories)
        .Where(filePath => IsSystemFile(folderPath, filePath))
        .Select(filePath => StampEntryOf(folderPath, filePath));
    }

    IEnumerable<FolderStampEntry> artifactFiles = ArtifactsFolderStampEntries(places);
    IEnumerable<FolderStampEntry> outsideFiles = planFiles
      .Where(File.Exists)
      .Select(OutsideFileStampEntryOf);

    return FolderStamp.Of(folderFiles.Concat(artifactFiles).Concat(outsideFiles));
  }

  /// <inheritdoc />
  public async Task<SoftwareSystem> Load(SystemPlaces places)
  {
    string folderPath = places.SystemFolder;
    string systemFilePath = SystemFileIn(folderPath);
    SystemFileDocument systemDocument = await ReadDocument<SystemFileDocument>(systemFilePath);
    if (systemDocument.FormatVersion > FormatVersion)
    {
      throw new SystemFolderException("This system was saved by a newer version of VizArchitect. Update the app to open it.");
    }

    ItemId systemId = ParseId(systemDocument.Id, systemFilePath);
    string artifactsFolder = places.ArtifactsFolder;
    List<Component> components = await LoadComponents(folderPath, systemId);
    List<Integration> integrations = new List<Integration>();
    components = await AddBuildUnits(folderPath, components, integrations);
    components = await AddCode(artifactsFolder, components);
    List<ExternalPackage> externalPackages = await LoadExternalPackages(artifactsFolder);
    List<SavedExternalSystem> savedExternalSystems = await LoadExternalSystems(folderPath, systemId);
    integrations.AddRange(LoadLinksBetweenSystems(systemDocument, systemFilePath, systemId, savedExternalSystems));
    List<ExternalSystem> externalSystems = savedExternalSystems.Select(saved => saved.ExternalSystem).ToList();
    List<Plan> plans = await LoadPlans(folderPath);
    List<PackageGroup> packageGroups = await LoadPackageGroups(artifactsFolder);
    List<Region> regions = await LoadRegions(folderPath, integrations);
    DateTimeOffset? lastRefreshedAt = await LastRefreshedAtIn(places, systemDocument);
    CodeArtifactsStorage storage = systemDocument.CodeArtifacts ?? CodeArtifactsStorage.SystemFiles;

    try
    {
      return SoftwareSystem.Restore(
        systemId,
        systemDocument.Name,
        systemDocument.Description,
        systemDocument.CodeLocation,
        lastRefreshedAt,
        components,
        integrations,
        externalSystems,
        externalPackages,
        plans,
        packageGroups,
        storage,
        regions);
    }
    catch (SavedRegionException exception)
    {
      string fileName = exception.RegionId.Value + ItemFileExtension;
      throw new SystemFolderException($"{fileName} has a bad region: {exception.Message}", exception);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"The system in this folder can't be opened: {exception.Message}", exception);
    }
  }

  /// <inheritdoc />
  public async Task Save(
    SoftwareSystem system,
    SystemPlaces places,
    IReadOnlyCollection<ItemRef> filesToWrite,
    IReadOnlyCollection<ItemRef> filesToDelete)
  {
    string folderPath = places.SystemFolder;
    CreateKindFolders(places);
    List<ItemRef> written = FilesWrittenIn(places, filesToWrite);

    foreach (ItemRef item in filesToDelete)
    {
      DeleteItem(system, places, item);
    }

    foreach (ItemRef item in written)
    {
      await WriteItem(system, places, item);
    }

    if (!written.Contains(ItemRef.TheSystem))
    {
      return;
    }

    string systemFilePath = FilePathOf(places, system, ItemRef.TheSystem);
    bool isRenamed = ClearOtherSystemFiles(folderPath, systemFilePath);
    if (isRenamed)
    {
      await RewritePlanFiles(system, places, written);
    }
  }

  // The code artifact files in a folder: everything in its code artifact kind folders, and its
  // code-artifacts.json.
  private static IEnumerable<string> CodeArtifactFilesIn(string folderPath)
  {
    if (!Directory.Exists(folderPath))
    {
      return Enumerable.Empty<string>();
    }

    IEnumerable<string> kindFiles = CodeArtifactKindFolderNames
      .Select(kindFolderName => Path.Combine(folderPath, kindFolderName))
      .Where(Directory.Exists)
      .SelectMany(kindFolder => Directory.EnumerateFiles(kindFolder, "*", SearchOption.AllDirectories));
    string documentPath = Path.Combine(folderPath, CodeArtifactsFileName);
    IEnumerable<string> document = File.Exists(documentPath) ? new[] { documentPath } : Enumerable.Empty<string>();
    return kindFiles.Concat(document);
  }

  private static void DeleteFolderIfThere(string folderPath)
  {
    if (Directory.Exists(folderPath))
    {
      Directory.Delete(folderPath, true);
    }
  }

  private static void DeleteFileIfThere(string filePath)
  {
    if (File.Exists(filePath))
    {
      File.Delete(filePath);
    }
  }

  private static void DeleteFolderIfEmpty(string folderPath)
  {
    bool isEmpty = Directory.Exists(folderPath) && !Directory.EnumerateFileSystemEntries(folderPath).Any();
    if (isEmpty)
    {
      Directory.Delete(folderPath);
    }
  }

  private static void CreateKindFolders(SystemPlaces places)
  {
    string folderPath = places.SystemFolder;
    Directory.CreateDirectory(folderPath);
    Directory.CreateDirectory(Path.Combine(folderPath, ComponentsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, BuildUnitsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, ExternalSystemsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, RegionsFolderName));
    Directory.CreateDirectory(Path.Combine(folderPath, PlansFolderName));

    string artifactsFolder = places.ArtifactsFolder;
    Directory.CreateDirectory(artifactsFolder);
    Directory.CreateDirectory(Path.Combine(artifactsFolder, CodeFolderName));
    Directory.CreateDirectory(Path.Combine(artifactsFolder, FlowsFolderName));
    Directory.CreateDirectory(Path.Combine(artifactsFolder, ExternalPackagesFolderName));
    Directory.CreateDirectory(Path.Combine(artifactsFolder, PackageGroupsFolderName));
  }

  // The files a save writes, in order. In the system folder, the last refreshed time is part of the
  // system file. In a folder apart, any code artifact written also writes code-artifacts.json, so
  // the folder always says which system it holds and when its code was last read; it's written
  // last, so it's never there before the files it describes.
  private static List<ItemRef> FilesWrittenIn(SystemPlaces places, IReadOnlyCollection<ItemRef> filesToWrite)
  {
    if (places.IsShared)
    {
      return filesToWrite
        .Select(item => item.IsLastRefresh ? ItemRef.TheSystem : item)
        .Distinct()
        .ToList();
    }

    List<ItemRef> written = filesToWrite.Where(item => !item.IsLastRefresh).ToList();
    bool writesAnArtifact = filesToWrite.Any(IsCodeArtifact);
    if (writesAnArtifact)
    {
      written.Add(ItemRef.TheLastRefresh);
    }

    return written;
  }

  // Whether an item is saved with the code artifacts rather than in the system folder.
  private static bool IsCodeArtifact(ItemRef item)
  {
    return item.IsBuildUnitCode || item.IsExternalPackage || item.IsPackageGroup || item.IsLastRefresh;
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
  private async Task RewritePlanFiles(SoftwareSystem system, SystemPlaces places, IReadOnlyCollection<ItemRef> written)
  {
    IEnumerable<ItemRef> planFiles = system.Plans
      .Select(plan => ItemRef.ForPlan(plan.Place))
      .Where(planFile => !written.Contains(planFile));

    foreach (ItemRef planFile in planFiles)
    {
      await WriteItem(system, places, planFile);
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

  // A code artifacts folder apart from the system folder is stamped too, by full paths, so its
  // files can't be mistaken for the system folder's.
  private static IEnumerable<FolderStampEntry> ArtifactsFolderStampEntries(SystemPlaces places)
  {
    string artifactsFolder = places.ArtifactsFolder;
    if (places.IsShared || !Directory.Exists(artifactsFolder))
    {
      return Enumerable.Empty<FolderStampEntry>();
    }

    return Directory
      .EnumerateFiles(artifactsFolder, "*", SearchOption.AllDirectories)
      .Where(filePath => !filePath.EndsWith(SafeFileWriter.TemporarySuffix, StringComparison.Ordinal))
      .Select(OutsideFileStampEntryOf);
  }

  // A file outside the system folder is named by its full path, so it can't match a file inside.
  private static FolderStampEntry OutsideFileStampEntryOf(string filePath)
  {
    FileInfo file = new FileInfo(filePath);
    string fullPath = FolderStamp.FullPathOf(file.FullName);
    return new FolderStampEntry(fullPath, file.Length, file.LastWriteTimeUtc);
  }

  private static FolderStampEntry StampEntryOf(string folderPath, string filePath)
  {
    FileInfo file = new FileInfo(filePath);
    string relativePath = FolderStamp.PathOf(folderPath, filePath);
    return new FolderStampEntry(relativePath, file.Length, file.LastWriteTimeUtc);
  }

  // In the system folder, the time is in the system file; in a folder apart, in code-artifacts.json,
  // and a folder without one has never had the system's code read.
  private static async Task<DateTimeOffset?> LastRefreshedAtIn(SystemPlaces places, SystemFileDocument systemDocument)
  {
    if (places.IsShared)
    {
      return systemDocument.LastRefreshedAt;
    }

    string filePath = Path.Combine(places.ArtifactsFolder, CodeArtifactsFileName);
    if (!File.Exists(filePath))
    {
      return null;
    }

    CodeArtifactsFileDocument document = await ReadDocument<CodeArtifactsFileDocument>(filePath);
    if (document.FormatVersion > FormatVersion)
    {
      throw new SystemFolderException(NewerCodeArtifactsMessage);
    }

    return document.LastRefreshedAt;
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
    CheckEveryFlowsFolderHasACodeFile(folderPath);
    string codeFolder = Path.Combine(folderPath, CodeFolderName);
    if (!Directory.Exists(codeFolder))
    {
      return components;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(codeFolder, searchPattern))
    {
      BuildUnitCodeFileDocument document = await ReadDocument<BuildUnitCodeFileDocument>(filePath);
      IReadOnlyDictionary<string, MethodFlow> flows = await ReadFlowFiles(folderPath, document, filePath);
      components = WithCodeFrom(document, flows, components, filePath);
    }

    return components;
  }

  // The method flows in a code file's flows folder, by member key. A code file written before flows
  // had files of their own has none to read.
  private static async Task<IReadOnlyDictionary<string, MethodFlow>> ReadFlowFiles(
    string folderPath,
    BuildUnitCodeFileDocument document,
    string codeFilePath)
  {
    Dictionary<string, MethodFlow> flows = new Dictionary<string, MethodFlow>(StringComparer.Ordinal);
    if (!document.HasFlowFiles)
    {
      return flows;
    }

    ItemId componentId = ParseId(document.ComponentId, codeFilePath);
    ItemId buildUnitId = ParseId(document.BuildUnitId, codeFilePath);
    string flowsFolder = FlowsFolderOf(folderPath, componentId, buildUnitId);
    if (!Directory.Exists(flowsFolder))
    {
      return flows;
    }

    HashSet<string> memberKeys = (document.Nodes ?? Array.Empty<CodeNodeFileDocument>())
      .Select(node => node.Key)
      .ToHashSet(StringComparer.Ordinal);

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(flowsFolder, searchPattern))
    {
      FlowFileDocument flow = await ReadDocument<FlowFileDocument>(filePath);
      CheckFlowFile(flow, memberKeys, componentId, buildUnitId, filePath);
      flows[flow.Member] = CodeFiles.FlowOf(flow, filePath);
    }

    return flows;
  }

  // A flow file must be named after its member, and its member must be in its build unit.
  private static void CheckFlowFile(
    FlowFileDocument flow,
    HashSet<string> memberKeys,
    ItemId componentId,
    ItemId buildUnitId,
    string filePath)
  {
    string fileName = Path.GetFileName(filePath);
    CodeKey member = CodeFiles.ParseKey(flow.Member, filePath);
    string expectedFileName = FlowFileNames.NameOf(member);
    if (fileName != expectedFileName)
    {
      string misnamed = string.Format(FlowFileMisnamedMessageFormat, fileName, member, expectedFileName);
      throw new SystemFolderException(misnamed);
    }

    if (!memberKeys.Contains(member.Value))
    {
      string missing = string.Format(FlowFileForMissingMemberMessageFormat, fileName, member, buildUnitId, componentId);
      throw new SystemFolderException(missing);
    }
  }

  // Each build unit's flows folder sits beside its code file, so a folder without one is refused.
  private static void CheckEveryFlowsFolderHasACodeFile(string folderPath)
  {
    string flowsRoot = Path.Combine(folderPath, FlowsFolderName);
    if (!Directory.Exists(flowsRoot))
    {
      return;
    }

    foreach (string flowsFolder in Directory.EnumerateDirectories(flowsRoot))
    {
      string folderName = Path.GetFileName(flowsFolder);
      string codeFilePath = Path.Combine(folderPath, CodeFolderName, folderName + ItemFileExtension);
      if (File.Exists(codeFilePath))
      {
        continue;
      }

      string shownFolder = FlowsFolderName + PointerSeparator + folderName;
      string message = string.Format(FlowsFolderWithoutCodeMessageFormat, shownFolder);
      throw new SystemFolderException(message);
    }
  }

  private static List<Component> WithCodeFrom(
    BuildUnitCodeFileDocument document,
    IReadOnlyDictionary<string, MethodFlow> flows,
    List<Component> components,
    string filePath)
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
    BuildUnitCode code = CodeFiles.FromDocument(document, flows, owner, filePath);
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
      string expectedFileName = PackageFileName(package.Key);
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

  // Reads every region file. A file named after another region is refused, so a region that breaks a
  // rule can be named by its file.
  private static async Task<List<Region>> LoadRegions(string folderPath, List<Integration> integrations)
  {
    List<Region> regions = new List<Region>();
    List<Integration> connections = new List<Integration>();
    string regionsFolder = Path.Combine(folderPath, RegionsFolderName);
    if (!Directory.Exists(regionsFolder))
    {
      return regions;
    }

    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(regionsFolder, searchPattern))
    {
      RegionFileDocument document = await ReadDocument<RegionFileDocument>(filePath);
      Region region = RegionOf(document, filePath);
      string fileName = Path.GetFileName(filePath);
      string expectedFileName = region.Id.Value + ItemFileExtension;
      if (fileName != expectedFileName)
      {
        throw new SystemFolderException($"{fileName} holds the region \"{region.Id}\", so it should be named {expectedFileName}.");
      }

      regions.Add(region);
      connections.AddRange(ConnectionsIn(document, filePath));
    }

    RequireTargetsExist(connections, regions);
    integrations.AddRange(connections.OrderBy(connection => connection.Source.Id!.Value, StringComparer.Ordinal));
    return regions.OrderBy(region => region.Id.Value, StringComparer.Ordinal).ToList();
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
    string json = await File.ReadAllTextAsync(filePath);
    return DocumentOf<T>(json, filePath);
  }

  /// <summary>
  /// The document a file's text holds.
  /// </summary>
  /// <param name="json">The file's text.</param>
  /// <param name="filePath">The file, for the message when it can't be read.</param>
  /// <exception cref="SystemFolderException">The text is empty or isn't the document's JSON.</exception>
  internal static T DocumentOf<T>(string json, string filePath)
  {
    string fileName = Path.GetFileName(filePath);

    try
    {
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

  private static IReadOnlyList<Integration> ConnectionsIn(RegionFileDocument document, string filePath)
  {
    try
    {
      return RegionFiles.LinksIn(document);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad connection: {exception.Message}", exception);
    }
  }

  private static void RequireTargetsExist(List<Integration> connections, List<Region> regions)
  {
    HashSet<ItemId> regionIds = regions.Select(region => region.Id).ToHashSet();
    Integration? broken = connections.FirstOrDefault(connection => !regionIds.Contains(connection.Target.Id!));
    if (broken is not null)
    {
      string fileName = broken.Source.Id!.Value + ItemFileExtension;
      throw new SystemFolderException($"{fileName} connects to a region that isn't in this folder, \"{broken.Target.Id}\".");
    }
  }

  private static Region RegionOf(RegionFileDocument document, string filePath)
  {
    try
    {
      return RegionFiles.FromDocument(document);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad region: {exception.Message}", exception);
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

  // A package's file is named after its key, with the / of a scoped npm package (@scope/name) as
  // + so it stays one file: neither npm nor NuGet allows + in a package name.
  private static string PackageFileName(string packageKey)
  {
    return packageKey.Replace(PackageScopeSeparator, PackageScopeFileSeparator) + ItemFileExtension;
  }

  private static string FilePathOf(SystemPlaces places, SoftwareSystem system, ItemRef item)
  {
    string folderPath = places.SystemFolder;
    string artifactsFolder = places.ArtifactsFolder;
    if (item.IsPlan)
    {
      return item.PlanPlace!.FullPathIn(folderPath)!;
    }

    if (item.IsLastRefresh)
    {
      return Path.Combine(artifactsFolder, CodeArtifactsFileName);
    }

    if (item.IsPackageGroup)
    {
      string groupFileName = item.PackageGroupId!.Value + ItemFileExtension;
      return Path.Combine(artifactsFolder, PackageGroupsFolderName, groupFileName);
    }

    if (item.IsExternalPackage)
    {
      string packageFileName = PackageFileName(item.PackageKey!);
      return Path.Combine(artifactsFolder, ExternalPackagesFolderName, packageFileName);
    }

    if (item.IsBuildUnitCode)
    {
      string codeFileName = BuildUnitFileName(item.ComponentId!, item.BuildUnitId!);
      return Path.Combine(artifactsFolder, CodeFolderName, codeFileName);
    }

    if (item.IsRegion)
    {
      string regionFileName = item.RegionId!.Value + ItemFileExtension;
      return Path.Combine(folderPath, RegionsFolderName, regionFileName);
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

  private async Task WriteItem(SoftwareSystem system, SystemPlaces places, ItemRef item)
  {
    string filePath = FilePathOf(places, system, item);
    if (item.IsPlan)
    {
      await WritePlan(system, places, item.PlanPlace!, filePath);
      return;
    }

    if (item.IsBuildUnitCode)
    {
      await WriteFlowFiles(system, places.ArtifactsFolder, item);
    }

    string json = SerializeItem(system, places, item);
    await SafeFileWriter.Write(filePath, json);
  }

  // A build unit's code goes with its flows folder. The folder is deleted first: a failure part-way
  // then leaves a code file missing some flows, which still opens, rather than a flows folder with no
  // code file, which doesn't.
  private static void DeleteItem(SoftwareSystem system, SystemPlaces places, ItemRef item)
  {
    if (item.IsBuildUnitCode)
    {
      string flowsFolder = FlowsFolderOf(places.ArtifactsFolder, item.ComponentId!, item.BuildUnitId!);
      if (Directory.Exists(flowsFolder))
      {
        Directory.Delete(flowsFolder, true);
      }
    }

    File.Delete(FilePathOf(places, system, item));
  }

  // Writes a file per member of the build unit with a method flow, then deletes the flow files of
  // members that no longer have one. The code file is written after these, so it never says the
  // build unit has flows its folder doesn't hold.
  private static async Task WriteFlowFiles(SoftwareSystem system, string folderPath, ItemRef item)
  {
    Component component = system.Components.Single(candidate => candidate.Id == item.ComponentId);
    BuildUnit buildUnit = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
    string flowsFolder = FlowsFolderOf(folderPath, item.ComponentId!, item.BuildUnitId!);
    Directory.CreateDirectory(flowsFolder);

    HashSet<string> written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (FlowFileDocument flow in CodeFiles.FlowDocumentsOf(buildUnit.Code!))
    {
      string fileName = FlowFileNames.NameOf(CodeKey.Parse(flow.Member));
      if (!written.Add(fileName))
      {
        string message = string.Format(FlowFileNameTakenMessageFormat, flow.Member, fileName);
        throw new SystemFolderException(message);
      }

      string json = JsonSerializer.Serialize(flow, CompactJsonOptions);
      await SafeFileWriter.Write(Path.Combine(flowsFolder, fileName), json);
    }

    DeleteFlowFilesNotIn(flowsFolder, written);
  }

  private static void DeleteFlowFilesNotIn(string flowsFolder, HashSet<string> keptFileNames)
  {
    string searchPattern = "*" + ItemFileExtension;
    foreach (string filePath in Directory.EnumerateFiles(flowsFolder, searchPattern).ToList())
    {
      if (keptFileNames.Contains(Path.GetFileName(filePath)))
      {
        continue;
      }

      File.Delete(filePath);
    }
  }

  private static string FlowsFolderOf(string folderPath, ItemId componentId, ItemId buildUnitId)
  {
    string folderName = componentId.Value + BuildUnitFileNameSeparator + buildUnitId.Value;
    return Path.Combine(folderPath, FlowsFolderName, folderName);
  }

  // A plan file may be anywhere, so its folder is made if it isn't there, and it names the system
  // saving it by its path from the plan file's folder.
  // A plan file also holds the plan's threads, which notes write without a save: the threads on
  // disk are kept, read again and the write tried again if another app writes the file meanwhile.
  private async Task WritePlan(SoftwareSystem system, SystemPlaces places, PlanPlace place, string planFilePath)
  {
    string planFolder = Path.GetDirectoryName(planFilePath)!;
    Directory.CreateDirectory(planFolder);

    string systemFilePath = FilePathOf(places, system, ItemRef.TheSystem);
    string systemFile = PointerFrom(planFolder, systemFilePath);
    Plan plan = system.PlanAt(place);
    PlanFileDocument document = PlanFiles.ToDocument(plan, systemFile);

    await planRetry.Update(planFilePath, onDisk => document with { Threads = onDisk?.Threads });
  }


  // A plan file names its system file by the path from the plan file's folder, with / between
  // folders on every platform.
  private static string PointerFrom(string planFolder, string systemFilePath)
  {
    string relativePath = Path.GetRelativePath(planFolder, systemFilePath);
    return relativePath.Replace(Path.DirectorySeparatorChar, PointerSeparator);
  }

  private static string SerializeItem(SoftwareSystem system, SystemPlaces places, ItemRef item)
  {
    if (item.IsLastRefresh)
    {
      CodeArtifactsFileDocument artifacts = new CodeArtifactsFileDocument(FormatVersion, system.Id.Value, system.LastRefreshedAt);
      return JsonSerializer.Serialize(artifacts, JsonOptions);
    }

    if (item.IsPackageGroup)
    {
      PackageGroup group = system.PackageGroups.Single(candidate => candidate.Id == item.PackageGroupId);
      return JsonSerializer.Serialize(PackageGroupFiles.ToDocument(group), JsonOptions);
    }

    if (item.IsExternalPackage)
    {
      ExternalPackage package = system.ExternalPackages.Single(candidate => candidate.Key == item.PackageKey);
      return JsonSerializer.Serialize(CodeFiles.ToDocument(package), CompactJsonOptions);
    }

    if (item.IsRegion)
    {
      Region region = system.Regions.Single(candidate => candidate.Id == item.RegionId);
      return JsonSerializer.Serialize(RegionFiles.ToDocument(region, system.Integrations), JsonOptions);
    }

    if (item.IsExternalSystem)
    {
      ExternalSystem externalSystem = system.ExternalSystems.Single(candidate => candidate.Id == item.ExternalSystemId);
      return SerializeExternalSystem(externalSystem, system.Integrations);
    }

    if (item.IsSystem)
    {
      return SerializeSystem(system, places);
    }

    Component component = system.Components.Single(candidate => candidate.Id == item.ComponentId);
    if (item.IsBuildUnitCode)
    {
      BuildUnit generated = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
      return JsonSerializer.Serialize(CodeFiles.ToDocument(generated, generated.Code!), CompactJsonOptions);
    }

    if (item.IsBuildUnit)
    {
      BuildUnit buildUnit = component.BuildUnits.Single(candidate => candidate.Id == item.BuildUnitId);
      return SerializeBuildUnit(buildUnit, system.Integrations);
    }

    return SerializeComponent(component);
  }

  // The last refreshed time goes in the system file only when the code artifacts are in the system
  // folder.
  private static string SerializeSystem(SoftwareSystem system, SystemPlaces places)
  {
    LinkEnd self = LinkEnd.ForSystem(system.Id);
    List<SystemLinkFileDocument> outgoing = SystemLinksFrom(self, system.Integrations);
    DateTimeOffset? lastRefreshedAt = places.IsShared ? system.LastRefreshedAt : null;

    SystemFileDocument document = new SystemFileDocument(
      FormatVersion,
      system.Id.Value,
      system.Name,
      system.Description,
      system.SharedCodeLocation,
      lastRefreshedAt,
      outgoing,
      system.CodeArtifactsStorage);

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
