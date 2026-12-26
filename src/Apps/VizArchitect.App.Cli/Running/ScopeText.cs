using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// How a scope, a box or a link end is written on the command line and in answers:
/// <c>world</c>, <c>system</c>, <c>region:&lt;id&gt;</c>, <c>component:&lt;id&gt;</c>, <c>build-unit:&lt;component&gt;/&lt;id&gt;</c>,
/// <c>package:&lt;name&gt;@&lt;version&gt;</c>, <c>node:&lt;owner&gt;#&lt;code key&gt;</c> (where
/// the owner is a <c>build-unit:</c> or <c>package:</c> box), for link ends,
/// <c>external-system:&lt;id&gt;</c> and, for a plan's changed links,
/// <c>link:&lt;source&gt;-&gt;&lt;target&gt;</c>.
/// </summary>
public static class ScopeText
{
  /// <summary>The open system.</summary>
  public const string SystemText = "system";

  /// <summary>The world view: the open system and its external systems.</summary>
  public const string WorldText = "world";

  private const string ComponentPrefix = "component:";
  private const string BuildUnitPrefix = "build-unit:";
  private const string PackagePrefix = "package:";
  private const string PackageGroupPrefix = "package-group:";
  private const string PackageInGroupPrefix = "package-in-group:";
  private const string NodePrefix = "node:";
  private const string ExternalSystemPrefix = "external-system:";
  private const string RegionPrefix = "region:";
  private const string NodeInRegionPrefix = "node-in-region:";
  private const string LinkPrefix = "link:";
  private const string LinePrefix = "line:";
  private const char LinePatternSeparator = ':';
  private const string LinkArrow = "->";
  private const string StepSeparator = " step ";
  private const char BuildUnitSeparator = '/';
  private const char NodeKeySeparator = '#';

  /// <summary>How each form is written, for error messages.</summary>
  public const string Forms =
    "world, system, component:<id>, build-unit:<component>/<id>, package:<name>@<version>, region:<id> or node:<build-unit or package>#<code key>";

  /// <summary>
  /// Reads a scope: the world view, the system, a component, or a box with a level of its own (not
  /// an external system).
  /// </summary>
  /// <exception cref="FormatException">The text isn't one of the forms.</exception>
  /// <exception cref="DomainRuleException">An ID or code key in it isn't valid.</exception>
  public static CodeScopeRef ParseScope(string text)
  {
    string trimmed = text.Trim();
    if (trimmed == WorldText)
    {
      return CodeScopeRef.ForWorld();
    }

    if (trimmed == SystemText)
    {
      return CodeScopeRef.ForSystem();
    }

    if (trimmed.StartsWith(ComponentPrefix, StringComparison.Ordinal))
    {
      string idText = trimmed.Substring(ComponentPrefix.Length);
      ItemId componentId = ItemId.Parse(idText);
      return CodeScopeRef.ForComponent(componentId);
    }

    if (trimmed.StartsWith(ExternalSystemPrefix, StringComparison.Ordinal))
    {
      throw NotAScopeOrBox(text);
    }

    CodeBoxRef box = ParseBox(trimmed);
    return CodeScopeRef.ForBox(box);
  }

