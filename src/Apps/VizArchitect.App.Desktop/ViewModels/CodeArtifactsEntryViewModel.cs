using System.Globalization;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One code artifacts folder this machine keeps, as the Code Artifacts on This Machine dialog
/// lists it.
/// </summary>
public sealed class CodeArtifactsEntryViewModel
{
  private const long BytesPerKilobyte = 1024;
  private const long BytesPerMegabyte = BytesPerKilobyte * 1024;
  private const long BytesPerGigabyte = BytesPerMegabyte * 1024;

  /// <summary>
  /// Creates the entry.
  /// </summary>
  /// <param name="entry">The folder, as Core lists it.</param>
  /// <param name="isOpenSystem">Whether it's kept for the system open in this app.</param>
  public CodeArtifactsEntryViewModel(CodeArtifactsFolderDto entry, bool isOpenSystem)
  {
    SystemFile = entry.SystemFile;
    Folder = entry.Folder;
    Size = SizeText(entry.SizeBytes);
    IsMissing = !entry.SystemFileFound;
    IsOpenSystem = isOpenSystem;
  }

  /// <summary>The full path of the system file the folder is kept for.</summary>
  public string SystemFile { get; }

  /// <summary>The folder's full path.</summary>
  public string Folder { get; }

  /// <summary>How much room its code artifacts take, such as "1.5 MB".</summary>
  public string Size { get; }

  /// <summary>Whether the system file is gone, so nothing uses the folder any more.</summary>
  public bool IsMissing { get; }

  /// <summary>Whether it's kept for the system open in this app.</summary>
  public bool IsOpenSystem { get; }

  private static string SizeText(long bytes)
  {
    if (bytes >= BytesPerGigabyte)
    {
      return Format(DialogText.GigabytesFormat, bytes, BytesPerGigabyte);
    }

    if (bytes >= BytesPerMegabyte)
    {
      return Format(DialogText.MegabytesFormat, bytes, BytesPerMegabyte);
    }

    if (bytes >= BytesPerKilobyte)
    {
      return Format(DialogText.KilobytesFormat, bytes, BytesPerKilobyte);
    }

    return string.Format(CultureInfo.CurrentCulture, DialogText.BytesFormat, bytes);
  }

  private static string Format(string format, long bytes, long bytesPerUnit)
  {
    double amount = (double)bytes / bytesPerUnit;
    return string.Format(CultureInfo.CurrentCulture, format, amount);
  }
}
