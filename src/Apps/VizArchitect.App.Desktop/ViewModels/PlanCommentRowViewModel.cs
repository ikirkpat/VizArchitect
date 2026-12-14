using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One row of the plan's comments list: where the thread is, who started it, how many replies it
/// has and who replied last. Clicking it goes to the comment on the map and opens it.
/// </summary>
public sealed partial class PlanCommentRowViewModel : ObservableObject
{
  private const int ShownTargetCount = 3;

  private readonly Action<ListedThreadDto, OpenWay> show;

  /// <summary>
  /// Shows one listed thread.
  /// </summary>
  /// <param name="listed">The thread, as Core listed it.</param>
  /// <param name="show">Goes to the thread on the map, the way given, and opens it.</param>
  public PlanCommentRowViewModel(ListedThreadDto listed, Action<ListedThreadDto, OpenWay> show)
  {
    Listed = listed;
    this.show = show;
  }

  /// <summary>The thread, as Core listed it.</summary>
  public ListedThreadDto Listed { get; }

  /// <summary>
  /// What the comment is on: up to three names, then "+N more"; or the node or world view an
  /// inside comment is inside.
  /// </summary>
  public string Where => WhereOf(Listed);

  /// <summary>Who started the thread, marked when an agent did.</summary>
  public string AuthorText => NoteAuthorText.Of(Listed.Thread.Comment.Author);

  /// <summary>How many replies the thread has, such as "1 reply" or "2 replies".</summary>
  public string ReplyCountText => ReplyCountOf(Listed.Thread.Replies.Count);

  /// <summary>Who replied last, such as "last: dana@example.com"; null with no replies.</summary>
  public string? LastReplierText => LastReplierOf(Listed.Thread.Replies);

  /// <summary>Whether <see cref="LastReplierText"/> shows.</summary>
  public bool HasLastReplier => LastReplierText is not null;

  [RelayCommand]
  private void Show()
  {
    show(Listed, OpenWay.InPlace);
  }

  [RelayCommand]
  private void ShowIn(OpenWay way)
  {
    show(Listed, way);
  }

  private static string WhereOf(ListedThreadDto listed)
  {
    if (listed.Thread.Place.IsInsideWorld)
    {
      return MapText.CommentInsideWorld;
    }

    if (listed.InsideName is string insideName)
    {
      return string.Format(CultureInfo.CurrentCulture, MapText.CommentInsideFormat, insideName);
    }

    return TargetsText(listed.Targets);
  }

  private static string TargetsText(IReadOnlyList<NamedTargetDto> targets)
  {
    IEnumerable<string> shownNames = targets.Take(ShownTargetCount).Select(NameOf);
    string names = string.Join(MapText.CommentTargetSeparator, shownNames);
    int hiddenCount = targets.Count - ShownTargetCount;
    if (hiddenCount <= 0)
    {
      return names;
    }

    return string.Format(CultureInfo.CurrentCulture, MapText.CommentTargetsMoreFormat, names, hiddenCount);
  }

  private static string NameOf(NamedTargetDto target)
  {
    if (target.ToName is string toName)
    {
      return string.Format(CultureInfo.CurrentCulture, MapText.CommentLineFormat, target.Name, toName);
    }

    return target.Name;
  }

  private static string ReplyCountOf(int replyCount)
  {
    if (replyCount == 1)
    {
      return MapText.CommentOneReply;
    }

    return string.Format(CultureInfo.CurrentCulture, MapText.CommentRepliesFormat, replyCount);
  }

  private static string? LastReplierOf(IReadOnlyList<NoteDto> replies)
  {
    if (replies.Count == 0)
    {
      return null;
    }

    string author = NoteAuthorText.Of(replies[^1].Author);
    return string.Format(CultureInfo.CurrentCulture, MapText.CommentLastReplierFormat, author);
  }
}