  /// <summary>
  /// Reads a box: a component, an external system, a build unit, a package, a region or a code node.
  /// </summary>
  /// <exception cref="FormatException">The text isn't one of the forms.</exception>
  /// <exception cref="DomainRuleException">An ID or code key in it isn't valid.</exception>
  public static CodeBoxRef ParseBox(string text)
  {
    string trimmed = text.Trim();
    if (trimmed.StartsWith(ComponentPrefix, StringComparison.Ordinal))
    {
      string idText = trimmed.Substring(ComponentPrefix.Length);
      ItemId componentId = ItemId.Parse(idText);
      CodeOwnerRef component = CodeOwnerRef.ForComponent(componentId);
      return CodeBoxRef.ForOwner(component);
    }

    if (trimmed.StartsWith(RegionPrefix, StringComparison.Ordinal))
    {
      ItemId regionId = ItemId.Parse(trimmed.Substring(RegionPrefix.Length));
      CodeOwnerRef region = CodeOwnerRef.ForRegion(regionId);
      return CodeBoxRef.ForOwner(region);
    }

    if (trimmed.StartsWith(ExternalSystemPrefix, StringComparison.Ordinal))
    {
      ItemId externalSystemId = ItemId.Parse(trimmed.Substring(ExternalSystemPrefix.Length));
      CodeOwnerRef externalSystem = CodeOwnerRef.ForExternalSystem(externalSystemId);
      return CodeBoxRef.ForOwner(externalSystem);
    }

    if (trimmed.StartsWith(NodePrefix, StringComparison.Ordinal))
    {
      return ParseNode(trimmed.Substring(NodePrefix.Length));
    }

    CodeOwnerRef owner = ParseOwner(trimmed);
    return CodeBoxRef.ForOwner(owner);
  }

  /// <summary>
  /// Reads a build unit, written <c>build-unit:&lt;component&gt;/&lt;id&gt;</c>.
  /// </summary>
  /// <exception cref="FormatException">The text isn't a build unit.</exception>
  /// <exception cref="DomainRuleException">An ID in it isn't valid.</exception>
  public static BuildUnitRef ParseBuildUnit(string text)
  {
    string trimmed = text.Trim();
    if (!trimmed.StartsWith(BuildUnitPrefix, StringComparison.Ordinal))
    {
      throw NotABuildUnit(text);
    }

    string ids = trimmed.Substring(BuildUnitPrefix.Length);
    string[] parts = ids.Split(BuildUnitSeparator);
    if (parts.Length != 2)
    {
      throw NotABuildUnit(text);
    }

    ItemId componentId = ItemId.Parse(parts[0]);
    ItemId id = ItemId.Parse(parts[1]);
    return new BuildUnitRef(componentId, id);
  }

  /// <summary>
  /// Reads a code node's owner: a build unit, or a package written <c>package:&lt;name&gt;@&lt;version&gt;</c>.
  /// </summary>
  /// <exception cref="FormatException">The text isn't a build unit or package.</exception>
  /// <exception cref="DomainRuleException">An ID in it isn't valid.</exception>
  public static CodeOwnerRef ParseOwner(string text)
  {
    string trimmed = text.Trim();
    if (trimmed.StartsWith(PackagePrefix, StringComparison.Ordinal))
    {
      string packageKey = trimmed.Substring(PackagePrefix.Length);
      if (packageKey.Length == 0)
      {
        throw new FormatException($"\"{trimmed}\" names no package. Write it as package:<name>@<version>.");
      }

      return CodeOwnerRef.ForPackage(packageKey);
    }

    if (trimmed.StartsWith(BuildUnitPrefix, StringComparison.Ordinal))
    {
      BuildUnitRef buildUnit = ParseBuildUnit(trimmed);
      return CodeOwnerRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    }

    throw NotAScopeOrBox(text);
  }

