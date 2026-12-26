using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort.Net;
using VizArchitect.CodePort.TypeScript;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// A copy of the <c>sample_systems/MiRead</c> system in a new temporary folder, opened through
/// <see cref="ServiceCollectionExtensions.AddVizArchitectCore"/> with the C# and TypeScript adapters
/// and an empty plan open. The folder is deleted with everything in it on dispose.
/// </summary>
public sealed class MiReadCopy : IAsyncDisposable
{
  /// <summary>The "reference" source point, which starts a "calls" link.</summary>
  public static readonly ItemId ReferencePointId = ItemId.Parse("reference");

  /// <summary>MiRead's largest component.</summary>
  public static readonly ItemId CoreComponentId = ItemId.Parse("core");

  /// <summary>MiRead's user interface, a React app with no build unit in the sample.</summary>
  public static readonly ItemId FrontendComponentId = ItemId.Parse("frontend");

  /// <summary>The build unit holding <c>SisService</c>.</summary>
  public static readonly ItemId SisAdaptersBuildUnitId = ItemId.Parse("miread-data-sis-adapters-migdl");

  /// <summary>The build unit holding MiRead's web API; the SIS adapters' types may move into it.</summary>
  public static readonly ItemId CoreApiBuildUnitId = ItemId.Parse("core-api");

  /// <summary>The build unit holding MiRead's business rules.</summary>
  public static readonly ItemId BusinessBuildUnitId = ItemId.Parse("miread-business");

  private const string CorrectGoalsKey =
    "M:MiRead.Business.Domain.ReadingPlans.Seasonal.SeasonalReadingPlan.CorrectGoals("
    + "MiRead.Business.Domain.ReadingPlans.Seasonal.ReadingPlanPeriod,"
    + "MiRead.Business.Domain.LearningComponents.LearningComponent,"
    + "System.String,"
    + "System.String)";

  private const string SolutionFileName = "VizArchitect.sln";
  private const string SampleFolder = "sample_systems/MiRead";
  private const string SystemFileName = "miread.vas";
  private const string SettingsFileName = "settings.json";
  private const string FolderPrefix = "vizarchitect-performance-";
  private const string PlanTitle = "Performance";
  private const string SourceVariable = "MIREAD_SOURCE";
  private const string SisServiceConstructorKey =
    "M:MiRead.Data.SIS.Adapters.MiGDL.SisService.#ctor("
    + "MiRead.Data.SIS.Ports.UpperFunnel.ISisUpperFunnelService,"
    + "MiRead.Data.SIS.Ports.EducationOrganizations.IEducationOrganizationsRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IStudentRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IEnrollmentRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IStaffRepository,"
    + "MiRead.Data.SIS.Ports.Assessments.IAssessmentRepository)";

  private const string SisServiceKey = "T:MiRead.Data.SIS.Adapters.MiGDL.SisService";

  private static readonly ItemId PlanId = ItemId.Parse("performance");

  private readonly string folderPath;
  private readonly ServiceProvider provider;

  private MiReadCopy(string folderPath, ServiceProvider provider, IOpenSystem system)
  {
    this.folderPath = folderPath;
    this.provider = provider;
    System = system;
  }

  /// <summary>The open copy, with an empty plan open.</summary>
  public IOpenSystem System { get; }

  /// <summary>The temporary system folder the copy is in.</summary>
  public string FolderPath => folderPath;

  /// <summary>
  /// <c>SeasonalReadingPlan.CorrectGoals</c>, a method whose method flow, with platform libraries
  /// hidden, is 201 nodes.
  /// </summary>
  public static CodeBoxRef CorrectGoals
  {
    get
    {
      CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(CoreComponentId, BusinessBuildUnitId);
      return CodeBoxRef.ForNode(owner, CodeKey.Parse(CorrectGoalsKey));
    }
  }

