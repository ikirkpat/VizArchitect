namespace VizArchitect.Core.Storage;

/// <summary>
/// What a system folder's files looked like at one moment: each file's name, size and last write
/// time. Two stamps are equal when no file was added, removed or written in between, so comparing
/// them tells whether another app saved.
/// </summary>
public sealed class FolderStamp : IEquatable<FolderStamp>
{
  private const char PathSeparator = '/';

  private readonly IReadOnlyList<FolderStampEntry> entries;

  private FolderStamp(IReadOnlyList<FolderStampEntry> entries)
  {
    this.entries = entries;
  }

  /// <summary>The stamp of a folder with no files, or one that isn't there.</summary>
  public static FolderStamp Empty { get; } = new FolderStamp(Array.Empty<FolderStampEntry>());

  /// <summary>The files the stamp was made from, by path.</summary>
  public IReadOnlyList<FolderStampEntry> Entries => entries;

  /// <summary>
  /// Makes a stamp from the folder's files, in any order.
  /// </summary>
  public static FolderStamp Of(IEnumerable<FolderStampEntry> files)
  {
    List<FolderStampEntry> sorted = files
      .OrderBy(file => file.RelativePath, StringComparer.Ordinal)
      .ToList();

    return new FolderStamp(sorted);
  }

  /// <summary>
  /// How a stamp names a file: by its path from the folder for a file inside it, or by its full
  /// path for a plan file elsewhere, with / between folders on every platform.
  /// </summary>
  /// <param name="folderPath">The system folder's full path.</param>
  /// <param name="filePath">The file's full path.</param>
  public static string PathOf(string folderPath, string filePath)
  {
    string relativePath = Path.GetRelativePath(folderPath, filePath);
    bool isInside = !Path.IsPathRooted(relativePath) && !relativePath.StartsWith("..", StringComparison.Ordinal);
    if (!isInside)
    {
      return FullPathOf(filePath);
    }

    return relativePath.Replace(Path.DirectorySeparatorChar, PathSeparator);
  }

  /// <summary>
  /// How a stamp names a plan file outside the folder: by its full path, with / between folders.
  /// </summary>
  public static string FullPathOf(string filePath)
  {
    return Path.GetFullPath(filePath).Replace(Path.DirectorySeparatorChar, PathSeparator);
  }

  /// <summary>
  /// Whether this stamp and <paramref name="other"/> differ, and only in the file named
  /// <paramref name="path"/> (as <see cref="PathOf"/> names it).
  /// </summary>
  public bool DiffersOnlyIn(FolderStamp other, string path)
  {
    if (Equals(other))
    {
      return false;
    }

    IEnumerable<FolderStampEntry> mine = entries.Where(entry => entry.RelativePath != path);
    IEnumerable<FolderStampEntry> theirs = other.entries.Where(entry => entry.RelativePath != path);
    return mine.SequenceEqual(theirs);
  }

  /// <inheritdoc />
  public bool Equals(FolderStamp? other)
  {
    if (other is null)
    {
      return false;
    }

    return entries.SequenceEqual(other.entries);
  }

  /// <inheritdoc />
  public override bool Equals(object? obj) => Equals(obj as FolderStamp);

  /// <inheritdoc />
  public override int GetHashCode()
  {
    HashCode hash = new HashCode();
    foreach (FolderStampEntry entry in entries)
    {
      hash.Add(entry);
    }

    return hash.ToHashCode();
  }
}