  /// <summary>
  /// Reads one end of a link: <c>system</c> (the open system, whose ID is
  /// <paramref name="systemId"/>), <c>external-system:&lt;id&gt;</c>, <c>region:&lt;id&gt;</c>, a build unit or, for a link
  /// in a plan, a code node, whose kind <paramref name="codeKindOf"/> gives.
  /// </summary>
  /// <exception cref="FormatException">The text isn't a link end.</exception>
  /// <exception cref="DomainRuleException">An ID in it isn't valid, or the node can't be a link end.</exception>
  public static LinkEndRef ParseLinkEnd(string text, ItemId systemId, Func<CodeBoxRef, ItemKind> codeKindOf)
  {
    string trimmed = text.Trim();
    if (trimmed == SystemText)
    {
      return LinkEndRef.ForSystem(systemId);
    }

    if (trimmed.StartsWith(ExternalSystemPrefix, StringComparison.Ordinal))
    {
      string idText = trimmed.Substring(ExternalSystemPrefix.Length);
      ItemId externalSystemId = ItemId.Parse(idText);
      return LinkEndRef.ForExternalSystem(externalSystemId);
    }

    if (trimmed.StartsWith(RegionPrefix, StringComparison.Ordinal))
    {
      ItemId regionId = ItemId.Parse(trimmed.Substring(RegionPrefix.Length));
      return LinkEndRef.ForRegion(regionId);
    }

    if (trimmed.StartsWith(NodePrefix, StringComparison.Ordinal))
    {
      CodeBoxRef node = ParseNode(trimmed.Substring(NodePrefix.Length));
      return LinkEndRef.ForCode(codeKindOf(node), node.Owner, node.Key!);
    }

    BuildUnitRef buildUnit = ParseBuildUnit(trimmed);
    return LinkEndRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
  }

  /// <summary>
  /// Reads what a comment is on: a box (as <see cref="CliText.CommentTargetsArgument"/> lists), or a
  /// line written <c>line:&lt;pattern id&gt;:&lt;from box&gt;-&gt;&lt;to box&gt;</c>.
  /// </summary>
  /// <param name="text">The target as written.</param>
  /// <param name="systemId">The open system's ID, for <c>system</c>.</param>
  /// <param name="codeKindOf">The kind of a code node named.</param>
  /// <exception cref="FormatException">The text isn't a box or line.</exception>
  /// <exception cref="DomainRuleException">An ID or code key in it isn't valid.</exception>
  public static NoteTargetRef NoteTargetOf(string text, ItemId systemId, Func<CodeBoxRef, ItemKind> codeKindOf)
  {
    string trimmed = text.Trim();
    if (!trimmed.StartsWith(LinePrefix, StringComparison.Ordinal))
    {
      PlanItemRef item = NoteBoxOf(trimmed, systemId, codeKindOf);
      return NoteTargetRef.ForItem(item);
    }

    string line = trimmed.Substring(LinePrefix.Length);
    int patternEnd = line.IndexOf(LinePatternSeparator);
    int arrow = line.IndexOf(LinkArrow, StringComparison.Ordinal);
    if (patternEnd <= 0 || arrow < patternEnd)
    {
      throw new FormatException($"\"{trimmed}\" isn't a line. Write it as line:<pattern id>:<from box>-><to box>.");
    }

    ItemId patternId = ItemId.Parse(line.Substring(0, patternEnd));
    string fromText = line.Substring(patternEnd + 1, arrow - patternEnd - 1);
    string toText = line.Substring(arrow + LinkArrow.Length);
    PlanItemRef from = NoteBoxOf(fromText, systemId, codeKindOf);
    PlanItemRef to = NoteBoxOf(toText, systemId, codeKindOf);
    return NoteTargetRef.ForLine(new NoteLineRef(from, to, patternId));
  }

  /// <summary>
  /// Where a comment is made, from its targets: on them all, or with <paramref name="isInside"/>,
  /// inside the one box given or the world view with none.
  /// </summary>
  /// <exception cref="FormatException">No target without inside, more than one with it, or a line to comment inside.</exception>
  public static ThreadPlaceDto PlaceOf(IReadOnlyList<NoteTargetRef> targets, bool isInside)
  {
    if (!isInside)
    {
      if (targets.Count == 0)
      {
        throw new FormatException(CliText.CommentNeedsATargetReason);
      }

      return ThreadPlaceDto.OnItems(targets);
    }

    if (targets.Count == 0)
    {
      return ThreadPlaceDto.InsideWorld();
    }

    if (targets.Count > 1 || targets[0].Item is not PlanItemRef scope)
    {
      throw new FormatException(CliText.CommentInsideOneBoxReason);
    }

    return ThreadPlaceDto.InsideOf(scope);
  }

