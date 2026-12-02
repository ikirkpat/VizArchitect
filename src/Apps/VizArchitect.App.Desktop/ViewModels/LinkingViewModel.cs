using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A link being drawn: the box and source point it started from, and what each other box on the
/// level would make of it, read from Core once when linking started.
/// </summary>
public sealed class LinkingViewModel
{
  /// <summary>
  /// Starts a link.
  /// </summary>
  /// <param name="source">The box the link starts at.</param>
  /// <param name="sourcePoint">The source point it starts from.</param>
  /// <param name="targets">What each other box on the level can do with it.</param>
  public LinkingViewModel(MapBoxViewModel source, SourcePointDto sourcePoint, LinkTargetsDto targets)
  {
    Source = source;
    SourcePoint = sourcePoint;
    Targets = targets;
  }

  /// <summary>The box the link starts at.</summary>
  public MapBoxViewModel Source { get; }

  /// <summary>The source point it starts from.</summary>
  public SourcePointDto SourcePoint { get; }

  /// <summary>The pairs it can go through, and a verdict per other box.</summary>
  public LinkTargetsDto Targets { get; }

  /// <summary>
  /// What a box would make of the link: the pair it would be linked through, or why it can't be
  /// the target. Null for the source itself, and for a box Core gave no verdict.
  /// </summary>
  public LinkTargetDto? VerdictFor(MapBoxViewModel box)
  {
    if (box.Key == Source.Key)
    {
      return null;
    }

    if (box.Node is CodeBoxRef node && Targets.CodeTargets is not null)
    {
      return Targets.CodeTargets.TryGetValue(node, out LinkTargetDto codeVerdict) ? codeVerdict : null;
    }

    if (box.Id is null || !Targets.Targets.TryGetValue(box.Id, out LinkTargetDto verdict))
    {
      return null;
    }

    return verdict;
  }
}
