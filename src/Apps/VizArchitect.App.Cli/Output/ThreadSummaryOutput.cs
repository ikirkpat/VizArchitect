namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One thread in <c>comment list</c>: where it is and who's talking, without any note's text.
/// </summary>
/// <param name="Id">The thread's ID.</param>
/// <param name="On">Each box and line it's on that's in the plan now, written as <c>comment add</c> takes them.</param>
/// <param name="Inside">For an inside comment, the box it's inside; otherwise left out.</param>
/// <param name="InsideWorld">True for a comment inside the world view; otherwise left out.</param>
/// <param name="Author">Who wrote the comment.</param>
/// <param name="ReplyCount">How many replies it has.</param>
/// <param name="LastReplyBy">Who wrote the last reply; left out with none.</param>
public sealed record ThreadSummaryOutput(
  string Id,
  IReadOnlyList<string> On,
  string? Inside,
  bool? InsideWorld,
  AuthorOutput Author,
  int ReplyCount,
  AuthorOutput? LastReplyBy);
