using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Finding;

/// <summary>
/// Finds the system's components, build units and their code by part of a name, best match first:
/// the more of a name the search covers, the better. Among equal matches, the level's own boxes
/// come first, then the items inside them, then, when asked, everything else. Code follows the
/// grouping asked for. External packages aren't searched. Read only.
/// </summary>
public static class ItemFinder
{
  /// <summary>The most items one search gives, so a short search stays quick to show.</summary>
  public const int MaxResults = 200;

  /// <summary>
  /// The items whose name has <paramref name="search"/> in it, ignoring case and the spaces around
  /// it, by <see cref="MatchPercentOf"/>, highest first; then in the order <see cref="FoundPlace"/>
  /// lists them, and then in the system's order. Nothing for a blank search.
  /// </summary>
  /// <param name="system">The system searched.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="search">Part of the names wanted.</param>
  /// <param name="scope">The level being looked at: null for the system's own level.</param>
  /// <param name="searchesEntireSystem">Whether items outside the level are found too.</param>
  /// <param name="grouping">How build units' code is grouped, for where each item is placed.</param>
  /// <param name="kinds">Only items of these kinds are found; null finds every kind.</param>
  public static IReadOnlyList<FoundItem> Find(
    SoftwareSystem system,
    CodeIndex index,
    string search,
    CodeScope? scope,
    bool searchesEntireSystem,
    CodeGrouping grouping,
    IReadOnlyCollection<ItemKind>? kinds = null)
  {
    string text = search.Trim();
    if (text.Length == 0)
    {
      return Array.Empty<FoundItem>();
    }

    Search run = new Search(system, index, text, scope, grouping, kinds);
    return run.Items()
      .Where(item => searchesEntireSystem || item.Place != FoundPlace.ElsewhereInSystem)
      .OrderByDescending(item => MatchPercentOf(text, item.Name))
      .ThenBy(item => item.Place)
      .Take(MaxResults)
      .ToList();
  }

  /// <summary>
  /// How much of a name a search covers, as a whole percentage: 100 when the search is the whole
  /// name, less the more of the name it leaves out. Ignores the spaces around the search.
  /// </summary>
  public static int MatchPercentOf(string search, string name)
  {
    if (name.Length == 0)
    {
      return 0;
    }

    double covered = (double)search.Trim().Length / name.Length;
    return (int)Math.Round(Math.Min(covered, 1) * 100);
  }

  // One search: walks every component, its build units and their code, keeping the matches.
  private sealed class Search
  {
    private readonly SoftwareSystem system;
    private readonly CodeIndex index;
    private readonly string text;
    private readonly CodeScope? scope;
    private readonly CodeGrouping grouping;
    private readonly IReadOnlyCollection<ItemKind>? kinds;
    private readonly List<FoundItem> found = new List<FoundItem>();

    public Search(
      SoftwareSystem system,
      CodeIndex index,
      string text,
      CodeScope? scope,
      CodeGrouping grouping,
      IReadOnlyCollection<ItemKind>? kinds)
    {
      this.system = system;
      this.index = index;
      this.text = text;
      this.scope = scope;
      this.grouping = grouping;
      this.kinds = kinds;
    }

    public List<FoundItem> Items()
    {
      foreach (Component component in system.Components)
      {
        AddComponent(component);
      }

      return found;
    }

    private void AddComponent(Component component)
    {
      if (Wants(ItemKind.Component) && IsMatch(component.Name))
      {
        FoundPlace place = scope is null ? FoundPlace.CurrentLevel : FoundPlace.ElsewhereInSystem;
        found.Add(new FoundItem(component.Name, CodeMapBuilder.ComponentKindLabel, Array.Empty<string>(), place, null, component.Id, null));
      }

      if (!WantsBelowComponents())
      {
        return;
      }

      foreach (BuildUnit buildUnit in component.BuildUnits)
      {
        AddBuildUnit(component, buildUnit);
      }
    }

    private void AddBuildUnit(Component component, BuildUnit buildUnit)
    {
      List<string> context = new List<string> { component.Name };
      if (Wants(ItemKind.BuildUnit) && IsMatch(buildUnit.Name))
      {
        FoundPlace place = PlaceOfBuildUnit(component.Id);
        CodeScope level = CodeScope.ForComponent(component.Id);
        found.Add(new FoundItem(buildUnit.Name, CodeMapBuilder.BuildUnitKindLabel, context, place, level, buildUnit.Id, null));
      }

      CodeOwner owner = CodeOwner.ForBuildUnit(component.Id, buildUnit.Id);
      List<string> codeContext = context.Append(buildUnit.Name).ToList();
      AddNodesUnder(owner, null, new List<CodeKey>(), codeContext);
    }

    // Every node inside a node (or at the top of a build unit, for a null key), at any depth.
    private void AddNodesUnder(CodeOwner owner, CodeKey? parentKey, List<CodeKey> ancestors, List<string> context)
    {
      foreach (CodeNode node in index.ChildrenOf(owner, parentKey, grouping))
      {
        if (Wants(SoftwareSystem.ItemKindOf(node.Kind)) && IsMatch(node.Name))
        {
          FoundPlace place = PlaceOfNode(owner, parentKey, ancestors);
          CodeScope level = CodeScope.ForBox(new CodeBoxKey(owner, parentKey));
          CodeBoxKey box = new CodeBoxKey(owner, node.Key);
          found.Add(new FoundItem(node.Name, node.KindLabel, context, place, level, null, box, node.Kind));
        }

        List<CodeKey> nodeAncestors = ancestors.Append(node.Key).ToList();
        List<string> nodeContext = context.Append(node.Name).ToList();
        AddNodesUnder(owner, node.Key, nodeAncestors, nodeContext);
      }
    }

    private bool Wants(ItemKind kind) => kinds is null || kinds.Contains(kind);

    // A search for components only needn't walk every build unit's code.
    private bool WantsBelowComponents() => kinds is null || kinds.Any(kind => kind != ItemKind.Component);

    private FoundPlace PlaceOfBuildUnit(ItemId componentId)
    {
      if (scope is null)
      {
        return FoundPlace.InsideCurrentLevel;
      }

      if (scope.ComponentId == componentId)
      {
        return FoundPlace.CurrentLevel;
      }

      return FoundPlace.ElsewhereInSystem;
    }

    // A node is on the level when the level shows the inside of its parent, and inside it when
    // the level's box holds it at any depth.
    private FoundPlace PlaceOfNode(CodeOwner owner, CodeKey? parentKey, List<CodeKey> ancestors)
    {
      if (scope is null || scope.ComponentId == owner.ComponentId)
      {
        return FoundPlace.InsideCurrentLevel;
      }

      CodeBoxKey? scopeBox = scope.Box;
      if (scopeBox is null || scopeBox.Owner != owner)
      {
        return FoundPlace.ElsewhereInSystem;
      }

      if (scopeBox.Key == parentKey)
      {
        return FoundPlace.CurrentLevel;
      }

      if (scopeBox.Key is null || ancestors.Contains(scopeBox.Key))
      {
        return FoundPlace.InsideCurrentLevel;
      }

      return FoundPlace.ElsewhereInSystem;
    }

    private bool IsMatch(string name) => name.Contains(text, StringComparison.OrdinalIgnoreCase);
  }
}
