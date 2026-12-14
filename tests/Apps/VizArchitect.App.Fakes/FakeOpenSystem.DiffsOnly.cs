using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The Diffs Only marks of the fake: a test names the boxes, flow nodes and systems Core would mark
/// outside the open plan's diffs (and outside them with Primarily Nodes on), and the map reads and <see cref="Current"/> carry those marks while
/// a plan is open.
/// </summary>
public sealed partial class FakeOpenSystem
{
  /// <summary>The reason a diffs-only read is refused with no plan open.</summary>
  public const string DiffsOnlyNeedsAPlanReason = "Diffs only needs an open plan.";

  /// <summary>The code boxes Core would mark outside the open plan's diffs.</summary>
  public HashSet<CodeBoxRef> OutsideDiffs { get; } = new HashSet<CodeBoxRef>();

  /// <summary>The method flow nodes, by path, Core would mark outside the open plan's diffs.</summary>
  public HashSet<string> OutsideDiffsFlowPaths { get; } = new HashSet<string>();

  /// <summary>The system and external systems, by ID, Core would mark outside the open plan's diffs.</summary>
  public HashSet<ItemId> OutsideDiffsSystems { get; } = new HashSet<ItemId>();

  /// <summary>The code boxes Core would mark outside the open plan's diffs with Primarily Nodes on.</summary>
  public HashSet<CodeBoxRef> OutsidePrimaryDiffs { get; } = new HashSet<CodeBoxRef>();

  /// <summary>The method flow nodes, by path, Core would mark outside the open plan's diffs with Primarily Nodes on.</summary>
  public HashSet<string> OutsidePrimaryDiffsFlowPaths { get; } = new HashSet<string>();

  /// <summary>The system and external systems, by ID, Core would mark outside the open plan's diffs with Primarily Nodes on.</summary>
  public HashSet<ItemId> OutsidePrimaryDiffsSystems { get; } = new HashSet<ItemId>();

  // Refuses a diffs-only read with no plan open, as Core does.
  private void RequirePlanForDiffsOnly(bool isDiffsOnly)
  {
    if (isDiffsOnly && OpenPlanId is null)
    {
      throw new DomainRuleException(DiffsOnlyNeedsAPlanReason);
    }
  }

  // The map with each box marked; for a diffs-only read, without the outside boxes and their lines.
  private CodeMapDto WithDiffMarks(CodeMapDto map, bool isDiffsOnly)
  {
    if (OpenPlanId is null)
    {
      return map;
    }

    List<CodeBoxRef> neighbourRefs = new List<CodeBoxRef>();
    if (isDiffsOnly)
    {
      neighbourRefs = map.Lines
        .Where(line => OutsideDiffs.Contains(line.From) != OutsideDiffs.Contains(line.To))
        .SelectMany(line => new[] { line.From, line.To })
        .Where(end => !OutsideDiffs.Contains(end))
        .ToList();
    }

    List<CodeBoxDto> boxes = MarkedBoxes(map.Boxes, isDiffsOnly, neighbourRefs);
    List<CodeLineDto> lines = map.Lines.ToList();
    if (isDiffsOnly)
    {
      lines = lines.Where(line => !OutsideDiffs.Contains(line.From) && !OutsideDiffs.Contains(line.To)).ToList();
    }

    return map with { Boxes = boxes, Lines = lines };
  }

  private List<CodeBoxDto> MarkedBoxes(IReadOnlyList<CodeBoxDto> boxes, bool isDiffsOnly, List<CodeBoxRef> neighbourRefs)
  {
    List<CodeBoxDto> marked = new List<CodeBoxDto>();
    foreach (CodeBoxDto box in boxes)
    {
      bool isOutside = OutsideDiffs.Contains(box.Ref);
      if (isDiffsOnly && isOutside)
      {
        continue;
      }

      List<CodeBoxDto> children = MarkedBoxes(box.Children, isDiffsOnly, neighbourRefs);
      bool hasLeftOutNeighbors = isDiffsOnly && neighbourRefs.Contains(box.Ref);
      bool isOutsidePrimary = OutsidePrimaryDiffs.Contains(box.Ref);

      CodeBoxDto markedBox = box with
      {
        Children = children,
        IsOutsideDiffs = isOutside,
        HasLeftOutNeighbors = hasLeftOutNeighbors,
        IsOutsidePrimaryDiffs = isOutsidePrimary,
      };

      marked.Add(markedBox);
    }

    return marked;
  }

  // The flow with each node marked; for a diffs-only read, without the outside nodes.
  private MethodFlowDto WithDiffMarks(MethodFlowDto flow, bool isDiffsOnly)
  {
    if (OpenPlanId is null)
    {
      return flow;
    }

    FlowNodeDto root = MarkedNode(flow.Root, isDiffsOnly);
    return flow with { Root = root };
  }

  private FlowNodeDto MarkedNode(FlowNodeDto node, bool isDiffsOnly)
  {
    List<FlowBranchDto> branches = new List<FlowBranchDto>();
    bool hasLeftOutNeighbors = false;
    foreach (FlowBranchDto branch in node.Branches)
    {
      List<FlowNodeDto> kept = new List<FlowNodeDto>();
      foreach (FlowNodeDto child in branch.Nodes)
      {
        if (isDiffsOnly && OutsideDiffsFlowPaths.Contains(child.Path))
        {
          hasLeftOutNeighbors = true;
          continue;
        }

        kept.Add(MarkedNode(child, isDiffsOnly));
      }

      branches.Add(branch with { Nodes = kept });
    }

    bool isOutside = OutsideDiffsFlowPaths.Contains(node.Path);
    bool isOutsidePrimary = OutsidePrimaryDiffsFlowPaths.Contains(node.Path);

    return node with
    {
      Branches = branches,
      IsOutsideDiffs = isOutside,
      HasLeftOutNeighbors = hasLeftOutNeighbors,
      IsOutsidePrimaryDiffs = isOutsidePrimary,
    };
  }

  // The system with its own and its external systems' marks.
  private SystemDto WithDiffMarks(SystemDto system)
  {
    bool isPlanOpen = OpenPlanId is not null;
    List<ExternalSystemDto> externalSystems = system.ExternalSystems
      .Select(external => WithDiffMarks(external, isPlanOpen))
      .ToList();
    bool isSystemOutside = isPlanOpen && OutsideDiffsSystems.Contains(system.Id);
    bool isSystemOutsidePrimary = isPlanOpen && OutsidePrimaryDiffsSystems.Contains(system.Id);
    return system with { ExternalSystems = externalSystems, IsOutsideDiffs = isSystemOutside, IsOutsidePrimaryDiffs = isSystemOutsidePrimary };
  }

  private ExternalSystemDto WithDiffMarks(ExternalSystemDto external, bool isPlanOpen)
  {
    bool isOutside = isPlanOpen && OutsideDiffsSystems.Contains(external.Id);
    bool isOutsidePrimary = isPlanOpen && OutsidePrimaryDiffsSystems.Contains(external.Id);
    return external with { IsOutsideDiffs = isOutside, IsOutsidePrimaryDiffs = isOutsidePrimary };
  }
}
