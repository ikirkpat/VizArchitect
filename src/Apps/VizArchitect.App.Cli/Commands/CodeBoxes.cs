using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Finds a code item's box on the level that shows it: the level of its parent, or of its build
/// unit or package when it's at the top.
/// </summary>
public static class CodeBoxes
{
  /// <summary>
  /// The level a node is a box on: the step before it on the path down to it.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such node.</exception>
  public static CodeScopeRef LevelOf(IOpenSystem openSystem, CodeBoxRef node)
  {
    CodeMapDto map = MapOf(openSystem, CodeScopeRef.ForBox(node));
    if (map.Path.Count < 2)
    {
      throw new DomainRuleException(string.Format(CliText.NoBoxFormat, ScopeText.Format(node)));
    }

    return map.Path[map.Path.Count - 2].Scope;
  }

  /// <summary>
  /// The level a node with this parent is a box on.
  /// </summary>
  public static CodeScopeRef LevelUnder(CodeOwnerRef owner, CodeKey? parent)
  {
    CodeBoxRef box = parent is null ? CodeBoxRef.ForOwner(owner) : CodeBoxRef.ForNode(owner, parent);
    return CodeScopeRef.ForBox(box);
  }

  /// <summary>
  /// A node's box as it is now.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such node.</exception>
  public static CodeBoxDto Of(IOpenSystem openSystem, CodeBoxRef node)
  {
    CodeScopeRef level = LevelOf(openSystem, node);
    return WithRef(openSystem, level, node)
      ?? throw new DomainRuleException(string.Format(CliText.NoBoxFormat, ScopeText.Format(node)));
  }

  /// <summary>
  /// The kind of item a node is, as a plan names it: a namespace, folder, file, type or member.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such node.</exception>
  public static ItemKind ItemKindOf(IOpenSystem openSystem, CodeBoxRef node)
  {
    CodeBoxDto box = Of(openSystem, node);
    return box.Kind switch
    {
      CodeNodeKind.Namespace => ItemKind.Namespace,
      CodeNodeKind.Folder => ItemKind.CodeFolder,
      CodeNodeKind.File => ItemKind.CodeFile,
      CodeNodeKind.Member => ItemKind.Member,
      _ => ItemKind.Type,
    };
  }

  /// <summary>
  /// The kind of link end a node is: a type or a member.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such node, or it isn't a type or member.</exception>
  public static ItemKind LinkKindOf(IOpenSystem openSystem, CodeBoxRef node)
  {
    CodeBoxDto box = Of(openSystem, node);
    if (box.Kind == CodeNodeKind.Type)
    {
      return ItemKind.Type;
    }

    if (box.Kind == CodeNodeKind.Member)
    {
      return ItemKind.Member;
    }

    throw new DomainRuleException(string.Format(CliText.NotALinkEndFormat, ScopeText.Format(node)));
  }

  /// <summary>
  /// The box for <paramref name="node"/> on <paramref name="level"/>, or null if it isn't there.
  /// </summary>
  public static CodeBoxDto? WithRef(IOpenSystem openSystem, CodeScopeRef level, CodeBoxRef node)
  {
    return AllOn(openSystem, level).FirstOrDefault(box => box.Ref == node);
  }

  /// <summary>
  /// The box of <paramref name="owner"/>'s with this name and kind label on
  /// <paramref name="level"/>, or null if there's none. A box the plan changes wins over one it
  /// doesn't, for names used twice (such as overloads).
  /// </summary>
  public static CodeBoxDto? Named(IOpenSystem openSystem, CodeScopeRef level, CodeOwnerRef owner, string name, string kindLabel)
  {
    List<CodeBoxDto> named = AllOn(openSystem, level)
      .Where(box => box.Ref.Owner == owner && box.Ref.Key is not null && box.Name == name.Trim() && box.KindLabel == kindLabel)
      .ToList();

    return named.FirstOrDefault(IsChangedByPlan) ?? named.FirstOrDefault();
  }

  private static bool IsChangedByPlan(CodeBoxDto box)
  {
    return box.PlanStatus is PlanStatusDto status && status.Statuses.Any(status => status != PlanStatus.Unchanged);
  }

  private static IEnumerable<CodeBoxDto> AllOn(IOpenSystem openSystem, CodeScopeRef level)
  {
    CodeMapDto map = MapOf(openSystem, level);
    return map.Boxes.SelectMany(WithChildren);
  }

  private static IEnumerable<CodeBoxDto> WithChildren(CodeBoxDto box)
  {
    return box.Children.SelectMany(WithChildren).Prepend(box);
  }

  private static CodeMapDto MapOf(IOpenSystem openSystem, CodeScopeRef level)
  {
    CodeMapRequest request = new CodeMapRequest(level, Array.Empty<CodeBoxRef>(), false);
    return openSystem.CodeMapFor(request);
  }
}