  /// <summary><c>SisService</c>, a type in the SIS adapters build unit.</summary>
  public static CodeBoxRef SisService
  {
    get
    {
      CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(CoreComponentId, SisAdaptersBuildUnitId);
      return CodeBoxRef.ForNode(owner, CodeKey.Parse(SisServiceKey));
    }
  }

  /// <summary><c>SisService</c>'s constructor, a member a call can start from.</summary>
  public static LinkEndRef SisServiceConstructor
  {
    get
    {
      CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(CoreComponentId, SisAdaptersBuildUnitId);
      return LinkEndRef.ForCode(ItemKind.Member, owner, CodeKey.Parse(SisServiceConstructorKey));
    }
  }

  /// <summary>
  /// Copies the sample to a new temporary folder, opens it and opens an empty plan.
  /// </summary>
  public static Task<MiReadCopy> Open() => Open(folderPath => { });

  /// <summary>
  /// Like <see cref="Open()"/>, but changes the copied files before opening them.
  /// </summary>
  /// <param name="changeFiles">Changes the files in the folder it's given.</param>
  public static async Task<MiReadCopy> Open(Action<string> changeFiles)
  {
    string folderPath = Path.Combine(Path.GetTempPath(), FolderPrefix + Guid.NewGuid().ToString("N"));
    CopyFolder(Path.Combine(RepositoryRoot(), SampleFolder), folderPath);
    changeFiles(folderPath);

    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    services.AddTypeScriptCodeAdapter();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = Path.Combine(folderPath, SettingsFileName);
      options.FrontEnd = FrontEnd.CommandLine;
      options.NoteAuthorFinder = new FixedNoteAuthorFinder();
    });
    ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    IOpenSystem system = await sessions.Open(Path.Combine(folderPath, SystemFileName), null);
    system.StartPlan(PlanId, PlanTitle, null, Array.Empty<string>());
    system.OpenPlan(system.OpenPlanRef!.Value);
    return new MiReadCopy(folderPath, provider, system);
  }

  /// <summary>
  /// Like <see cref="Open"/>, but reads all of MiRead's code again first, from the MiRead source
  /// named by the <c>MIREAD_SOURCE</c> environment variable, so it has what the sample was saved
  /// without, such as method flows.
  /// </summary>
  public static async Task<MiReadCopy> OpenRefreshed()
  {
    MiReadCopy copy = await OpenWithSource();
    await copy.System.RefreshAllCode(new RecordingProgress<GenerationProgressDto>());
    return copy;
  }

  /// <summary>
  /// Like <see cref="Open"/>, with this machine's code location set to the MiRead source named by
  /// the <c>MIREAD_SOURCE</c> environment variable, so its code can be read.
  /// </summary>
  public static async Task<MiReadCopy> OpenWithSource()
  {
    string? source = Environment.GetEnvironmentVariable(SourceVariable);
    if (string.IsNullOrEmpty(source) || !Directory.Exists(source))
    {
      throw new InvalidOperationException($"Set {SourceVariable} to the folder holding MiRead's source.");
    }

    MiReadCopy copy = await Open();
    await copy.System.SetMachineCodeLocation(source);
    return copy;
  }

  /// <inheritdoc />
  public async ValueTask DisposeAsync()
  {
    System.Close();
    await provider.DisposeAsync();
    if (Directory.Exists(folderPath))
    {
      Directory.Delete(folderPath, true);
    }
  }

  // The folder holding the solution file, found by walking up from the test's output folder.
  private static string RepositoryRoot()
  {
    DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
    while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
    {
      folder = folder.Parent;
    }

    if (folder is null)
    {
      throw new InvalidOperationException($"No {SolutionFileName} above {AppContext.BaseDirectory}.");
    }

    return folder.FullName;
  }

  private static void CopyFolder(string from, string to)
  {
    Directory.CreateDirectory(to);
    foreach (string file in Directory.GetFiles(from))
    {
      File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
    }

    foreach (string folder in Directory.GetDirectories(from))
    {
      CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
    }
  }
}
