using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Fakes;

/// <summary>
/// The Show Only Diffs marks of the fake: a test names the boxes, flow nodes and systems Core would
/// mark outside the open plan's diffs, for each Primarily Nodes and Show Removed setting, and the code
/// lines it would mark wholly removed. The map reads and <see cref="Current"/> carry those marks
/// while a plan is open.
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

  /// <summary>The code boxes Core would mark outside the open plan's diffs with Show Removed off.</summary>
  public HashSet<CodeBoxRef> OutsideDiffsLessRemoved { get; } = new HashSet<CodeBoxRef>();

  /// <summary>The method flow nodes, by path, Core would mark outside the open plan's diffs with Show Removed off.</summary>
  public HashSet<string> OutsideDiffsLessRemovedFlowPaths { get; } = new HashSet<string>();

  /// <summary>The system and external systems, by ID, Core would mark outside the open plan's diffs with Show Removed off.</summary>
  public HashSet<ItemId> OutsideDiffsLessRemovedSystems { get; } = new HashSet<ItemId>();

  /// <summary>The code boxes Core would mark outside the open plan's diffs with Primarily Nodes on and Show Removed off.</summary>
  public HashSet<CodeBoxRef> OutsidePrimaryDiffsLessRemoved { get; } = new HashSet<CodeBoxRef>();

  /// <summary>The method flow nodes, by path, Core would mark outside the open plan's diffs with Primarily Nodes on and Show Removed off.</summary>
  public HashSet<string> OutsidePrimaryDiffsLessRemovedFlowPaths { get; } = new HashSet<string>();

  /// <summary>The system and external systems, by ID, Core would mark outside the open plan's diffs with Primarily Nodes on and Show Removed off.</summary>
  public HashSet<ItemId> OutsidePrimaryDiffsLessRemovedSystems { get; } = new HashSet<ItemId>();

  /// <summary>The code lines, by their two ends, Core would mark wholly removed under the open plan.</summary>
  public HashSet<(CodeBoxRef From, CodeBoxRef To)> WhollyRemovedLines { get; } = new HashSet<(CodeBoxRef From, CodeBoxRef To)>();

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
    List<CodeLineDto> lines = map.Lines
      .Select(line => line with { IsWhollyRemoved = WhollyRemovedLines.Contains((line.From, line.To)) })
      .ToList();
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
      DiffMarksDto diffMarks = MarksOf(box.Ref);

      CodeBoxDto markedBox = box with
      {
        Children = children,
        DiffMarks = diffMarks,
        HasLeftOutNeighbors = hasLeftOutNeighbors,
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

    DiffMarksDto diffMarks = FlowMarksOf(node.Path);

    return node with
    {
      Branches = branches,
      DiffMarks = diffMarks,
      HasLeftOutNeighbors = hasLeftOutNeighbors,
    };
  }

  // The system with its own and its external systems' marks.
  private SystemDto WithDiffMarks(SystemDto system)
  {
    bool isPlanOpen = OpenPlanId is not null;
    List<ExternalSystemDto> externalSystems = system.ExternalSystems
      .Select(external => WithDiffMarks(external, isPlanOpen))
      .ToList();
    if (!isPlanOpen)
    {
      return system with { ExternalSystems = externalSystems };
    }

    DiffMarksDto systemMarks = SystemMarksOf(system.Id);
    return system with { ExternalSystems = externalSystems, DiffMarks = systemMarks };
  }

  private ExternalSystemDto WithDiffMarks(ExternalSystemDto external, bool isPlanOpen)
  {
    if (!isPlanOpen)
    {
      return external;
    }

    DiffMarksDto diffMarks = SystemMarksOf(external.Id);
    return external with { DiffMarks = diffMarks };
  }

  private DiffMarksDto MarksOf(CodeBoxRef box)
  {
    bool isOutside = OutsideDiffs.Contains(box);
    bool isOutsidePrimary = OutsidePrimaryDiffs.Contains(box);
    bool isOutsideLessRemoved = OutsideDiffsLessRemoved.Contains(box);
    bool isOutsidePrimaryLessRemoved = OutsidePrimaryDiffsLessRemoved.Contains(box);
    return new DiffMarksDto(isOutside, isOutsidePrimary, isOutsideLessRemoved, isOutsidePrimaryLessRemoved);
  }

  private DiffMarksDto FlowMarksOf(string path)
  {
    bool isOutside = OutsideDiffsFlowPaths.Contains(path);
    bool isOutsidePrimary = OutsidePrimaryDiffsFlowPaths.Contains(path);
    bool isOutsideLessRemoved = OutsideDiffsLessRemovedFlowPaths.Contains(path);
    bool isOutsidePrimaryLessRemoved = OutsidePrimaryDiffsLessRemovedFlowPaths.Contains(path);
    return new DiffMarksDto(isOutside, isOutsidePrimary, isOutsideLessRemoved, isOutsidePrimaryLessRemoved);
  }

  private DiffMarksDto SystemMarksOf(ItemId id)
  {
    bool isOutside = OutsideDiffsSystems.Contains(id);
    bool isOutsidePrimary = OutsidePrimaryDiffsSystems.Contains(id);
    bool isOutsideLessRemoved = OutsideDiffsLessRemovedSystems.Contains(id);
    bool isOutsidePrimaryLessRemoved = OutsidePrimaryDiffsLessRemovedSystems.Contains(id);
    return new DiffMarksDto(isOutside, isOutsidePrimary, isOutsideLessRemoved, isOutsidePrimaryLessRemoved);
  }
}
