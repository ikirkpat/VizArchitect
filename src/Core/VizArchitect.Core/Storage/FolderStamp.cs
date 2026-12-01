namespace VizArchitect.Core.Storage;

/// <summary>
/// What a system folder's files looked like at one moment: each file's name, size and last write
/// time. Two stamps are equal when no file was added, removed or written in between, so comparing
/// them tells whether another app saved.
/// </summary>
public sealed class FolderStamp : IEquatable<FolderStamp>
{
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
