using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Opens code by starting the picked editor's command, with the file and line filled in, or the
/// computer's default app for the file when no editor is picked (or the picked one isn't known).
/// </summary>
public sealed class ProcessCodeEditorLauncher : ICodeEditorLauncher
{
  private const string FilePlaceholder = "{file}";
  private const string LinePlaceholder = "{line}";

  // An editor given by command whose command has {line} goes to the top when there's no line.
  private const int FirstLine = 1;

  private const char Quote = '"';

  /// <inheritdoc />
  public Task Open(CodeSpotDto spot, CodeEditorDto? editor)
  {
    ProcessStartInfo startInfo = StartInfoFor(spot, editor);

    try
    {
      using Process? started = Process.Start(startInfo);
    }
    catch (Win32Exception exception)
    {
      string program = startInfo.FileName;
      string reason = exception.Message;
      string message = string.Format(CultureInfo.CurrentCulture, MapText.CodeEditorCannotStartFormat, program, reason);
      throw new IOException(message, exception);
    }

    return Task.CompletedTask;
  }

  /// <summary>
  /// What to start to open the spot's file: the editor's command with the file and line filled
  /// in, or the file itself through the shell, which opens it in the computer's default app.
  /// </summary>
  /// <param name="spot">Where the code is; its file path must be set.</param>
  /// <param name="editor">The editor picked on this machine, or null.</param>
  public static ProcessStartInfo StartInfoFor(CodeSpotDto spot, CodeEditorDto? editor)
  {
    string filePath = spot.FilePath!;
    bool hasLine = spot.Line is not null;
    string? command = CommandFor(editor, hasLine);
    List<string> words = WordsOf(command);
    if (words.Count == 0)
    {
      return DefaultAppStartInfo(filePath);
    }

    int line = spot.Line ?? FirstLine;
    List<string> filled = words.Select(word => Filled(word, filePath, line)).ToList();

    ProcessStartInfo startInfo = new ProcessStartInfo(filled[0]) { UseShellExecute = false };
    foreach (string argument in filled.Skip(1))
    {
      startInfo.ArgumentList.Add(argument);
    }

    return startInfo;
  }

  private static ProcessStartInfo DefaultAppStartInfo(string filePath)
  {
    return new ProcessStartInfo(filePath) { UseShellExecute = true };
  }

  // The command for the picked editor: the one the user typed for Other…, or the known editor's
  // own. Null when none is picked or the ID isn't one the app knows.
  private static string? CommandFor(CodeEditorDto? editor, bool hasLine)
  {
    if (editor is null)
    {
      return null;
    }

    if (editor.EditorId == KnownCodeEditors.OtherId)
    {
      return editor.Command;
    }

    KnownCodeEditor? known = KnownCodeEditors.All.FirstOrDefault(candidate => candidate.Id == editor.EditorId);
    if (known is null)
    {
      return null;
    }

    if (hasLine)
    {
      return known.CommandWithLine;
    }

    return known.CommandWithoutLine;
  }

  private static string Filled(string word, string filePath, int line)
  {
    string lineText = line.ToString(CultureInfo.InvariantCulture);
    return word.Replace(FilePlaceholder, filePath).Replace(LinePlaceholder, lineText);
  }

  // The command's words: split at spaces, except inside double quotes, which are dropped. The
  // placeholders are filled in after splitting, so a path with spaces stays one argument.
  private static List<string> WordsOf(string? command)
  {
    List<string> words = new List<string>();
    if (string.IsNullOrWhiteSpace(command))
    {
      return words;
    }

    StringBuilder word = new StringBuilder();
    bool isInQuotes = false;
    foreach (char character in command)
    {
      if (character == Quote)
      {
        isInQuotes = !isInQuotes;
        continue;
      }

      if (char.IsWhiteSpace(character) && !isInQuotes)
      {
        AddWord(words, word);
        continue;
      }

      word.Append(character);
    }

    AddWord(words, word);
    return words;
  }

  private static void AddWord(List<string> words, StringBuilder word)
  {
    if (word.Length == 0)
    {
      return;
    }

    words.Add(word.ToString());
    word.Clear();
  }
}
