using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// Moves build units, with their code, to another component, all or none; ones already there stay.
/// A build unit's file name carries its component's ID, so the next save writes each moved build
/// unit's file (and code file) under the new component and deletes the old ones, and rewrites the
/// files of build units whose links point at a moved one, the code files whose code links end in
/// one, the package groups whose home followed one, and the regions one left.
/// </summary>
public sealed class MoveBuildUnitsChange : ISystemChange
{
  private readonly IReadOnlyList<BuildUnitKey> buildUnits;
  private readonly ItemId toComponentId;
  private IReadOnlyList<ItemRef> filesToWrite = Array.Empty<ItemRef>();
  private IReadOnlyList<ItemRef> filesToDelete = Array.Empty<ItemRef>();

  /// <summary>
  /// Creates the change that moves <paramref name="buildUnits"/> to the component with
  /// <paramref name="toComponentId"/>.
  /// </summary>
  public MoveBuildUnitsChange(IReadOnlyList<BuildUnitKey> buildUnits, ItemId toComponentId)
  {
    this.buildUnits = buildUnits;
    this.toComponentId = toComponentId;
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
    IReadOnlyList<BuildUnitKey> moving = system.MovesNeeded(buildUnits, toComponentId);
    List<BuildUnit> before = moving.Select(key => system.BuildUnitWithId(key.ComponentId, key.Id)).ToList();
    List<PackageGroup> groupsBefore = system.PackageGroups.ToList();
    List<Region> regionsBefore = system.Regions.ToList();

    system.MoveBuildUnits(buildUnits, toComponentId);

    List<BuildUnit> after = before.Select(buildUnit => system.BuildUnitWithId(toComponentId, buildUnit.Id)).ToList();
    filesToDelete = OldFilesOf(before);
    IEnumerable<ItemRef> regionFiles = RegionFiles.OfRegionsThatChanged(regionsBefore, system.Regions);
    filesToWrite = NewFilesOf(system, after, groupsBefore).Concat(regionFiles).ToList();

    List<string> names = before.Select(buildUnit => buildUnit.Name).ToList();
    string targetName = system.ComponentWithId(toComponentId).Name;
    Summary = ChangeSummary.ForMany(ChangeAction.Moved, ItemKind.BuildUnit, names, targetName);
  }

  private static IReadOnlyList<ItemRef> OldFilesOf(IReadOnlyList<BuildUnit> before)
  {
    IEnumerable<ItemRef> buildUnitFiles = before.Select(buildUnit => ItemRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id));
    IEnumerable<ItemRef> codeFiles = before
      .Where(buildUnit => buildUnit.Code is not null)
      .Select(buildUnit => ItemRef.ForBuildUnitCode(buildUnit.ComponentId, buildUnit.Id));

    return buildUnitFiles.Concat(codeFiles).ToList();
  }

  // The moved build units' own files, then the files of what points at them.
  private IReadOnlyList<ItemRef> NewFilesOf(SoftwareSystem system, IReadOnlyList<BuildUnit> after, IReadOnlyList<PackageGroup> groupsBefore)
  {
    IEnumerable<ItemRef> buildUnitFiles = after.Select(buildUnit => ItemRef.ForBuildUnit(toComponentId, buildUnit.Id));
    IEnumerable<ItemRef> codeFiles = CodeFileRefs.Of(toComponentId, after);

    IEnumerable<LinkEnd> sources = after
      .SelectMany(buildUnit => system.SourcesLinkingTo(LinkEnd.ForBuildUnit(toComponentId, buildUnit.Id)))
      .Distinct();

    HashSet<CodeOwner> movedOwners = after.Select(buildUnit => CodeOwner.ForBuildUnit(toComponentId, buildUnit.Id)).ToHashSet();
    IEnumerable<ItemRef> codeFilesLinkingIn = CodeFileRefs.LinkingInto(
      system,
      owner => movedOwners.Contains(owner),
      buildUnit => after.Contains(buildUnit));

    IEnumerable<ItemRef> groupFiles = PackageGroupFiles.OfGroupsThatChanged(groupsBefore, system.PackageGroups);

    return buildUnitFiles
      .Concat(codeFiles)
      .Concat(LinkFiles.Of(sources))
      .Concat(codeFilesLinkingIn)
      .Concat(groupFiles)
      .Distinct()
      .ToList();
  }
}
