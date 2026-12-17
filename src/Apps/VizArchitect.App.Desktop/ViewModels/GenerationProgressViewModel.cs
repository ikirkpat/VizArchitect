using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The loading screen's lines while code generates: the build unit and how far through the run it
/// is, the stage, and the member reached. Core reports on its own thread, often far faster than the
/// screen draws, so only the latest report is kept, and at most one update waits on the UI thread at
/// a time.
/// </summary>
public sealed partial class GenerationProgressViewModel : ObservableObject, IProgress<GenerationProgressDto>
{
  private readonly SynchronizationContext? uiContext;
  private readonly object latestLock = new object();
  private GenerationProgressDto? latest;
  private bool isUpdateWaiting;

  [ObservableProperty]
  private string buildUnitText = "";

  [ObservableProperty]
  private string stageText = "";

  [ObservableProperty]
  private string memberText = "";

  [ObservableProperty]
  private bool hasMember;

  /// <summary>
  /// Creates the loading screen's progress.
  /// </summary>
  /// <param name="uiContext">The UI thread's context, which updates are posted to; null to update right away.</param>
  public GenerationProgressViewModel(SynchronizationContext? uiContext)
  {
    this.uiContext = uiContext;
  }

  /// <summary>
  /// Keeps this report as the latest and has the UI thread show it, unless an update is already
  /// waiting there, which will show it instead. Safe from any thread.
  /// </summary>
  public void Report(GenerationProgressDto value)
  {
    if (value.Stage == GenerationStage.Finished)
    {
      return;
    }

    lock (latestLock)
    {
      latest = value;
      if (isUpdateWaiting)
      {
        return;
      }

      isUpdateWaiting = uiContext is not null;
    }

    if (uiContext is null)
    {
      ShowLatest();
      return;
    }

    uiContext.Post(_ => ShowLatest(), null);
  }

  /// <summary>
  /// Empties every line and forgets the latest report, so a waiting update shows nothing. Call it
  /// on the UI thread.
  /// </summary>
  public void Clear()
  {
    lock (latestLock)
    {
      latest = null;
    }

    BuildUnitText = "";
    StageText = "";
    MemberText = "";
    HasMember = false;
  }

  private void ShowLatest()
  {
    GenerationProgressDto? report;
    lock (latestLock)
    {
      report = latest;
      isUpdateWaiting = false;
    }

    if (report is null)
    {
      return;
    }

    BuildUnitText = string.Format(
      CultureInfo.CurrentCulture,
      MapText.GenerationBuildUnitFormat,
      report.BuildUnitName,
      report.BuildUnitNumber,
      report.BuildUnitTotal);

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
