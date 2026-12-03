namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The boxes and lines selected on one map level. Boxes are kept by key and lines by the link they
/// show, so a selected item stays selected across reloads and while it's hidden; actions use only
/// the selected items shown now. Screen state: never saved.
/// </summary>
public sealed class MapSelection
{
  private readonly List<string> boxKeys = new List<string>();
  private readonly List<MapLineViewModel> lines = new List<MapLineViewModel>();
  private readonly Func<IEnumerable<MapBoxViewModel>> shownBoxes;
  private readonly Func<IEnumerable<MapLineViewModel>> shownLines;

  /// <summary>
  /// Creates an empty selection over a level's boxes and lines.
  /// </summary>
  /// <param name="shownBoxes">Every box the level shows now, at every open depth.</param>
  /// <param name="shownLines">Every line the level shows now.</param>
  public MapSelection(Func<IEnumerable<MapBoxViewModel>> shownBoxes, Func<IEnumerable<MapLineViewModel>> shownLines)
  {
    this.shownBoxes = shownBoxes;
    this.shownLines = shownLines;
  }

  /// <summary>
  /// Raised after the selection changes.
  /// </summary>
  public event EventHandler? Changed;

  /// <summary>
  /// The keys of the selected boxes, shown or not, in the order they were selected.
  /// </summary>
  public IReadOnlyList<string> BoxKeys => boxKeys;

  /// <summary>
  /// The selected lines, shown or not, in the order they were selected.
  /// </summary>
  public IReadOnlyList<MapLineViewModel> Lines => lines;

  /// <summary>
  /// Whether nothing shown is selected.
  /// </summary>
  public bool IsEmpty => ShownBoxes().Count == 0 && ShownLines().Count == 0;

  /// <summary>
  /// The one selected box, when it's the only shown item selected; null otherwise.
  /// </summary>
  public MapBoxViewModel? SingleBox
  {
    get
    {
      IReadOnlyList<MapBoxViewModel> boxes = ShownBoxes();
      bool isAlone = boxes.Count == 1 && ShownLines().Count == 0;
      return isAlone ? boxes[0] : null;
    }
  }

  /// <summary>
  /// The one selected line, when it's the only shown item selected; null otherwise.
  /// </summary>
  public MapLineViewModel? SingleLine
  {
    get
    {
      IReadOnlyList<MapLineViewModel> selectedLines = ShownLines();
      bool isAlone = selectedLines.Count == 1 && ShownBoxes().Count == 0;
      return isAlone ? selectedLines[0] : null;
    }
  }

  /// <summary>
  /// Selects these boxes and lines, and nothing else.
  /// </summary>
  public void Replace(IEnumerable<string> keys, IEnumerable<MapLineViewModel> selectedLines)
  {
    boxKeys.Clear();
    lines.Clear();
    Include(keys, selectedLines);
    Changed?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Selects only this box.
  /// </summary>
  public void Replace(MapBoxViewModel box) => Replace(new[] { box.Key }, Array.Empty<MapLineViewModel>());

  /// <summary>
  /// Selects only this line.
  /// </summary>
  public void Replace(MapLineViewModel line) => Replace(Array.Empty<string>(), new[] { line });

  /// <summary>
  /// Selects these boxes and lines too, keeping what was selected.
  /// </summary>
  public void Add(IEnumerable<string> keys, IEnumerable<MapLineViewModel> selectedLines)
  {
    Include(keys, selectedLines);
    Changed?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Selects the box with this key if it isn't selected, or takes it out if it is.
  /// </summary>
  public void Toggle(string key)
  {
    if (!boxKeys.Remove(key))
    {
      boxKeys.Add(key);
    }

    Changed?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Selects the line if it isn't selected, or takes it out if it is.
  /// </summary>
  public void Toggle(MapLineViewModel line)
  {
    int removed = lines.RemoveAll(selected => selected.IsSameLineAs(line));
    if (removed == 0)
    {
      lines.Add(line);
    }

    Changed?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Selects nothing.
  /// </summary>
  public void Clear()
  {
    if (boxKeys.Count == 0 && lines.Count == 0)
    {
      return;
    }

    boxKeys.Clear();
    lines.Clear();
    Changed?.Invoke(this, EventArgs.Empty);
  }

  /// <summary>
  /// Whether the box with this key is selected, shown or not.
  /// </summary>
  public bool Contains(string key) => boxKeys.Contains(key);

  /// <summary>
  /// Whether the line is selected, shown or not.
  /// </summary>
  public bool Contains(MapLineViewModel line) => lines.Any(selected => selected.IsSameLineAs(line));

  /// <summary>
  /// The selected boxes the level shows now, in the order they're shown.
  /// </summary>
  public IReadOnlyList<MapBoxViewModel> ShownBoxes()
  {
    return shownBoxes().Where(box => boxKeys.Contains(box.Key)).ToList();
  }

  /// <summary>
  /// The selected lines the level shows now, in the order they're shown.
  /// </summary>
  public IReadOnlyList<MapLineViewModel> ShownLines()
  {
    return shownLines().Where(Contains).ToList();
  }

  private void Include(IEnumerable<string> keys, IEnumerable<MapLineViewModel> selectedLines)
  {
    foreach (string key in keys.Where(key => !boxKeys.Contains(key)))
    {
      boxKeys.Add(key);
    }

    foreach (MapLineViewModel line in selectedLines.Where(line => !Contains(line)))
    {
      lines.Add(line);
    }
  }
}
