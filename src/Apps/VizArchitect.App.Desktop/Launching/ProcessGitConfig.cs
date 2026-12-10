using System.Diagnostics;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Asks the <c>git</c> program on this machine. A missing git, a failed run, a run that takes too
/// long, or no email set all give null.
/// </summary>
public sealed class ProcessGitConfig : IGitConfig
{
  private const string GitProgram = "git";
  private const string EmailSetting = "user.email";
  private static readonly TimeSpan MostWait = TimeSpan.FromSeconds(2);

  /// <inheritdoc />
  public string? UserEmail(string? folder)
  {
    ProcessStartInfo start = StartFor(folder);
    try
    {
      using Process? git = Process.Start(start);
      if (git is null)
      {
        return null;
      }

      Task<string> output = git.StandardOutput.ReadToEndAsync();
      if (!git.WaitForExit(MostWait))
      {
        git.Kill();
        return null;
      }

      if (git.ExitCode != 0)
      {
        return null;
      }

      string email = output.Result.Trim();
      return email.Length == 0 ? null : email;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }
    catch (InvalidOperationException)
    {
      return null;
    }
  }

  // git -C <folder> config user.email, or git config --global user.email with no folder.
  private static ProcessStartInfo StartFor(string? folder)
  {
    ProcessStartInfo start = new ProcessStartInfo(GitProgram)
    {
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
      CreateNoWindow = true,
    };

    if (folder is null)
    {
      start.ArgumentList.Add("config");
      start.ArgumentList.Add("--global");
    }
    else
    {
      start.ArgumentList.Add("-C");
      start.ArgumentList.Add(folder);
      start.ArgumentList.Add("config");
    }

    start.ArgumentList.Add(EmailSetting);
    return start;
  }
}
