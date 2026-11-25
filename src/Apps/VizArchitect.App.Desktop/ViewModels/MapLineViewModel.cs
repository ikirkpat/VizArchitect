using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One link's line on a map level: an arrow from its source box to its target box, labeled with
/// its pattern's name.
/// </summary>
public sealed class MapLineViewModel
{
  /// <summary>
  /// Creates the line for a link.
  /// </summary>
  /// <param name="link">The link it shows.</param>
  /// <param name="sourceKey">The key of the box the arrow starts at.</param>
  /// <param name="targetKey">The key of the box the arrow points at.</param>
  /// <param name="label">The text shown on the line: the link's pattern name.</param>
  public MapLineViewModel(IntegrationRef link, string sourceKey, string targetKey, string label)
  {
    Link = link;
    SourceKey = sourceKey;
    TargetKey = targetKey;
    Label = label;
  }

  /// <summary>The link the line shows.</summary>
  public IntegrationRef Link { get; }

  /// <summary>The key of the box the arrow starts at.</summary>
  public string SourceKey { get; }

  /// <summary>The key of the box the arrow points at.</summary>
  public string TargetKey { get; }

  /// <summary>The text shown on the line: the link's pattern name.</summary>
  public string Label { get; }
}
