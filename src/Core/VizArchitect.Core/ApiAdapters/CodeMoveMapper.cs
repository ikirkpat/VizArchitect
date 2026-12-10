using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Maps the verdicts on a code item's move to the Api's shapes.
/// </summary>
public static class CodeMoveMapper
{
  /// <summary>
  /// The verdict on one move, with the name of the owner the item leaves and each link's ends'
  /// names.
  /// </summary>
  public static CodeMoveCheckDto ToDto(CodeMoveVerdict verdict, CodeOwner fromOwner, SoftwareSystem system, PlannedSystem? planned)
  {
    string fromOwnerName = CodePaths.OwnerNameOf(system, fromOwner);
    List<CodeMoveLinkDto> added = verdict.LinksAdded.Select(link => ToDto(link, system, planned)).ToList();
    List<CodeMoveLinkDto> unused = verdict.LinksUnused.Select(link => ToDto(link, system, planned)).ToList();
    return new CodeMoveCheckDto(verdict.RefusedReason, fromOwnerName, added, unused);
  }

  /// <summary>
  /// The verdict on every target, by the box the Api names it with.
  /// </summary>
  public static CodeMoveTargetsDto ToDto(CodeMoveTargets targets)
  {
    Dictionary<CodeBoxRef, string?> reasons = targets.RefusedReasons
      .ToDictionary(target => ToBox(target.Key), target => target.Value);
    return new CodeMoveTargetsDto(reasons);
  }

  private static CodeMoveLinkDto ToDto(Integration link, SoftwareSystem system, PlannedSystem? planned)
  {
    IntegrationDto dto = SystemMapper.ToDto(link, planned);
    string sourceName = BuildUnitNameOf(system, link.Source);
    string targetName = BuildUnitNameOf(system, link.Target);
    return new CodeMoveLinkDto(dto, sourceName, targetName);
  }

  private static string BuildUnitNameOf(SoftwareSystem system, LinkEnd end)
  {
    CodeOwner owner = CodeOwner.ForBuildUnit(end.ComponentId!, end.Id!);
    return CodePaths.OwnerNameOf(system, owner);
  }

  private static CodeBoxRef ToBox(CodeMoveTarget target)
  {
    CodeOwnerRef owner = SystemMapper.ToRef(target.Owner);
    return new CodeBoxRef(owner, target.Parent);
  }
}
