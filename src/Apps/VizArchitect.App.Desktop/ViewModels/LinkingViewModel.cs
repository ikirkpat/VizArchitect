using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A link being drawn: the box and source point it started from, and what each other box on the
/// level would make of it, read from Core once after linking starts. Until those verdicts arrive
/// (<see cref="TargetsReady"/>), no box has a verdict.
/// </summary>
public sealed class LinkingViewModel
{
  private readonly TaskCompletionSource targetsReady = new TaskCompletionSource();

  /// <summary>
  /// Starts a link whose verdicts are still being worked out; <see cref="Fill"/> gives them.
  /// </summary>
  /// <param name="source">The box the link starts at.</param>
  /// <param name="sourcePoint">The source point it starts from.</param>
  public LinkingViewModel(MapBoxViewModel source, SourcePointDto sourcePoint)
  {
    Source = source;
    SourcePoint = sourcePoint;
  }

  /// <summary>
  /// Starts a link whose verdicts are known.
  /// </summary>
  /// <param name="source">The box the link starts at.</param>
  /// <param name="sourcePoint">The source point it starts from.</param>
  /// <param name="targets">What each other box on the level can do with it.</param>
  public LinkingViewModel(MapBoxViewModel source, SourcePointDto sourcePoint, LinkTargetsDto targets)
    : this(source, sourcePoint)
  {
    Fill(targets);
  }

  /// <summary>The box the link starts at.</summary>
  public MapBoxViewModel Source { get; }

  /// <summary>The source point it starts from.</summary>
  public SourcePointDto SourcePoint { get; }

  /// <summary>The pairs it can go through, and a verdict per other box; null until they arrive.</summary>
  public LinkTargetsDto? Targets { get; private set; }

  /// <summary>Ends once the verdicts have arrived, or Core couldn't give them.</summary>
  public Task TargetsReady => targetsReady.Task;

  /// <summary>
  /// Gives the verdicts Core worked out for the link.
  /// </summary>
  public void Fill(LinkTargetsDto targets)
  {
    Targets = targets;
    targetsReady.TrySetResult();
  }

  /// <summary>
  /// Ends the wait for verdicts Core couldn't give; no box gets one.
  /// </summary>
  public void Abandon() => targetsReady.TrySetResult();

  /// <summary>
  /// What a box would make of the link: the pair it would be linked through, or why it can't be
  /// the target. Null for the source itself, and for a box Core gave no verdict. Regions only link
  /// to regions, and one can have the same ID as another item.
  /// </summary>
  public LinkTargetDto? VerdictFor(MapBoxViewModel box)
  {
    if (box.Key == Source.Key || Targets is null || box.IsRegion != Source.IsRegion)
    {
      return null;
    }

    if (box.RegionId is ItemId regionId)
    {
      return Targets.Targets.TryGetValue(regionId, out LinkTargetDto regionVerdict) ? regionVerdict : null;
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
