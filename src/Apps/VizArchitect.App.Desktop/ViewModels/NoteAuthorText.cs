using System.Globalization;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// How a note's author reads on screen: their name, or "agent (name)" when an agent wrote it.
/// </summary>
public static class NoteAuthorText
{
  /// <summary>
  /// The author's name, marked when an agent wrote the note.
  /// </summary>
  public static string Of(NoteAuthorDto author)
  {
    if (author.IsAgent)
    {
      return string.Format(CultureInfo.CurrentCulture, MapText.AgentAuthorFormat, author.Name);
    }

    return author.Name;
  }
}
