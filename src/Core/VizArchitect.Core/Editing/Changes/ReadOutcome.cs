using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Editing.Changes;

/// <summary>
/// What reading one build unit's code gave: its nodes (with its members' method flows), the links
/// found in them and the build units its code references, or why it couldn't be read.
/// </summary>
public sealed class ReadOutcome
{
  private ReadOutcome(
    ItemId componentId,
    ItemId buildUnitId,
    IReadOnlyList<CodeNode> nodes,
    IReadOnlyList<Integration> links,
    IReadOnlyList<LinkEnd> sourceReferences,
    bool hasFlows,
    string? problem)
  {
    ComponentId = componentId;
    BuildUnitId = buildUnitId;
    Nodes = nodes;
    Links = links;
    SourceReferences = sourceReferences;
    HasFlows = hasFlows;
    Problem = problem;
  }

  /// <summary>The ID of the read build unit's component.</summary>
  public ItemId ComponentId { get; }

  /// <summary>The read build unit's ID.</summary>
  public ItemId BuildUnitId { get; }

  /// <summary>The public nodes found.</summary>
  public IReadOnlyList<CodeNode> Nodes { get; }

  /// <summary>The "calls", "inherits" and "implements" links found that start in those nodes.</summary>
  public IReadOnlyList<Integration> Links { get; }

  /// <summary>The build units its code references, for "source reference" links.</summary>
  public IReadOnlyList<LinkEnd> SourceReferences { get; }

  /// <summary>Whether the adapter read its members' method flows.</summary>
  public bool HasFlows { get; }

  /// <summary>Why the code couldn't be read, or null when it was.</summary>
  public string? Problem { get; }

  /// <summary>
  /// The code was read; <paramref name="hasFlows"/> says whether its members' method flows were too.
  /// </summary>
  public static ReadOutcome Read(
    ItemId componentId,
    ItemId buildUnitId,
    IReadOnlyList<CodeNode> nodes,
    IReadOnlyList<Integration> links,
    IReadOnlyList<LinkEnd> sourceReferences,
    bool hasFlows = false)
  {
    return new ReadOutcome(componentId, buildUnitId, nodes, links, sourceReferences, hasFlows, null);
  }

  /// <summary>
  /// The code couldn't be read, for this reason.
  /// </summary>
  public static ReadOutcome Failed(ItemId componentId, ItemId buildUnitId, string problem)
  {
    return new ReadOutcome(
      componentId,
      buildUnitId,
      Array.Empty<CodeNode>(),
      Array.Empty<Integration>(),
      Array.Empty<LinkEnd>(),
      false,
      problem);
  }
}
