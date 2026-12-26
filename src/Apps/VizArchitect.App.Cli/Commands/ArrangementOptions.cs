using System.CommandLine;
using System.CommandLine.Parsing;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The options that say how a region is arranged on a map level. The two halves of a position or a size go
/// together.
/// </summary>
public sealed class ArrangementOptions
{
  private readonly Option<double?> x = new Option<double?>(OptionNames.X) { Description = CliText.RegionsXOption };
  private readonly Option<double?> y = new Option<double?>(OptionNames.Y) { Description = CliText.RegionsYOption };
  private readonly Option<double?> rotation = new Option<double?>(OptionNames.Rotation) { Description = CliText.RegionsRotationOption };
  private readonly Option<double?> width = new Option<double?>(OptionNames.Width) { Description = CliText.RegionsWidthOption };
  private readonly Option<double?> height = new Option<double?>(OptionNames.Height) { Description = CliText.RegionsHeightOption };
  private readonly Option<double?> middleWidth = new Option<double?>(OptionNames.MiddleWidth) { Description = CliText.RegionsMiddleWidthOption };
  private readonly Option<double?> middleHeight = new Option<double?>(OptionNames.MiddleHeight) { Description = CliText.RegionsMiddleHeightOption };
  private readonly Option<double?> share = new Option<double?>(OptionNames.Share) { Description = CliText.RegionsShareOption };

  /// <summary>
  /// Every option, for checks against options they can't go with.
  /// </summary>
  public IReadOnlyList<Option<double?>> All => new[] { x, y, rotation, width, height, middleWidth, middleHeight, share };

  /// <summary>
  /// Adds the options to a command, with the check that both halves of a pair are given.
  /// </summary>
  public void AddTo(Command command)
  {
    foreach (Option<double?> option in All)
    {
      command.Add(option);
    }

    GivenOptions.RequireTogether(command, x, y);
    GivenOptions.RequireTogether(command, width, height);
    GivenOptions.RequireTogether(command, middleWidth, middleHeight);
  }

  /// <summary>
  /// Whether any of the options is given.
  /// </summary>
  public bool IsAnyGiven(CommandResult result) => All.Any(option => GivenOptions.IsGiven(result, option));

  /// <summary>
  /// An arrangement with what's given changed, and the rest as it was.
  /// </summary>
  public RegionArrangementDto ChangedFrom(RegionArrangementDto arrangement, ParseResult parseResult)
  {
    return new RegionArrangementDto(
      parseResult.GetValue(x) ?? arrangement.X,
      parseResult.GetValue(y) ?? arrangement.Y,
      parseResult.GetValue(rotation) ?? arrangement.Rotation,
      parseResult.GetValue(width) ?? arrangement.Width,
      parseResult.GetValue(height) ?? arrangement.Height,
      parseResult.GetValue(middleWidth) ?? arrangement.MiddleWidth,
      parseResult.GetValue(middleHeight) ?? arrangement.MiddleHeight,
      parseResult.GetValue(share) ?? arrangement.Share);
  }
}
