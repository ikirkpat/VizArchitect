using System.Globalization;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Flows;

/// <summary>
/// Wraps runs of method flow nodes in class boxes: nodes in a row that stand for members of one
/// type share a box, a node for another type's member ends the run, and decisions, loops, try
/// blocks and exits between them don't. Members of the scoped member's own type get no box. An
/// inner function counts as a member of the type it's written in.
/// </summary>
public sealed class ClassBoxRuns
{
  private const string BoxIdPrefix = "box-";

  private readonly CodeIndex index;
  private readonly CodeBoxKey? scopedType;
  private readonly List<FlowClassBox> boxes = new List<FlowClassBox>();

  /// <summary>Starts grouping, with no boxes yet.</summary>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="scopedType">The type holding the scoped member, whose members get no box.</param>
  public ClassBoxRuns(CodeIndex index, CodeBoxKey? scopedType)
  {
    this.index = index;
    this.scopedType = scopedType;
  }

  /// <summary>Every box made so far, in the order they were made.</summary>
  public IReadOnlyList<FlowClassBox> Boxes => boxes;

  /// <summary>
  /// The sibling nodes, in order, each with the box it sits in.
  /// </summary>
  public IReadOnlyList<FlowTreeNode> Group(IReadOnlyList<FlowTreeNode> siblings)
  {
    List<FlowTreeNode> grouped = new List<FlowTreeNode>(siblings.Count);
    CodeBoxKey? runType = null;
    string? runBoxId = null;
    foreach (FlowTreeNode node in siblings)
    {
      CodeBoxKey? type = TypeOf(node);
      if (type is null)
      {
        grouped.Add(node);
        continue;
      }

      if (type != runType)
      {
        runType = type;
        runBoxId = type == scopedType ? null : NewBox(type);
      }

      grouped.Add(node with { ClassBoxId = runBoxId });
    }

    return grouped;
  }

  private string NewBox(CodeBoxKey type)
  {
    string id = BoxIdPrefix + boxes.Count.ToString(CultureInfo.InvariantCulture);
    boxes.Add(new FlowClassBox(id, type, FlowCopyKeys.OfType(type)));
    return id;
  }

  // The type a node's member is in; null for a node that stands for no member.
  private CodeBoxKey? TypeOf(FlowTreeNode node)
  {
    if (node.Box is not null)
    {
      return index.TypeHolding(node.Box);
    }

    if (node.Kind == FlowNodeKind.InnerFunction && node.Step is not null)
    {
      return index.TypeHolding(node.Step.Member);
    }

    return null;
  }
}
