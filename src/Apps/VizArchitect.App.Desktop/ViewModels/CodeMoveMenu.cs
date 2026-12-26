using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The move items of a code level's box menu: Cut picks a code item to move under the open plan,
/// and Paste moves it into a box. Dropping code items' boxes onto another box moves them the same
/// way. The cut itself is the map's, shared by every level.
/// </summary>
public sealed class CodeMoveMenu
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly RegionMoves regionMoves;
  private readonly Func<CodeCut?> currentCut;
  private readonly Action<CodeBoxRef, string> startCut;
  private readonly Action clearCut;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows refusals and asks about package references left unused.</param>
  /// <param name="activity">Checks a paste in the background, with the map busy meanwhile.</param>
  /// <param name="currentCut">The map's cut item, if any.</param>
  /// <param name="startCut">Makes a code item the map's cut item: its box and its name.</param>
  /// <param name="clearCut">Ends the map's cut, once the item is pasted.</param>
  public CodeMoveMenu(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Func<CodeCut?> currentCut, Action<CodeBoxRef, string> startCut, Action clearCut)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    regionMoves = new RegionMoves(openSystem, dialogs, activity);
    this.currentCut = currentCut;
    this.startCut = startCut;
    this.clearCut = clearCut;
  }

  /// <summary>
  /// Whether a code item is cut, so Paste has something to move.
  /// </summary>
  public bool HasCut => currentCut() is not null;

  /// <summary>
  /// Cut for a code item's box, grayed out with no plan open; and Paste for any code box, grayed
  /// out unless something is cut and Core said it may go into that box. Nothing for other boxes.
  /// </summary>
  /// <param name="box">The box the menu is for.</param>
  /// <param name="openToShow">Opens the box Paste moves into, so the item shows inside it.</param>
  public IReadOnlyList<MapMenuItemViewModel> ItemsFor(MapBoxViewModel? box, Action<CodeBoxRef>? openToShow = null)
  {
    List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
    if (box?.Node is not CodeBoxRef target)
    {
      return items;
    }

    if (CanMove(box))
    {
      RelayCommand cut = new RelayCommand(() => Cut(box), () => openSystem.OpenPlanId is not null);
      items.Add(new MapMenuItemViewModel(MapText.Cut, cut));
    }

    AsyncRelayCommand paste = new AsyncRelayCommand(() => Paste(target, openToShow), () => IsAllowedTarget(target));
    items.Add(new MapMenuItemViewModel(MapText.Paste, paste));
    return items;
  }

  /// <summary>
  /// Makes the box's code item the map's cut item. Does nothing for a box that isn't a code item's.
  /// </summary>
  public void Cut(MapBoxViewModel box)
  {
    if (!CanMove(box))
    {
      return;
    }

    startCut(box.Node!.Value, box.Name);
  }

  /// <summary>
  /// Moves the cut item into the target: shows why when Core refuses, asks about each package
  /// reference the move leaves unused, then moves it and ends the cut. The links are checked in
  /// the background, and so is the move itself. Does nothing when nothing is cut.
  /// </summary>
  /// <param name="target">The box it moves into.</param>
  /// <param name="openToShow">
  /// Opens the target's box before the move, so the item shows inside it once the level reloads.
  /// </param>
  public async Task Paste(CodeBoxRef target, Action<CodeBoxRef>? openToShow = null)
  {
    if (currentCut() is not CodeCut cut)
    {
      return;
    }

    if (KnownRefusalOf(cut, target) is string knownReason)
    {
      await dialogs.ShowError(knownReason);
      return;
    }

    openToShow?.Invoke(target);
    if (await Move(cut.Node, target))
    {
      clearCut();
    }
  }

  /// <summary>
  /// Moves a code item into the target, as Paste and a drop onto a box do. Gives whether it moved.
  /// </summary>
  public Task<bool> Move(CodeBoxRef node, CodeBoxRef target) => MoveAll(new[] { node }, target);

  /// <summary>
  /// Moves code items into the target, one after another, as a drop of several boxes does: checks
  /// every move in the background first, and when Core refuses any, shows why and moves none; then
  /// asks before any of them leaves its region, and about each package reference the moves leave unused, and moves them in the background. The
  /// loading bar shows at once while they're checked, and again while they're moved.
  /// Gives whether they moved.
  /// </summary>
  public async Task<bool> MoveAll(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef target)
  {
    try
    {
      (IReadOnlyList<CodeMoveCheckDto> checks, IReadOnlyList<PlacementDto> dropped) = await CheckMoves(nodes, target);
      if (checks.FirstOrDefault(check => check.RefusedReason is not null) is CodeMoveCheckDto refused)
      {
        await dialogs.ShowError(refused.RefusedReason!);
        return false;
      }

      if (!await regionMoves.ConfirmPlacementDrops(dropped))
      {
        return false;
      }

      bool removesUnusedLinks = await AskAboutUnusedLinks(checks);
      await activity.Run(async () =>
      {
        activity.ShowBar();
        await activity.WriteInBackground(() =>
        {
          foreach (CodeBoxRef node in nodes)
          {
            openSystem.MoveCodeNode(node, target, removesUnusedLinks);
          }
        });
      });
      return true;
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }
  }

  /// <summary>
  /// Where Ctrl+V pastes: into the selected box, or into the level's scope when nothing is selected.
  /// </summary>
  public static CodeBoxRef? TargetOf(MapBoxViewModel? selected, CodeScopeRef scope)
  {
    return selected is null ? scope.Box : selected.Node;
  }

  /// <summary>
  /// Whether the box is a code item's, which can be moved: not a build unit's or package's.
  /// </summary>
  public static bool CanMove(MapBoxViewModel box) => box.Node?.Key is not null;

  /// <summary>
  /// The dragged items that move into the target: those not inside another dragged item, which
  /// they move with, and not in the target already.
  /// </summary>
  /// <param name="dragged">The code items' boxes dragged.</param>
  /// <param name="target">The box they're dropped on.</param>
  public static IReadOnlyList<MapBoxViewModel> ItemsToMove(IReadOnlyList<MapBoxViewModel> dragged, MapBoxViewModel target)
  {
    HashSet<string> insideOthers = dragged
      .SelectMany(item => item.WithDescendants().Skip(1))
      .Select(box => box.Key)
      .ToHashSet();
    HashSet<string> alreadyIn = target.Children.Select(child => child.Key).ToHashSet();
    return dragged
      .Where(item => !insideOthers.Contains(item.Key) && !alreadyIn.Contains(item.Key))
      .ToList();
  }

  private bool IsAllowedTarget(CodeBoxRef target)
  {
    CodeCut? cut = currentCut();
    if (openSystem.OpenPlanId is null || cut?.Targets is null)
    {
      return false;
    }

    return cut.Targets.RefusedReasons.TryGetValue(target, out string? reason) && reason is null;
  }

  // Why Core already said the item can't go there; null while that's still being checked, or for
  // a box it wasn't asked about, which the paste's own check answers.
  private static string? KnownRefusalOf(CodeCut cut, CodeBoxRef target)
  {
    if (cut.Targets is null || !cut.Targets.RefusedReasons.TryGetValue(target, out string? reason))
    {
      return null;
    }

    return reason;
  }

  // What Core says of each move, and the nodes the moves take out of their regions, read together so
  // the loading bar shows once.
  private async Task<(IReadOnlyList<CodeMoveCheckDto> Checks, IReadOnlyList<PlacementDto> Dropped)> CheckMoves(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef target)
  {
    IReadOnlyList<CodeMoveCheckDto> checks = Array.Empty<CodeMoveCheckDto>();
    IReadOnlyList<PlacementDto> dropped = Array.Empty<PlacementDto>();
    await activity.Run(async () =>
    {
      activity.ShowBar();
      (checks, dropped) = await activity.RunInBackground(() =>
      {
        List<CodeMoveCheckDto> found = nodes.Select(node => openSystem.CodeMoveCheckFor(node, target)).ToList();
        return (found, openSystem.PlacementsDroppedByMove(nodes, target));
      });
    });
    return (checks, dropped);
  }

  // One question per reference left unused, even when several moves leave it unused.
  private async Task<bool> AskAboutUnusedLinks(IReadOnlyList<CodeMoveCheckDto> checks)
  {
    bool removesUnusedLinks = false;
    foreach (CodeMoveLinkDto link in checks.SelectMany(check => check.LinksLeftUnused).Distinct())
    {
      string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveUnusedReferenceQuestionFormat, link.SourceName, link.TargetName);
      bool isConfirmed = await dialogs.Confirm(DialogText.RemoveUnusedReferenceTitle, question, DialogText.RemoveUnusedReferenceConfirm);
      removesUnusedLinks = removesUnusedLinks || isConfirmed;
    }

    return removesUnusedLinks;
  }
}
