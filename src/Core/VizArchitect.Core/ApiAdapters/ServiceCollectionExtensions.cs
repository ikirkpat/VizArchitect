using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.CodePort;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Registers Core behind <c>VizArchitect.Core.Api</c>. This is the one place a front end uses Core
/// directly.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers <see cref="ISystemSessions"/> and everything it needs, as single shared instances.
  /// Every <c>ICodeAdapter</c> registered in the container is offered to build units, and every
  /// <c>ICodePlanningHelp</c> to plans.
  /// </summary>
  /// <param name="services">The container to register into.</param>
  /// <param name="configure">
  /// Sets the options; <see cref="VizArchitectCoreOptions.CodeLocationSettingsFilePath"/> and
  /// <see cref="VizArchitectCoreOptions.NoteAuthorFinder"/> are required.
  /// </param>
  /// <exception cref="ArgumentException">The settings file path or the note author finder isn't set.</exception>
  public static IServiceCollection AddVizArchitectCore(
    this IServiceCollection services,
    Action<VizArchitectCoreOptions> configure)
  {
    VizArchitectCoreOptions options = new VizArchitectCoreOptions();
    configure(options);
    if (string.IsNullOrWhiteSpace(options.CodeLocationSettingsFilePath))
    {
      throw new ArgumentException("The code location settings file path must be set.", nameof(configure));
    }

    if (options.NoteAuthorFinder is null)
    {
      throw new ArgumentException("The note author finder must be set.", nameof(configure));
    }

    JsonCodeLocationSettings codeLocationSettings = new JsonCodeLocationSettings(options.CodeLocationSettingsFilePath);
    FrontEnd frontEnd = options.FrontEnd;
    services.AddSingleton<ISystemFolderStore, JsonSystemFolderStore>();
    services.AddSingleton<ICodeLocationSettings>(codeLocationSettings);
    services.AddSingleton<IEditLockStore, JsonEditLockStore>();
    services.AddSingleton<IClock, SystemClock>();
    services.AddSingleton<IFolderWatcher, FileSystemFolderWatcher>();
    services.AddSingleton<IHeartbeat, PeriodicHeartbeat>();
    services.AddSingleton<IDiskProbe, FileSystemDiskProbe>();
    services.AddSingleton(options.NoteAuthorFinder);
    services.AddSingleton<IPlanNoteStore>(new JsonPlanNoteStore());
    JsonCodeEditorSettings codeEditorSettings = new JsonCodeEditorSettings(options.CodeEditorSettingsFilePathInUse());
    services.AddSingleton<ICodeEditorSettings>(codeEditorSettings);
    services.AddSingleton<IMachineSettings, MachineSettingsApi>();
    JsonRecentPlans recentPlans = new JsonRecentPlans(options.RecentPlansFilePathInUse());
    services.AddSingleton<IRecentPlans>(recentPlans);
    JsonCodeArtifactsFolders codeArtifactsFolders = new JsonCodeArtifactsFolders(options.CodeArtifactsFoldersFilePathInUse());
    services.AddSingleton<ICodeArtifactsFolders>(codeArtifactsFolders);
    string codeArtifactsRoot = options.CodeArtifactsRootInUse();
    services.AddSingleton(provider => CodeArtifactsPlacesFrom(provider, codeArtifactsRoot));
    services.AddSingleton(provider => MachineCodeArtifactsFrom(provider, frontEnd));
    string generationSettingsFilePath = options.GenerationSettingsFilePathInUse();
    JsonGenerationSettings generationSettings = new JsonGenerationSettings(generationSettingsFilePath);
    services.AddSingleton<IGenerationSettings>(generationSettings);
    services.AddSingleton<ICodeReads>(provider => CodeReadsFrom(provider));
    string? settingsFolderPath = Path.GetDirectoryName(options.CodeLocationSettingsFilePath);
    services.AddSingleton(provider => PortsFrom(provider, settingsFolderPath));
    services.AddSingleton(provider => SessionsFrom(provider, frontEnd));
    services.AddSingleton(provider => new PlanningHelpFinder(provider.GetServices<ICodePlanningHelp>()));
    services.AddSingleton<ISystemSessions, SystemSessionsApi>();
    return services;
  }

  private static CodeArtifactsPlaces CodeArtifactsPlacesFrom(IServiceProvider provider, string root)
  {
    ICodeArtifactsFolders folders = provider.GetRequiredService<ICodeArtifactsFolders>();
    IDiskProbe disk = provider.GetRequiredService<IDiskProbe>();
    return new CodeArtifactsPlaces(folders, disk, root);
  }

  private static MachineCodeArtifacts MachineCodeArtifactsFrom(IServiceProvider provider, FrontEnd frontEnd)
  {
    ICodeArtifactsFolders folders = provider.GetRequiredService<ICodeArtifactsFolders>();
    ISystemFolderStore store = provider.GetRequiredService<ISystemFolderStore>();
    IDiskProbe disk = provider.GetRequiredService<IDiskProbe>();
    IEditLockStore lockStore = provider.GetRequiredService<IEditLockStore>();
    IClock clock = provider.GetRequiredService<IClock>();
    Editor editor = frontEnd == FrontEnd.CommandLine ? Editor.Command() : Editor.Desktop();
    return new MachineCodeArtifacts(folders, store, disk, lockStore, clock, editor);
  }

  private static TaskCodeReads CodeReadsFrom(IServiceProvider provider)
  {
    List<ICodeAdapter> adapters = provider.GetServices<ICodeAdapter>().ToList();
    return new TaskCodeReads(adapters);
  }

  private static OpenSystemPorts PortsFrom(IServiceProvider provider, string? settingsFolderPath)
  {
    ISystemFolderStore store = provider.GetRequiredService<ISystemFolderStore>();
    ICodeLocationSettings settings = provider.GetRequiredService<ICodeLocationSettings>();
    IEditLockStore editLockStore = provider.GetRequiredService<IEditLockStore>();
    IClock clock = provider.GetRequiredService<IClock>();
    IFolderWatcher folderWatcher = provider.GetRequiredService<IFolderWatcher>();
    IHeartbeat heartbeat = provider.GetRequiredService<IHeartbeat>();
    IRecentPlans recentPlans = provider.GetRequiredService<IRecentPlans>();
    IPlanNoteStore noteStore = provider.GetRequiredService<IPlanNoteStore>();
    INoteAuthorFinder noteAuthorFinder = provider.GetRequiredService<INoteAuthorFinder>();
    CodeArtifactsPlaces codeArtifactsPlaces = provider.GetRequiredService<CodeArtifactsPlaces>();
    PlanningHelpFinder planningHelp = provider.GetRequiredService<PlanningHelpFinder>();

    return new OpenSystemPorts(
      store,
      settings,
      editLockStore,
      clock,
      folderWatcher,
      heartbeat,
      recentPlans,
      noteStore,
      noteAuthorFinder,
      codeArtifactsPlaces,
      settingsFolderPath,
      planningHelp);
  }

  private static SystemSessions SessionsFrom(IServiceProvider provider, FrontEnd frontEnd)
  {
    OpenSystemPorts ports = provider.GetRequiredService<OpenSystemPorts>();
    return new SystemSessions(ports, frontEnd);
  }
}
