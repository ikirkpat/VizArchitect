namespace VizArchitect.CodePort.Net;

/// <summary>
/// The words a method flow's decisions and branches are labeled with, beside the code as written.
/// </summary>
internal static class FlowLabels
{
  /// <summary>The branch taken when no condition before it holds.</summary>
  public const string Else = "else";

  /// <summary>The branch of a switch expression's discard arm.</summary>
  public const string Default = "default";

  /// <summary>Starts the label of a switch expression's arm.</summary>
  public const string CasePrefix = "case ";

  /// <summary>Joins the labels of a switch section with several.</summary>
  public const string LabelSeparator = ", ";

  /// <summary>The mark ending a switch label, left off its branch's label.</summary>
  public const char LabelEnd = ':';

  /// <summary>A try block's text, and the label of its normal path.</summary>
  public const string Try = "try";

  /// <summary>Starts the label of a catch.</summary>
  public const string Catch = "catch";

  /// <summary>The label of a try block's finally.</summary>
  public const string Finally = "finally";

  /// <summary>The text of a <c>for</c> loop with no condition.</summary>
  public const string Forever = "forever";

  /// <summary>Joins a foreach's variable and what it goes through.</summary>
  public const string InSeparator = " in ";

  /// <summary>An exit through <c>return</c>.</summary>
  public const string Return = "return";

  /// <summary>An exit through <c>throw</c>.</summary>
  public const string Throw = "throw";

  /// <summary>An exit through <c>break</c>.</summary>
  public const string Break = "break";

  /// <summary>Ends the condition of a <c>?.</c>: the rest runs when the value isn't null.</summary>
  public const string NotNullSuffix = " != null";

  /// <summary>Ends the condition of a <c>??</c> or <c>??=</c>: the rest runs when the value is null.</summary>
  public const string NullSuffix = " == null";
}
