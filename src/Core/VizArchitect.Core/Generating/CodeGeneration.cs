using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// Generates build units' code through the registered language adapters. A run reads the build
/// units asked for, then every build unit their code uses that has never been generated (adding
/// the ones the system doesn't have yet), each at most once. It applies everything it read as one
/// <c>GenerateCodeChange</c>, so screens reload once.
/// </summary>
public sealed class CodeGeneration
{
  /// <summary>Why a build unit with no language adapter can't be generated.</summary>
  public const string NoAdapterProblem = "Pick a language adapter for this build unit before generating its code.";

  /// <summary>Why a build unit with no code path can't be generated.</summary>
  public const string NoCodePathProblem = "Set this build unit's code path before generating its code.";

  /// <summary>Why nothing can be generated without a code location.</summary>
  public const string NoCodeLocationProblem = "Set the system's code location before generating code.";

  /// <summary>Why a build unit whose adapter isn't installed can't be generated: {0} is its ID.</summary>
  public const string UnknownAdapterProblemFormat = "The language adapter \"{0}\" isn't available.";

  /// <summary>Why a build unit whose read failed unexpectedly has no new code: {0} is the error's message.</summary>
  public const string ReadFailedProblemFormat = "Reading this build unit's code failed: {0}";

  private readonly IReadOnlyList<ICodeAdapter> adapters;
  private readonly ICodeReads reads;
  private readonly IGenerationSettings settings;
  private readonly Func<DateTimeOffset> now;

  /// <summary>
  /// Creates the generator.
  /// </summary>
  /// <param name="adapters">Every registered language adapter.</param>
  /// <param name="reads">Reads each build unit's code, apart from the run.</param>
  /// <param name="settings">This machine's generation settings: how many build units are read at once.</param>
  /// <param name="now">Gives the time a run reads the code.</param>
  public CodeGeneration(IReadOnlyList<ICodeAdapter> adapters, ICodeReads reads, IGenerationSettings settings, Func<DateTimeOffset> now)
  {
    this.adapters = adapters;
    this.reads = reads;
    this.settings = settings;
    this.now = now;
  }

  /// <summary>
  /// Generates (or refreshes) these build units and every never-generated build unit their code
  /// uses, then applies it all as one change. Problems are saved on each build unit, not thrown.
  /// </summary>
  /// <param name="openSystem">The open system to generate in.</param>
  /// <param name="requested">The build units asked for.</param>
  /// <param name="progress">Told each stage started and member reached, with the run's counts.</param>
  /// <param name="buildUnitsAtOnce">How many build units to read at once, or null for this machine's setting.</param>
  /// <exception cref="DomainRuleException">A build unit isn't in the system, or a run is already going.</exception>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  public async Task Run(
    OpenSystem openSystem,
    IReadOnlyList<BuildUnitKey> requested,
    IProgress<GenerationProgressDto> progress,
    int? buildUnitsAtOnce = null)
  {
    RequireAtLeastOne(buildUnitsAtOnce);

    foreach (BuildUnitKey key in requested)
    {
      RequireBuildUnit(openSystem.System, key);
    }

    await RunFor(openSystem, requested, false, progress, buildUnitsAtOnce);
  }

  /// <summary>
  /// Refresh All: generates (or refreshes) every build unit that has a language adapter and a code
  /// path, and everything their code uses, then records when the system was refreshed.
  /// </summary>
  /// <param name="openSystem">The open system to refresh.</param>
  /// <param name="progress">Told each stage started and member reached, with the run's counts.</param>
  /// <param name="buildUnitsAtOnce">How many build units to read at once, or null for this machine's setting.</param>
  /// <exception cref="DomainRuleException">A run is already going.</exception>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  public async Task RunAll(OpenSystem openSystem, IProgress<GenerationProgressDto> progress, int? buildUnitsAtOnce = null)
  {
    RequireAtLeastOne(buildUnitsAtOnce);

    List<BuildUnitKey> readable = openSystem.System.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.LanguageAdapterId is not null && buildUnit.CodePath is not null)
      .Select(buildUnit => new BuildUnitKey(buildUnit.ComponentId, buildUnit.Id))
      .ToList();

    await RunFor(openSystem, readable, true, progress, buildUnitsAtOnce);
  }

  private async Task RunFor(
    OpenSystem openSystem,
    IReadOnlyList<BuildUnitKey> requested,
    bool isRefreshAll,
    IProgress<GenerationProgressDto> progress,
    int? buildUnitsAtOnce)
  {
    int atOnce = buildUnitsAtOnce ?? await settings.BuildUnitsAtOnce().ConfigureAwait(false);

    // Reading the code is slow and changes nothing, so only marking the run and applying what it
    // read hold the open system's write gate; other writes and the heartbeat go on in between.
    openSystem.Writes.Run(openSystem.BeginGenerating);
    try
    {
      ReadPool pool = new ReadPool(reads, atOnce);
      GenerationRun run = new GenerationRun(openSystem, adapters, pool, now(), progress);
      await run.ReadAll(requested).ConfigureAwait(false);
      openSystem.Writes.Run(() => run.Apply(isRefreshAll));
    }
    finally
    {
      openSystem.Writes.Run(openSystem.EndGenerating);
    }
  }

  private static void RequireAtLeastOne(int? buildUnitsAtOnce)
  {
    if (buildUnitsAtOnce is null)
    {
      return;
    }

    ArgumentOutOfRangeException.ThrowIfLessThan(buildUnitsAtOnce.Value, GenerationLimit.Minimum);
  }

  private static void RequireBuildUnit(SoftwareSystem system, BuildUnitKey key)
  {
    Component component = system.Components.FirstOrDefault(candidate => candidate.Id == key.ComponentId)
      ?? throw new DomainRuleException($"There's no component with the ID \"{key.ComponentId}\".");

    if (!component.BuildUnits.Any(buildUnit => buildUnit.Id == key.Id))
    {
      throw new DomainRuleException($"\"{component.Name}\" has no build unit with the ID \"{key.Id}\".");
    }
  }
}