  /// <summary>
  /// Writes what a comment is on the way <see cref="NoteTargetOf"/> reads it.
  /// </summary>
  public static string Format(NoteTargetRef target)
  {
    if (target.Line is NoteLineRef line)
    {
      return LinePrefix + line.PatternId?.Value + LinePatternSeparator + Format(line.From) + LinkArrow + Format(line.To);
    }

    return Format(target.Item!.Value);
  }

  /// <summary>
  /// Writes a scope the way <see cref="ParseScope"/> reads it.
  /// </summary>
  public static string Format(CodeScopeRef scope)
  {
    if (scope.Box is CodeBoxRef box)
    {
      return Format(box);
    }

    if (scope.ComponentId is ItemId componentId)
    {
      return ComponentPrefix + componentId.Value;
    }

    if (scope.IsWorld)
    {
      return WorldText;
    }

    return SystemText;
  }

  /// <summary>
  /// Writes a box the way <see cref="ParseBox"/> reads it.
  /// </summary>
  public static string Format(CodeBoxRef box)
  {
    string owner = Format(box.Owner);
    if (box.Key is CodeKey key)
    {
      return NodePrefix + owner + NodeKeySeparator + key.Value;
    }

    return owner;
  }

  /// <summary>
  /// Writes a build unit the way <see cref="ParseBuildUnit"/> reads it.
  /// </summary>
  public static string Format(BuildUnitRef buildUnit)
  {
    return BuildUnitPrefix + buildUnit.ComponentId.Value + BuildUnitSeparator + buildUnit.Id.Value;
  }

  /// <summary>
  /// Writes a link end the way <see cref="ParseLinkEnd"/> reads it; an end on code is written as
  /// its node.
  /// </summary>
  public static string Format(LinkEndRef end)
  {
    if (end.Kind == ItemKind.System)
    {
      return SystemText;
    }

    if (end.Kind == ItemKind.ExternalSystem)
    {
      return ExternalSystemPrefix + end.Id?.Value;
    }

    if (end.Kind == ItemKind.Region)
    {
      return RegionPrefix + end.Id?.Value;
    }

    if (end.Kind == ItemKind.BuildUnit)
    {
      BuildUnitRef buildUnit = new BuildUnitRef(end.ComponentId!, end.Id!);
      return Format(buildUnit);
    }

    CodeBoxRef node = CodeBoxRef.ForNode(end.CodeOwner!.Value, end.CodeKey!);
    return Format(node);
  }

  /// <summary>
  /// Writes an item a plan changes in its group's form; a link is written
  /// <c>link:&lt;source&gt;-&gt;&lt;target&gt;</c>, a flow step <c>&lt;member&gt; step &lt;key&gt;</c>, and a
  /// node's place in a region <c>node-in-region:&lt;box&gt;</c>.
  /// </summary>
  public static string Format(PlanItemRef item)
  {
    if (item.StepKey is string stepKey && item.Box is CodeBoxRef member)
    {
      return Format(member) + StepSeparator + stepKey;
    }

    if (item.Link is IntegrationRef link)
    {
      return LinkPrefix + Format(link.Source) + LinkArrow + Format(link.Target);
    }

    if (item.Kind == ItemKind.RegionPlacement)
    {
      return NodeInRegionPrefix + Format(item.Box!.Value);
    }

    if (item.Box is CodeBoxRef box)
    {
      return Format(box);
    }

    return item.Kind switch
    {
      ItemKind.System => SystemText,
      ItemKind.Component => ComponentPrefix + item.Id!.Value,
      ItemKind.BuildUnit => Format(new BuildUnitRef(item.ComponentId!, item.Id!)),
      ItemKind.PackageGroup => PackageGroupPrefix + item.Id!.Value,
      ItemKind.PackageGroupMember => PackageInGroupPrefix + item.PackageName,
      ItemKind.Region => RegionPrefix + item.Id!.Value,
      _ => ExternalSystemPrefix + item.Id!.Value,
    };
  }

