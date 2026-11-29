using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// The code files a build unit or component change touches: the files of build units that have
/// generated code, and the files of other build units whose code links end in something re-IDed.
/// </summary>
internal static class CodeFileRefs
{
  /// <summary>
  /// The code files, under this component's ID, of the build units that have generated code.
  /// </summary>
  public static IEnumerable<ItemRef> Of(ItemId componentId, IEnumerable<BuildUnit> buildUnits)
  {
    return buildUnits
      .Where(buildUnit => buildUnit.Code is not null)
      .Select(buildUnit => ItemRef.ForBuildUnitCode(componentId, buildUnit.Id));
  }

  /// <summary>
  /// The code files of build units, other than the ones left out, with a code link ending in
  /// something the owner test picks.
  /// </summary>
  public static IEnumerable<ItemRef> LinkingInto(
    SoftwareSystem system,
    Func<CodeOwner, bool> isTargetOwner,
    Func<BuildUnit, bool> isLeftOut)
  {
    return system.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.Code is not null && !isLeftOut(buildUnit))
      .Where(buildUnit => buildUnit.Code!.Links.Any(link => isTargetOwner(link.Target.CodeOwner!)))
      .Select(buildUnit => ItemRef.ForBuildUnitCode(buildUnit.ComponentId, buildUnit.Id));
  }
}
