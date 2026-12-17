using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One line of the loading screen: a build unit being read, its stage, and the member reached.
/// </summary>
public sealed partial class BuildUnitProgressLineViewModel : ObservableObject
{
  [ObservableProperty]
  private string buildUnitText = "";

  [ObservableProperty]
  private string stageText = "";

  [ObservableProperty]
  private string memberText = "";

  [ObservableProperty]
  private bool hasMember;

  /// <summary>
  /// Creates the line for one read.
  /// </summary>
  /// <param name="readNumber">The read's number in the run, which its reports carry.</param>
  public BuildUnitProgressLineViewModel(int readNumber)
  {
    ReadNumber = readNumber;
  }

  /// <summary>The read's number in the run, which its reports carry.</summary>
  public int ReadNumber { get; }

  /// <summary>
  /// Shows what this report says the read is doing now.
  /// </summary>
  public void Show(GenerationProgressDto report)
  {
    BuildUnitText = report.BuildUnitName;
    HasMember = report.MemberName is not null;
    StageText = StageLineOf(report);
    MemberText = report.MemberName ?? "";
  }

  private static string StageLineOf(GenerationProgressDto report)
  {
    string stage = StageNameOf(report.Stage);
    if (report.MemberName is null)
    {
      return stage;
    }

    return string.Format(
      CultureInfo.CurrentCulture,
      MapText.GenerationMemberCountFormat,
      stage,
      report.MemberNumber,
      report.MemberTotal);
  }

  private static string StageNameOf(GenerationStage stage)
  {
    switch (stage)
    {
      case GenerationStage.LoadingProject:
        return MapText.LoadingProjectStage;
      case GenerationStage.ReadingMembers:
        return MapText.ReadingMembersStage;
      case GenerationStage.FindingCalls:
        return MapText.FindingCallsStage;
      case GenerationStage.FindingInheritance:
        return MapText.FindingInheritanceStage;
      case GenerationStage.ReadingMethodFlows:
        return MapText.ReadingMethodFlowsStage;
      default:
        throw new ArgumentOutOfRangeException(nameof(stage), stage, null);
    }
  }
}