  private static string Format(CodeOwnerRef owner)
  {
    if (owner.BuildUnit is BuildUnitRef buildUnit)
    {
      return Format(buildUnit);
    }

    if (owner.PackageKey is string packageKey)
    {
      return PackagePrefix + packageKey;
    }

    if (owner.PackageGroupId is ItemId groupId)
    {
      return PackageGroupPrefix + groupId.Value;
    }

    if (owner.RegionId is ItemId regionId)
    {
      return RegionPrefix + regionId.Value;
    }

    if (owner.ExternalSystemId is ItemId externalSystemId)
    {
      return ExternalSystemPrefix + externalSystemId.Value;
    }

    if (owner.SystemId is not null)
    {
      return SystemText;
    }

    return ComponentPrefix + owner.ComponentId?.Value;
  }

  // A box a comment is on, in any form Format(PlanItemRef) writes but a link's.
  private static PlanItemRef NoteBoxOf(string text, ItemId systemId, Func<CodeBoxRef, ItemKind> codeKindOf)
  {
    string trimmed = text.Trim();
    int step = trimmed.IndexOf(StepSeparator, StringComparison.Ordinal);
    if (step >= 0)
    {
      CodeBoxRef member = ParseBox(trimmed.Substring(0, step));
      string stepKey = trimmed.Substring(step + StepSeparator.Length).Trim();
      return PlanItemRef.ForFlowStep(member, stepKey);
    }

    if (trimmed == SystemText)
    {
      return PlanItemRef.ForSystem(systemId);
    }

    if (trimmed.StartsWith(ExternalSystemPrefix, StringComparison.Ordinal))
    {
      ItemId id = ItemId.Parse(trimmed.Substring(ExternalSystemPrefix.Length));
      return PlanItemRef.ForExternalSystem(id);
    }

    if (trimmed.StartsWith(ComponentPrefix, StringComparison.Ordinal))
    {
      ItemId id = ItemId.Parse(trimmed.Substring(ComponentPrefix.Length));
      return PlanItemRef.ForComponent(id);
    }

    if (trimmed.StartsWith(PackageGroupPrefix, StringComparison.Ordinal))
    {
      ItemId id = ItemId.Parse(trimmed.Substring(PackageGroupPrefix.Length));
      return PlanItemRef.ForPackageGroup(id);
    }

    if (trimmed.StartsWith(RegionPrefix, StringComparison.Ordinal))
    {
      ItemId id = ItemId.Parse(trimmed.Substring(RegionPrefix.Length));
      return PlanItemRef.ForRegion(id);
    }

    if (trimmed.StartsWith(BuildUnitPrefix, StringComparison.Ordinal))
    {
      BuildUnitRef buildUnit = ParseBuildUnit(trimmed);
      return PlanItemRef.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    }

    CodeBoxRef box = ParseBox(trimmed);
    if (box.Key is null)
    {
      return PlanItemRef.ForBox(ItemKind.ExternalPackage, box);
    }

    ItemKind kind = codeKindOf(box);
    return PlanItemRef.ForBox(kind, box);
  }

  private static FormatException NotAScopeOrBox(string text)
  {
    return new FormatException($"\"{text}\" isn't a scope or box. Write one of: {Forms}.");
  }

  private static FormatException NotABuildUnit(string text)
  {
    return new FormatException($"\"{text}\" isn't a build unit. Write it as build-unit:<component>/<id>.");
  }

  private static CodeBoxRef ParseNode(string text)
  {
    int separator = text.IndexOf(NodeKeySeparator);
    if (separator < 0)
    {
      throw new FormatException($"\"{NodePrefix}{text}\" has no code key. Write it as node:<build-unit or package>#<code key>.");
    }

    string ownerText = text.Substring(0, separator);
    string keyText = text.Substring(separator + 1);
    CodeOwnerRef owner = ParseOwner(ownerText);
    CodeKey key = CodeKey.Parse(keyText);
    return CodeBoxRef.ForNode(owner, key);
  }
}
