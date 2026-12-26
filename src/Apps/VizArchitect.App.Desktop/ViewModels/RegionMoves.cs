using System.Globalization;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Moves items into regions and out of them, changes how regions are arranged, and removes them. When a move
/// would take other nodes out of their regions, or remove connections between regions, or when removing a
/// region would remove others with it, it lists them and asks first.
/// </summary>
public sealed class RegionMoves
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;

  /// <summary>
  /// Creates the moves of a map.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows refusals, and asks before anything is dropped.</param>
  /// <param name="activity">Runs the checks and the writes in the background.</param>
  public RegionMoves(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
  }

  /// <summary>
  /// Puts items in a region, or takes them out of theirs. Shows why when Core refuses. Gives whether
  /// they moved.
  /// </summary>
  /// <param name="items">The boxes of the nodes and regions.</param>
  /// <param name="regionId">The region they go in; null to take them out.</param>
  /// <param name="level">The map level it's done on.</param>
  /// <param name="places">Where to put regions there.</param>
  public Task<bool> Move(IReadOnlyList<CodeBoxRef> items, ItemId? regionId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places)
  {
    return CheckAndWrite(
      () => openSystem.MoveToRegionCheckFor(items, regionId),
      () => openSystem.MoveToRegion(items, regionId, level, places));
  }

  /// <summary>
  /// Puts a region in another's hollow middle. Shows why when Core refuses. Gives whether it moved.
  /// </summary>
  /// <param name="id">The region.</param>
  /// <param name="outerId">The region to put around it.</param>
  /// <param name="level">The map level it's done on.</param>
  public Task<bool> Surround(ItemId id, ItemId outerId, CodeScopeRef level)
  {
    return CheckAndWrite(
      () => openSystem.SurroundCheckFor(id, outerId),
      () => openSystem.SurroundRegion(id, outerId, level, Array.Empty<RegionPlaceDto>()));
  }

  /// <summary>
  /// Makes a change to regions that never drops anything. Shows why when Core refuses. Gives whether it
  /// was made.
  /// </summary>
  public async Task<bool> Write(Action change)
  {
    try
    {
      await activity.WriteInBackground(change);
      return true;
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }
  }

  /// <summary>
  /// Removes regions, after asking when others are nested in them. Shows why when Core refuses. Gives
  /// whether they were removed.
  /// </summary>
  /// <param name="ids">The regions that are removed.</param>
  /// <param name="removal">Removes them, with anything else that's removed in the same change.</param>
  public async Task<bool> Remove(IReadOnlyList<ItemId> ids, Action removal)
  {
    try
    {
      RegionRemovalCheckDto check = await activity.RunAside(() => openSystem.RegionRemovalCheckFor(ids));
      if (check.NestedRegions.Count > 0)
      {
        IEnumerable<string> lines = check.NestedRegions.Select(region => region.Name).Prepend(DialogText.NestedRegionsRemovedIntro);
        string question = string.Join(Environment.NewLine, lines);
        if (!await dialogs.Confirm(DialogText.RemoveRegionsTitle, question, DialogText.Remove))
        {
          return false;
        }
      }
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }

    return await Write(removal);
  }

  private async Task<bool> CheckAndWrite(Func<MoveToRegionCheckDto> checkFor, Action change)
  {
    try
    {
      MoveToRegionCheckDto check = await activity.RunAside(checkFor);
      if (check.RefusedReason is not null)
      {
        await dialogs.ShowError(check.RefusedReason);
        return false;
      }

      if (!await AskAbout(check.PlacementsDropped, check.ConnectionsDropped))
      {
        return false;
      }
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }

    return await Write(change);
  }

  /// <summary>
  /// Asks before nodes move into a parent that's in a region, such as build units into a component,
  /// when some would leave their own regions. Gives whether to go on; true when there's nothing to ask.
  /// </summary>
  /// <param name="nodes">The nodes that move.</param>
  /// <param name="toParent">What they move into.</param>
  /// <exception cref="DomainRuleException">Core can't read the move.</exception>
  public async Task<bool> ConfirmDrops(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent)
  {
    IReadOnlyList<PlacementDto> dropped = await activity.RunAside(() => openSystem.PlacementsDroppedByMove(nodes, toParent));
    return await ConfirmPlacementDrops(dropped);
  }

  /// <summary>
  /// Asks before a move takes these nodes out of their regions. Gives whether to go on; true when there
  /// are none.
  /// </summary>
  public Task<bool> ConfirmPlacementDrops(IReadOnlyList<PlacementDto> dropped) => AskAbout(dropped, Array.Empty<IntegrationDto>());

  private Task<bool> AskAbout(IReadOnlyList<PlacementDto> placements, IReadOnlyList<IntegrationDto> connections)
  {
    if (placements.Count == 0 && connections.Count == 0)
    {
      return Task.FromResult(true);
    }

    List<string> lines = new List<string>();
    if (placements.Count > 0)
    {
      lines.Add(DialogText.PlacementsDroppedIntro);
      lines.AddRange(placements.Select(TextOf));
    }

    if (connections.Count > 0)
    {
      lines.Add(DialogText.ConnectionsDroppedIntro);
      lines.AddRange(connections.Select(TextOf));
    }

    string question = string.Join(Environment.NewLine, lines);
    return dialogs.Confirm(DialogText.MoveDropsTitle, question, DialogText.Move);
  }

  private static string TextOf(PlacementDto placement)
  {
    return string.Format(CultureInfo.CurrentCulture, DialogText.PlacementDroppedFormat, placement.Name, placement.RegionName);
  }

  private string TextOf(IntegrationDto connection)
  {
    string source = RegionNameOf(connection.Link.Source);
    string target = RegionNameOf(connection.Link.Target);
    return string.Format(CultureInfo.CurrentCulture, DialogText.ConnectionDroppedFormat, source, connection.PatternName, target);
  }

  private string RegionNameOf(LinkEndRef end)
  {
    return openSystem.Current.Regions.FirstOrDefault(region => region.Id == end.Id)?.Name ?? end.Id!.Value;
  }
}
