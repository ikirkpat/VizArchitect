using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A build unit's generated contents: when they were last generated, why the code couldn't be read
/// the last time it was tried, the public nodes found, and the "calls", "inherits" and "implements"
/// links that start in them.
/// </summary>
public sealed class BuildUnitCode
{
  // Built on first use, since the nodes never change once given, and many copies are only ever
  // made to change links. Lazy's default mode makes it safe to read from any thread.
  private readonly Lazy<IReadOnlyDictionary<CodeKey, CodeNode>> nodesByKey;

  /// <summary>
  /// Creates a build unit's generated contents.
  /// </summary>
  /// <param name="lastGeneratedAt">When the contents were last generated, or null if they never were.</param>
  /// <param name="codeProblem">Why the code couldn't be read the last time it was tried, or null.</param>
  /// <param name="nodes">The public nodes found.</param>
  /// <param name="links">The links found that start in these nodes.</param>
  /// <param name="hasFlows">Whether its members' method flows were read; false for code read before flows were.</param>
  public BuildUnitCode(
    DateTimeOffset? lastGeneratedAt,
    string? codeProblem,
    IReadOnlyList<CodeNode> nodes,
    IReadOnlyList<Integration> links,
    bool hasFlows = false)
  {
    LastGeneratedAt = lastGeneratedAt;
    CodeProblem = codeProblem;
    Nodes = nodes;
    Links = links;
    HasFlows = hasFlows;
    nodesByKey = new Lazy<IReadOnlyDictionary<CodeKey, CodeNode>>(() => CodeNodeLookup.FirstByKey(nodes));
  }

  /// <summary>Whether its members' method flows were read; false for code read before flows were.</summary>
  public bool HasFlows { get; }

  /// <summary>When the contents were last generated, or null if they never were.</summary>
  public DateTimeOffset? LastGeneratedAt { get; }

  /// <summary>Why the code couldn't be read the last time it was tried ("code not found"), or null.</summary>
  public string? CodeProblem { get; }

  /// <summary>The public nodes found.</summary>
  public IReadOnlyList<CodeNode> Nodes { get; }

  /// <summary>The node with this key, or null when there's none.</summary>
  public CodeNode? NodeOf(CodeKey key) => nodesByKey.Value.GetValueOrDefault(key);

  /// <summary>The links found that start in these nodes.</summary>
  public IReadOnlyList<Integration> Links { get; }

  /// <summary>Whether the contents have been generated at least once.</summary>
  public bool HasBeenGenerated => LastGeneratedAt is not null;
}
