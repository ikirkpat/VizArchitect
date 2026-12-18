using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The loading screen while code generates: how many of the run's build units are done, and a line
/// for each build unit being read right now. Core reports from several reads at once, often far
/// faster than the screen draws, so reports are gathered and at most one update waits on the UI
/// thread at a time, applying every report since the last.
/// </summary>
public sealed partial class GenerationProgressViewModel : ObservableObject, IProgress<GenerationProgressDto>
{
  private readonly SynchronizationContext? uiContext;
  private readonly object waitingLock = new object();
  private readonly List<GenerationProgressDto> waiting = new List<GenerationProgressDto>();
  private bool isUpdateWaiting;

  [ObservableProperty]
  private string overallText = "";

  /// <summary>
  /// Creates the loading screen's progress.
  /// </summary>
  /// <param name="uiContext">The UI thread's context, which updates are posted to; null to update right away.</param>
  public GenerationProgressViewModel(SynchronizationContext? uiContext)
  {
    this.uiContext = uiContext;
  }

  /// <summary>A line per build unit being read, in the order their reads started.</summary>
  public ObservableCollection<BuildUnitProgressLineViewModel> Lines { get; } = new ObservableCollection<BuildUnitProgressLineViewModel>();

  /// <summary>
  /// Keeps this report for the UI thread to show, posting an update there unless one is already
  /// waiting, which will show it too. Safe from any thread.
  /// </summary>
  public void Report(GenerationProgressDto value)
  {
    lock (waitingLock)
    {
      waiting.Add(value);
      if (isUpdateWaiting)
      {
        return;
      }

      isUpdateWaiting = uiContext is not null;
    }

    if (uiContext is null)
    {
      ShowWaiting();
      return;
    }

    uiContext.Post(_ => ShowWaiting(), null);
  }

  /// <summary>
  /// Removes every line and the overall text, and forgets reports not shown yet, so a waiting update
  /// shows nothing. Call it on the UI thread.
  /// </summary>
  public void Clear()
  {
    lock (waitingLock)
    {
      waiting.Clear();
    }

    Lines.Clear();
    OverallText = "";
  }

  private void ShowWaiting()
  {
    List<GenerationProgressDto> reports;
    lock (waitingLock)
    {
      reports = waiting.ToList();
      waiting.Clear();
      isUpdateWaiting = false;
    }

    foreach (GenerationProgressDto report in reports)
    {
      Show(report);
    }
  }

  private void Show(GenerationProgressDto report)
  {
    OverallText = string.Format(
      CultureInfo.CurrentCulture,
      MapText.GenerationDoneFormat,
      report.BuildUnitsDone,
      report.BuildUnitTotal);

    BuildUnitProgressLineViewModel? line = Lines.FirstOrDefault(candidate => candidate.ReadNumber == report.BuildUnitNumber);
    if (report.Stage == GenerationStage.Finished)
    {
      if (line is not null)
      {
        Lines.Remove(line);
      }

      return;
    }

    if (line is null)
    {
      line = new BuildUnitProgressLineViewModel(report.BuildUnitNumber);
      Lines.Add(line);
    }

    line.Show(report);
  }
}
