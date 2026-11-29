using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// Works out what one code level of the map shows: the scope's children in the system's grouping,
/// and the breadcrumb path down to it. Read only; it changes nothing.
/// </summary>
public sealed class CodeMapBuilder
{
  private readonly SoftwareSystem system;
  private readonly CodeIndex index;
  private readonly CodeMapQuery query;

  private CodeMapBuilder(SoftwareSystem system, CodeIndex index, CodeMapQuery query)
  {
    this.system = system;
    this.index = index;
    this.query = query;
  }

  /// <summary>
  /// The code level a query asks for.
  /// </summary>
  /// <exception cref="DomainRuleException">The scope's component, build unit, package or node isn't there.</exception>
  public static CodeMap Build(
    SoftwareSystem system,
    CodeIndex index,
    CodeMapQuery query,
    IReadOnlyCollection<BuildUnitKey> markedNew)
  {
    CodeMapBuilder builder = new CodeMapBuilder(system, index, query);
    return builder.Build();
  }

  private CodeMap Build()
  {
    CodeBoxKey scopeBox = query.Scope.Box!;
    RequireScope(scopeBox);

    List<CodeMapBox> boxes = index
      .ChildrenOf(scopeBox.Owner, scopeBox.Key, query.Grouping)
      .Select(node => NodeBox(scopeBox.Owner, node))
      .ToList();

    return new CodeMap(boxes, Array.Empty<CodeMapLine>(), PathTo(scopeBox));
  }

  private void RequireScope(CodeBoxKey box)
  {
    if (!index.Has(box.Owner))
    {
      throw new DomainRuleException("There's no such build unit or package.");
    }

    if (box.Key is not null && index.NodeOf(box.Owner, box.Key) is null)
    {
      throw new DomainRuleException($"There's no code node \"{box.Key}\" here.");
    }
  }

  // The build unit or package, then each node holding the scope's node, then the node.
  private IReadOnlyList<CodeCrumb> PathTo(CodeBoxKey box)
  {
    CodeBoxKey ownerBox = new CodeBoxKey(box.Owner, null);
    List<CodeCrumb> path = new List<CodeCrumb> { new CodeCrumb(OwnerNameOf(box.Owner), CodeScope.ForBox(ownerBox)) };
    if (box.Key is null)
    {
      return path;
    }

    IEnumerable<CodeKey> keys = index.AncestorsOf(box.Owner, box.Key, query.Grouping).Append(box.Key);
    foreach (CodeKey key in keys)
    {
      CodeNode node = index.NodeOf(box.Owner, key)!;
      CodeBoxKey nodeBox = new CodeBoxKey(box.Owner, key);
      path.Add(new CodeCrumb(node.Name, CodeScope.ForBox(nodeBox)));
    }

    return path;
  }

  private string OwnerNameOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return system.Components
        .SelectMany(component => component.BuildUnits)
        .First(buildUnit => buildUnit.ComponentId == owner.ComponentId && buildUnit.Id == owner.BuildUnitId)
        .Name;
    }

    return system.ExternalPackages.First(package => package.Key == owner.PackageKey).Name;
  }

  private static CodeOwnership OwnershipOf(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return CodeOwnership.Viewed;
    }

    return CodeOwnership.External;
  }

  private static CodeMapBox NodeBox(CodeOwner owner, CodeNode node)
  {
    CodeBoxKey key = new CodeBoxKey(owner, node.Key);
    bool canExpand = node.Kind != CodeNodeKind.Member;

    return new CodeMapBox(
      key,
      node.Name,
      node.KindLabel,
      node.Kind,
      OwnershipOf(owner),
      canExpand,
      false,
      false,
      Array.Empty<CodeMapBox>(),
      null);
  }
}
