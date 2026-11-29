using System.Globalization;
using VizArchitect.App.Desktop.Text;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// What a build unit's box says about its generated code: when it was last generated, why it
/// wasn't found, and whether it's marked new.
/// </summary>
/// <param name="StatusText">"Generated …" in local time, or "Never generated".</param>
/// <param name="CodeProblem">Why its code wasn't found the last time it was read, or null.</param>
/// <param name="IsMarkedNew">Whether generating added or read it along the way this session.</param>
public sealed record BoxStatus(string StatusText, string? CodeProblem, bool IsMarkedNew)
{
  /// <summary>
  /// The status of a build unit with these facts about its code.
  /// </summary>
  public static BoxStatus Of(DateTimeOffset? lastGeneratedAt, string? codeProblem, bool isMarkedNew)
  {
    string statusText = MapText.NeverGenerated;
    if (lastGeneratedAt is not null)
    {
      DateTimeOffset localTime = lastGeneratedAt.Value.ToLocalTime();
      statusText = string.Format(CultureInfo.CurrentCulture, MapText.GeneratedFormat, localTime);
    }

    return new BoxStatus(statusText, codeProblem, isMarkedNew);
  }
}
