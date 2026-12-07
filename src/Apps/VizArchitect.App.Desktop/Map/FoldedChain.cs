namespace VizArchitect.App.Desktop.Map;

/// <summary>
/// A run of expanded boxes that each show only the next, drawn as one folded box: each level is
/// listed on its own label line in the box's header, and the last level's contents are inside it.
/// </summary>
/// <param name="Keys">The levels' box keys, from the top level to the last.</param>
public sealed record FoldedChain(IReadOnlyList<string> Keys)
{
  /// <summary>The key of the top level, whose spot is where the folded box sits.</summary>
  public string Top => Keys[0];

  /// <summary>The key of the last level, which owns the whole folded box and its contents.</summary>
  public string Last => Keys[Keys.Count - 1];

  /// <summary>Where a level is in the chain, counting from the top level at 0, or -1 if it isn't in it.</summary>
  public int IndexOf(string key)
  {
    for (int index = 0; index < Keys.Count; index++)
    {
      if (Keys[index] == key)
      {
        return index;
      }
    }

    return -1;
  }
}
