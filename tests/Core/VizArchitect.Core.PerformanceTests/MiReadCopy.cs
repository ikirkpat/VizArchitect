using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort.Net;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// A copy of the <c>sample_systems/MiRead</c> system in a new temporary folder, opened through
/// <see cref="ServiceCollectionExtensions.AddVizArchitectCore"/> with the C# adapter and an empty
/// plan open. The folder is deleted with everything in it on dispose.
/// </summary>
public sealed class MiReadCopy : IAsyncDisposable
{
  /// <summary>The "reference" source point, which starts a "calls" link.</summary>
  public static readonly ItemId ReferencePointId = ItemId.Parse("reference");

  /// <summary>MiRead's largest component.</summary>
  public static readonly ItemId CoreComponentId = ItemId.Parse("core");

  /// <summary>The build unit holding <c>SisService</c>.</summary>
  public static readonly ItemId SisAdaptersBuildUnitId = ItemId.Parse("miread-data-sis-adapters-migdl");

  private const string SolutionFileName = "VizArchitect.sln";
  private const string SampleFolder = "sample_systems/MiRead";
  private const string SystemFileName = "miread.vas";
  private const string SettingsFileName = "settings.json";
  private const string FolderPrefix = "vizarchitect-performance-";
  private const string PlanTitle = "Performance";
  private const string SisServiceConstructorKey =
    "M:MiRead.Data.SIS.Adapters.MiGDL.SisService.#ctor("
    + "MiRead.Data.SIS.Ports.UpperFunnel.ISisUpperFunnelService,"
    + "MiRead.Data.SIS.Ports.EducationOrganizations.IEducationOrganizationsRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IStudentRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IEnrollmentRepository,"
    + "MiRead.Data.SIS.Ports.Enrollment.IStaffRepository,"
    + "MiRead.Data.SIS.Ports.Assessments.IAssessmentRepository)";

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
  public static async Task<MiReadCopy> Open()
  {
    string folderPath = Path.Combine(Path.GetTempPath(), FolderPrefix + Guid.NewGuid().ToString("N"));
    CopyFolder(Path.Combine(RepositoryRoot(), SampleFolder), folderPath);

    ServiceCollection services = new ServiceCollection();
    services.AddCSharpCodeAdapter();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = Path.Combine(folderPath, SettingsFileName);
      options.FrontEnd = FrontEnd.CommandLine;
    });
    ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();
    IOpenSystem system = await sessions.Open(Path.Combine(folderPath, SystemFileName), null);
    system.StartPlan(PlanId, PlanTitle, null, Array.Empty<string>());
    system.OpenPlan(PlanId);
    return new MiReadCopy(folderPath, provider, system);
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
