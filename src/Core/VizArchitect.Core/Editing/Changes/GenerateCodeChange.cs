using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Applies one generation run: adds the build units it planned, sets each read build unit's
/// contents (or its "code not found" reason, keeping what it had), replaces the "source reference"
/// links found in its code, and merges the external packages read, dropping any nothing uses any
/// more and dropping those packages from their package groups (removing a group that leaves empty).
/// Nodes that are gone from the code leave their regions, which stay.
/// A Refresh All also records when the whole system was refreshed. Reading is slow and
/// happens before this change is made; applying it only uses what was read. The next save writes
/// each read build unit's code and own file, the added build units' files, the packages' files and,
/// after a Refresh All, the system's file, and the files of the groups and regions it changed, and deletes the
/// files of packages dropped and of groups removed.
/// </summary>
public sealed class GenerateCodeChange : ISystemChange
{
  private readonly IReadOnlyList<PlannedBuildUnit> plannedBuildUnits;
  private readonly IReadOnlyList<ReadOutcome> outcomes;
  private readonly IReadOnlyList<ExternalPackage> packagesRead;
  private readonly DateTimeOffset generatedAt;
  private readonly bool isRefreshAll;
  private List<ItemRef> filesToWrite = new List<ItemRef>();
  private List<ItemRef> filesToDelete = new List<ItemRef>();

  /// <summary>
  /// Creates the change for a run that has finished reading.
  /// </summary>
  /// <param name="plannedBuildUnits">The build units to add.</param>
  /// <param name="outcomes">What reading each build unit gave.</param>
  /// <param name="packagesRead">The packages the code read uses, each with the nodes it touches.</param>
  /// <param name="generatedAt">When the run read the code.</param>
  /// <param name="isRefreshAll">Whether the run was a Refresh All, which sets the system's last refreshed time.</param>
  public GenerateCodeChange(
    IReadOnlyList<PlannedBuildUnit> plannedBuildUnits,
    IReadOnlyList<ReadOutcome> outcomes,
    IReadOnlyList<ExternalPackage> packagesRead,
    DateTimeOffset generatedAt,
    bool isRefreshAll = false)
  {
    this.plannedBuildUnits = plannedBuildUnits;
    this.outcomes = outcomes;
    this.packagesRead = packagesRead;
    this.generatedAt = generatedAt;
    this.isRefreshAll = isRefreshAll;
  }

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToWrite => filesToWrite;

  /// <inheritdoc />
  public IReadOnlyList<ItemRef> FilesToDelete => filesToDelete;

  /// <inheritdoc />
  public ChangeSummary? Summary { get; private set; }

  /// <inheritdoc />
  public void ApplyTo(SoftwareSystem system)
  {
    filesToWrite = new List<ItemRef>();
    filesToDelete = new List<ItemRef>();

    PlacesInUse regionPlacesBefore = system.PlacesRegionsUse();
    AddPlannedBuildUnits(system);
    List<ReadOutcome> applied = outcomes.Where(outcome => HasBuildUnit(system, outcome)).ToList();
    foreach (ReadOutcome outcome in applied)
    {
      ApplyOutcome(system, outcome);
    }

    List<string> names = applied.Select(outcome => NameOf(system, outcome)).ToList();
    ChangeAction action = isRefreshAll ? ChangeAction.Refreshed : ChangeAction.Generated;
    Summary = ChangeSummary.ForMany(action, ItemKind.BuildUnit, names);

    MergePackages(system);
    PruneRegions(system, regionPlacesBefore);
    if (isRefreshAll)
    {
      system.SetLastRefreshedAt(generatedAt);
      filesToWrite.Add(ItemRef.TheLastRefresh);
    }
  }

  private void AddPlannedBuildUnits(SoftwareSystem system)
  {
    foreach (PlannedBuildUnit planned in plannedBuildUnits)
    {
      system.AddBuildUnit(planned.ComponentId, planned.Id, planned.Name, null, planned.CodePath, planned.LanguageAdapterId);
      filesToWrite.Add(ItemRef.ForBuildUnit(planned.ComponentId, planned.Id));
    }
  }

  private void ApplyOutcome(SoftwareSystem system, ReadOutcome outcome)
  {
    filesToWrite.Add(ItemRef.ForBuildUnitCode(outcome.ComponentId, outcome.BuildUnitId));
    if (outcome.Problem is not null)
    {
      system.SetBuildUnitCodeProblem(outcome.ComponentId, outcome.BuildUnitId, outcome.Problem);
      return;
    }

    BuildUnitCode code = new BuildUnitCode(generatedAt, null, outcome.Nodes, outcome.Links, outcome.HasFlows);
    system.SetBuildUnitCode(outcome.ComponentId, outcome.BuildUnitId, code);

    LinkEnd source = LinkEnd.ForBuildUnit(outcome.ComponentId, outcome.BuildUnitId);
    system.ReplaceCodeSourceReferences(source, outcome.SourceReferences);
    filesToWrite.Add(ItemRef.ForBuildUnit(outcome.ComponentId, outcome.BuildUnitId));
  }

  private void MergePackages(SoftwareSystem system)
  {
    IReadOnlyList<ExternalPackage> merged = PackageMerge.Merge(system.ExternalPackages, packagesRead, system.AllLinks());
    IEnumerable<string> keptKeys = merged.Select(package => package.Key);
    IEnumerable<string> droppedKeys = system.ExternalPackages
      .Select(package => package.Key)
      .Except(keptKeys);

    filesToWrite.AddRange(merged.Select(package => ItemRef.ForExternalPackage(package.Key)));
    filesToDelete.AddRange(droppedKeys.Select(ItemRef.ForExternalPackage));
    system.SetExternalPackages(merged);
    PrunePackageGroups(system);
  }

  private void PrunePackageGroups(SoftwareSystem system)
  {
    List<PackageGroup> before = system.PackageGroups.ToList();
    system.PrunePackageGroups();
    filesToWrite.AddRange(PackageGroupFiles.OfGroupsThatChanged(before, system.PackageGroups));
    filesToDelete.AddRange(PackageGroupFiles.OfGroupsRemoved(before, system.PackageGroups));
  }

  private void PruneRegions(SoftwareSystem system, PlacesInUse placesBefore)
  {
    List<Region> before = system.Regions.ToList();
    system.PruneRegionPlacements(placesBefore);
    filesToWrite.AddRange(RegionFiles.OfRegionsThatChanged(before, system.Regions));
  }

  private static string NameOf(SoftwareSystem system, ReadOutcome outcome)
  {
    return system.Components
      .Single(component => component.Id == outcome.ComponentId)
      .BuildUnits.Single(buildUnit => buildUnit.Id == outcome.BuildUnitId).Name;
  }

  private static bool HasBuildUnit(SoftwareSystem system, ReadOutcome outcome)
  {
    return system.Components
      .Where(component => component.Id == outcome.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .Any(buildUnit => buildUnit.Id == outcome.BuildUnitId);
  }
}
