using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>region</c> commands.
/// </summary>
public sealed class RegionCommands
{
  private const string GroupName = "region";
  private const string PlaceName = "place";
  private const string TakeOutName = "take-out";
  private const string ArrangeName = "arrange";
  private const string ShareEquallyName = "share-equally";
  private const string BoxesArgumentName = "boxes";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public RegionCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>region</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.RegionsGroup);
    group.Add(BuildList());
    group.Add(BuildShow());
    group.Add(BuildAdd());
    group.Add(BuildEdit());
    group.Add(BuildRemove());
    group.Add(BuildRevert());
    group.Add(BuildPlace());
    group.Add(BuildTakeOut());
    group.Add(BuildArrange());
    group.Add(BuildShareEqually());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.RegionsListCommand,
      CliText.RegionsListResult,
      ResultFields.Regions,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, openSystem =>
      {
        SystemDto system = openSystem.Current;
        List<RegionOutput> regions = system.Regions.Select(region => OutputMapper.RegionOf(region, system)).ToList();
        return new RegionListOutput(regions);
      });
    });

    return command;
  }

  private Command BuildShow()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.RegionsShowCommand,
      CliText.RegionsResult,
      ResultFields.Region,
      CommandFailures.ReadOne);

    command.Add(idArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      return runner.Read(call, openSystem => Answer(openSystem, idText));
    });

    return command;
  }

  private Command BuildAdd()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> nameOption = ItemOptions.Name(true);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<RegionShape?> shapeOption = new Option<RegionShape?>(OptionNames.Shape) { Description = CliText.RegionsShapeOption };
    Option<bool> hollowOption = new Option<bool>(OptionNames.Hollow) { Description = CliText.RegionsHollowOption };
    Option<string?> colorOption = new Option<string?>(OptionNames.Color) { Description = CliText.RegionsColorOption };
    Option<string?> parentOption = new Option<string?>(OptionNames.Parent) { Description = CliText.RegionsParentOption };
    Option<bool> subRegionOption = new Option<bool>(OptionNames.SubRegion) { Description = CliText.RegionsSubRegionOption };
    Option<string?> middleOfOption = new Option<string?>(OptionNames.MiddleOf) { Description = CliText.RegionsMiddleOfOption };
    Option<string?> levelOption = new Option<string?>(OptionNames.Level) { Description = CliText.RegionsAddLevelOption };

    CliCommand command = new CliCommand(
      CommandNames.Add,
      CliText.RegionsAddCommand,
      CliText.RegionsResult,
      ResultFields.Region,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(shapeOption);
    command.Add(hollowOption);
    command.Add(colorOption);
    command.Add(parentOption);
    command.Add(subRegionOption);
    command.Add(middleOfOption);
    command.Add(levelOption);
    command.Add(options.Session);
    GivenOptions.RefuseTogether(command, middleOfOption, parentOption);
    GivenOptions.RefuseTogether(command, subRegionOption, shapeOption, hollowOption, middleOfOption);
    command.Validators.Add(result =>
    {
      if (GivenOptions.IsGiven(result, subRegionOption) && !GivenOptions.IsGiven(result, parentOption))
      {
        result.AddError(CliText.SubRegionNeedsParentReason);
      }
    });
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string name = parseResult.GetRequiredValue(nameOption)!;
      string? description = OptionalText.Of(parseResult.GetValue(descriptionOption));
      RegionShape shape = parseResult.GetValue(shapeOption) ?? RegionShape.Rectangle;
      bool isHollow = parseResult.GetValue(hollowOption);
      string? colorText = OptionalText.Of(parseResult.GetValue(colorOption));
      string? parentText = OptionalText.Of(parseResult.GetValue(parentOption));
      bool isSubRegion = parseResult.GetValue(subRegionOption);
      string? outerText = OptionalText.Of(parseResult.GetValue(middleOfOption));
      string levelText = OptionalText.Of(parseResult.GetValue(levelOption)) ?? ScopeText.SystemText;

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId id = ItemId.Parse(idText);
          RegionColor? color = colorText is null ? null : RegionColor.Parse(colorText);
          ItemId? parentId = parentText is null ? null : ItemId.Parse(parentText);
          ItemId? outerId = outerText is null ? null : ItemId.Parse(outerText);
          CodeScopeRef level = ScopeText.ParseScope(levelText);
          if (isSubRegion)
          {
            openSystem.AddSubRegion(id, name, description, color, ItemId.Parse(parentText ?? string.Empty), level);
            return;
          }

          openSystem.AddRegion(id, name, description, shape, isHollow, color, parentId, outerId, level, null);
        },
        openSystem => Answer(openSystem, idText));
    });

    return command;
  }

  private Command BuildEdit()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> newIdOption = ItemOptions.NewId();
    Option<string?> nameOption = ItemOptions.Name(false);
    Option<string?> descriptionOption = ItemOptions.Description();
    Option<RegionShape?> shapeOption = new Option<RegionShape?>(OptionNames.Shape) { Description = CliText.RegionsEditShapeOption };
    Option<bool?> hollowOption = new Option<bool?>(OptionNames.Hollow) { Description = CliText.RegionsEditHollowOption };
    Option<string?> colorOption = new Option<string?>(OptionNames.Color) { Description = CliText.RegionsEditColorOption };
    Option<string?> parentOption = new Option<string?>(OptionNames.Parent) { Description = CliText.RegionsEditParentOption };
    Option<bool> subRegionOption = new Option<bool>(OptionNames.SubRegion) { Description = CliText.RegionsEditSubRegionOption };
    Option<string?> middleOfOption = new Option<string?>(OptionNames.MiddleOf) { Description = CliText.RegionsEditMiddleOfOption };

    CliCommand command = new CliCommand(
      CommandNames.Edit,
      CliText.RegionsEditCommand,
      CliText.RegionsChangedResult,
      ResultFields.ChangedRegion,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(newIdOption);
    command.Add(nameOption);
    command.Add(descriptionOption);
    command.Add(shapeOption);
    command.Add(hollowOption);
    command.Add(colorOption);
    command.Add(parentOption);
    command.Add(subRegionOption);
    command.Add(middleOfOption);
    command.Add(options.Session);
    GivenOptions.RefuseTogether(command, middleOfOption, parentOption);
    GivenOptions.RefuseTogether(command, subRegionOption, shapeOption, hollowOption, middleOfOption);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string finalIdText = parseResult.GetValue(newIdOption) ?? idText;
      string? name = parseResult.GetValue(nameOption);
      string? descriptionText = parseResult.GetValue(descriptionOption);
      RegionShape? shape = parseResult.GetValue(shapeOption);
      bool? isHollow = parseResult.GetValue(hollowOption);
      string? colorText = parseResult.GetValue(colorOption);
      string? parentText = parseResult.GetValue(parentOption);
      bool isSubRegion = parseResult.GetValue(subRegionOption);
      string? outerText = parseResult.GetValue(middleOfOption);
      DroppedOutput dropped = NothingDropped();

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId id = ItemId.Parse(idText);
          ItemId finalId = ItemId.Parse(finalIdText);
          IReadOnlyList<RegionDto> before = openSystem.Current.Regions;
          if (parentText is not null)
          {
            dropped = PutIn(openSystem, Find(openSystem, id), OptionalId(parentText), isSubRegion);
          }

          if (outerText is not null)
          {
            dropped = PutInMiddle(openSystem, id, OptionalId(outerText));
          }

          if (isSubRegion && !Find(openSystem, id).IsSubRegion)
          {
            openSystem.MakeSubRegion(id);
          }

          // Read after the moves, which may give it a shape or take it away.
          RegionDto current = Find(openSystem, id);
          RegionDto edited = current with
          {
            Id = finalId,
            Name = name ?? current.Name,
            Description = OptionalText.Edited(descriptionText, current.Description),
            Shape = shape ?? current.Shape,
            IsHollow = isHollow ?? current.IsHollow,
            Color = colorText is null ? current.Color : RegionColor.Parse(colorText),
          };
          if (edited != current)
          {
            openSystem.EditRegion(id, finalId, edited.Name, edited.Description, edited.Shape, edited.IsHollow, edited.Color);
          }

          IReadOnlyList<RegionDto> beforeWithNewId = before.Select(region => WithNewId(region, id, finalId)).ToList();
          dropped = dropped with { Surroundings = MoveReports.SurroundingsEnded(beforeWithNewId, openSystem.Current.Regions) };
        },
        openSystem => new ChangedRegionOutput(Answer(openSystem, finalIdText).Region, dropped));
    });

    return command;
  }

  private Command BuildRemove()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();

    CliCommand command = new CliCommand(
      CommandNames.Remove,
      CliText.RegionsRemoveCommand,
      CliText.RegionsRemovedResult,
      ResultFields.RemovedRegions,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      RemovedRegionsOutput? removed = null;

      return runner.Change(
        call,
        openSystem =>
        {
          ItemId id = ItemId.Parse(idText);
          RegionRemovalCheckDto check = openSystem.RegionRemovalCheckFor(new[] { id });
          List<string> regionIds = check.NestedRegions.Select(region => region.Id.Value).Prepend(id.Value).ToList();
          removed = new RemovedRegionsOutput(regionIds, check.Connections.Select(OutputMapper.LinkOf).ToList());
          openSystem.RemoveRegion(id);
        },
        openSystem => removed!);
    });

    return command;
  }

  // With --node, only that node's place in the region; without, the region and the nodes placed in it.
  private Command BuildRevert()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string?> nodeOption = new Option<string?>(OptionNames.Node) { Description = CliText.RegionsRevertNodeOption };

    CliCommand command = new RevertVerb(options, runner).Build(
      CliText.RegionsRevertCommand,
      (parseResult, openSystem) =>
      {
        string? nodeText = parseResult.GetValue(nodeOption);
        if (nodeText is not null)
        {
          return PlanItemRef.ForRegionPlacement(ScopeText.ParseBox(nodeText));
        }

        return PlanItemRef.ForRegion(ItemId.Parse(parseResult.GetRequiredValue(idArgument)));
      },
      idArgument);
    command.Add(nodeOption);
    return command;
  }

  private Command BuildPlace()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Argument<string[]> boxesArgument = BoxesArgument();

    CliCommand command = new CliCommand(
      PlaceName,
      CliText.RegionsPlaceCommand,
      CliText.RegionsChangedResult,
      ResultFields.ChangedRegion,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(boxesArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string[] boxTexts = parseResult.GetRequiredValue(boxesArgument);
      DroppedOutput? dropped = null;

      return runner.Change(
        call,
        openSystem => dropped = Move(openSystem, boxTexts, ItemId.Parse(idText)),
        openSystem => new ChangedRegionOutput(Answer(openSystem, idText).Region, dropped!));
    });

    return command;
  }

  private Command BuildTakeOut()
  {
    Argument<string[]> boxesArgument = BoxesArgument();

    CliCommand command = new CliCommand(
      TakeOutName,
      CliText.RegionsTakeOutCommand,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Change);

    command.Add(boxesArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string[] boxTexts = parseResult.GetRequiredValue(boxesArgument);

      return runner.Change(
        call,
        openSystem => Move(openSystem, boxTexts, null),
        openSystem => new EmptyOutput());
    });

    return command;
  }

  private Command BuildArrange()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string> levelOption = LevelOption();
    ArrangementOptions arrangement = new ArrangementOptions();
    Option<string?> afterOption = new Option<string?>(OptionNames.After) { Description = CliText.RegionsAfterOption };
    Option<bool> resetOption = new Option<bool>(OptionNames.Reset) { Description = CliText.RegionsResetOption };

    CliCommand command = new CliCommand(
      ArrangeName,
      CliText.RegionsArrangeCommand,
      CliText.RegionsChangedResult,
      ResultFields.ChangedRegion,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(levelOption);
    arrangement.AddTo(command);
    command.Add(afterOption);
    command.Add(resetOption);
    command.Add(options.Session);
    GivenOptions.RefuseTogether(command, resetOption, arrangement.All.Append<Option>(afterOption).ToArray());
    command.Validators.Add(result =>
    {
      if (!arrangement.IsAnyGiven(result) && !GivenOptions.IsGiven(result, afterOption) && !GivenOptions.IsGiven(result, resetOption))
      {
        result.AddError(CliText.NothingToArrangeReason);
      }
    });
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string levelText = parseResult.GetRequiredValue(levelOption);
      string? afterText = parseResult.GetValue(afterOption);
      bool shouldReset = parseResult.GetValue(resetOption);
      IReadOnlyList<RegionDto> before = Array.Empty<RegionDto>();

      return runner.Change(
        call,
        openSystem =>
        {
          before = openSystem.Current.Regions;
          RegionDto region = Find(openSystem, ItemId.Parse(idText));
          CodeScopeRef level = ScopeText.ParseScope(levelText);
          if (shouldReset)
          {
            openSystem.ResetRegions(level, new[] { region.Id });
            return;
          }

          if (arrangement.IsAnyGiven(parseResult.CommandResult))
          {
            RegionArrangementDto changed = arrangement.ChangedFrom(ArrangementOf(region, level, before), parseResult);
            openSystem.ArrangeRegions(level, new[] { new RegionPlaceDto(region.Id, changed) });
          }

          if (afterText is not null)
          {
            ItemId? afterId = afterText.Length == 0 ? null : ItemId.Parse(afterText);
            openSystem.MoveSubRegion(region.Id, afterId, level);
          }
        },
        openSystem => new ChangedRegionOutput(Answer(openSystem, idText).Region, OnlySurroundings(before, openSystem)));
    });

    return command;
  }

  private Command BuildShareEqually()
  {
    Argument<string> idArgument = ItemOptions.IdArgument();
    Option<string> levelOption = LevelOption();

    CliCommand command = new CliCommand(
      ShareEquallyName,
      CliText.RegionsShareEquallyCommand,
      CliText.RegionsResult,
      ResultFields.Region,
      CommandFailures.Change);

    command.Add(idArgument);
    command.Add(levelOption);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string idText = parseResult.GetRequiredValue(idArgument);
      string levelText = parseResult.GetRequiredValue(levelOption);

      return runner.Change(
        call,
        openSystem => openSystem.ShareRegionEqually(ItemId.Parse(idText), ScopeText.ParseScope(levelText), null),
        openSystem => Answer(openSystem, idText));
    });

    return command;
  }

  private static Option<string> LevelOption()
  {
    return new Option<string>(OptionNames.Level) { Description = CliText.RegionsLevelOption, Required = true };
  }

  // How a region is arranged on a level now. One in a hollow region's middle has that middle's size.
  private static RegionArrangementDto ArrangementOf(RegionDto region, CodeScopeRef level, IReadOnlyList<RegionDto> regions)
  {
    RegionArrangementDto saved = SavedArrangementOf(region, level);
    if (regions.FirstOrDefault(outer => outer.Id == region.SurroundedById) is not RegionDto around)
    {
      return saved;
    }

    RegionArrangementDto outerArrangement = SavedArrangementOf(around, level);
    return saved with { Width = outerArrangement.MiddleWidth, Height = outerArrangement.MiddleHeight };
  }

  private static RegionArrangementDto SavedArrangementOf(RegionDto region, CodeScopeRef level)
  {
    return region.Levels.FirstOrDefault(saved => saved.Level == level)?.Arrangement ?? new RegionArrangementDto();
  }

  private static DroppedOutput OnlySurroundings(IReadOnlyList<RegionDto> before, IOpenSystem openSystem)
  {
    IReadOnlyList<DroppedSurroundingOutput> ended = MoveReports.SurroundingsEnded(before, openSystem.Current.Regions);
    return NothingDropped() with { Surroundings = ended };
  }

  private static DroppedOutput NothingDropped()
  {
    return new DroppedOutput(Array.Empty<DroppedPlacementOutput>(), Array.Empty<LinkOutput>(), Array.Empty<DroppedSurroundingOutput>());
  }

  private static ItemId? OptionalId(string text) => OptionalText.Of(text) is string idText ? ItemId.Parse(idText) : null;

  // Puts a region in another, or takes it out. One that's already there, as asked, isn't moved, since that
  // would lose its place.
  private static DroppedOutput PutIn(IOpenSystem openSystem, RegionDto region, ItemId? parentId, bool isSubRegion)
  {
    bool isThere = region.SurroundedById is null && region.ParentId == parentId && (isSubRegion || !region.IsSubRegion);
    if (isThere)
    {
      return NothingDropped();
    }

    CodeBoxRef[] items = { CodeBoxRef.ForOwner(CodeOwnerRef.ForRegion(region.Id)) };
    DroppedOutput dropped = MoveReports.DroppedByRegionMove(openSystem, items, parentId);
    openSystem.MoveToRegion(items, parentId, CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    return dropped;
  }

  private static DroppedOutput PutInMiddle(IOpenSystem openSystem, ItemId id, ItemId? outerId)
  {
    DroppedOutput dropped = OutputMapper.DroppedOf(openSystem.SurroundCheckFor(id, outerId));
    openSystem.SurroundRegion(id, outerId, CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    return dropped;
  }

  private static RegionDto WithNewId(RegionDto region, ItemId currentId, ItemId id)
  {
    return region with
    {
      Id = region.Id == currentId ? id : region.Id,
      MiddleRegionId = region.MiddleRegionId == currentId ? id : region.MiddleRegionId,
    };
  }

  private static Argument<string[]> BoxesArgument()
  {
    return new Argument<string[]>(BoxesArgumentName)
    {
      Description = CliText.RegionsBoxesArgument,
      Arity = ArgumentArity.OneOrMore,
    };
  }

  // Moves the items into the region, or out of theirs with none, and gives what that dropped. The
  // level only matters for where regions are put, and the map's layout places these.
  private static DroppedOutput Move(IOpenSystem openSystem, string[] boxTexts, ItemId? regionId)
  {
    List<CodeBoxRef> items = boxTexts.Select(ScopeText.ParseBox).ToList();
    IReadOnlyList<RegionDto> before = openSystem.Current.Regions;
    DroppedOutput dropped = MoveReports.DroppedByRegionMove(openSystem, items, regionId);
    openSystem.MoveToRegion(items, regionId, CodeScopeRef.ForSystem(), Array.Empty<RegionPlaceDto>());
    return dropped with { Surroundings = MoveReports.SurroundingsEnded(before, openSystem.Current.Regions) };
  }

  private static SingleRegionOutput Answer(IOpenSystem openSystem, string idText)
  {
    RegionDto region = Find(openSystem, ItemId.Parse(idText));
    return new SingleRegionOutput(OutputMapper.RegionOf(region, openSystem.Current));
  }

  private static RegionDto Find(IOpenSystem openSystem, ItemId id)
  {
    return openSystem.Current.Regions.FirstOrDefault(candidate => candidate.Id == id)
      ?? throw new DomainRuleException(string.Format(CliText.RegionsNoRegionFormat, id));
  }
}
