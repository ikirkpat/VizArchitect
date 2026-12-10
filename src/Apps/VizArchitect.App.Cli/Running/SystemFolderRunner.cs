using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Runs a command against a system folder and prints its answer. A failure Core reports becomes
/// an answer with its <c>error.kind</c>: text the command line can't read (such as a scope) is
/// <see cref="ErrorKinds.Usage"/>, a change refused because another app holds the edit lock is
/// <see cref="ErrorKinds.Locked"/>, a broken rule is <see cref="ErrorKinds.Rule"/>, a folder
/// that can't be read is <see cref="ErrorKinds.Folder"/>, and a disk problem is
/// <see cref="ErrorKinds.Disk"/>. Under a plan, named by ID or by its <c>.vap</c> file, the plan is
/// opened before the command runs, and every answer, success or failure, carries its ID and file
/// as far as they're known. A plan file with no <c>--system</c> opens the system it names.
/// </summary>
public sealed class SystemFolderRunner
{
  private readonly ISystemSessions sessions;
  private readonly string workingFolder;

  /// <summary>
  /// Creates the runner.
  /// </summary>
  /// <param name="sessions">Opens and starts systems.</param>
  /// <param name="workingFolder">The folder the app was run in.</param>
  public SystemFolderRunner(ISystemSessions sessions, string workingFolder)
  {
    this.sessions = sessions;
    this.workingFolder = workingFolder;
  }

  /// <summary>
  /// The full path of the system file a command works on: the one <c>--system</c> named, taken
  /// from the working folder, or else the working folder's one system file. Call it inside
  /// <see cref="Run"/>, so a folder with none or several becomes a <see cref="ErrorKinds.Folder"/>
  /// answer.
  /// </summary>
  /// <exception cref="SystemFolderException">There's no --system and the working folder holds no system file, or several.</exception>
  public string SystemFilePathOf(CommandCall call)
  {
    if (call.SystemFilePath is null)
    {
      return sessions.SystemFileIn(workingFolder);
    }

    return FullPathOf(call.SystemFilePath);
  }

  /// <summary>
  /// The full path of a file or folder the command line named, taken from the working folder.
  /// </summary>
  public string FullPathOf(string path) => Path.GetFullPath(path, workingFolder);

  /// <summary>
  /// The file of the plan with this ID in the plans folder of the command's system. Nothing is
  /// written, and no edit lock is taken.
  /// </summary>
  /// <exception cref="DomainRuleException">The plans folder has no plan with that ID.</exception>
  public async Task<string> PlansFolderFileOf(CommandCall call, ItemId id)
  {
    IOpenSystem openSystem = await sessions.Open(SystemFilePathOf(call), null);
    try
    {
      PlanDto plan = PlanLookup.InPlansFolder(openSystem, id);
      return plan.FilePath ?? throw new DomainRuleException(string.Format(CliText.NoPlanFormat, id));
    }
    finally
    {
      openSystem.Close();
    }
  }

  /// <summary>
  /// Opens the system in the command's folder and prints what <paramref name="answer"/> reads
  /// from it. Nothing is written.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> Read(CommandCall call, Func<IOpenSystem, object> answer)
  {
    return RunOn(call, async () =>
    {
      IOpenSystem openSystem = await Open(call, null);
      try
      {
        return AnsweredOn(openSystem, call, answer);
      }
      finally
      {
        openSystem.Close();
      }
    });
  }

  /// <summary>
  /// Opens the system in the command's folder, makes one change, saves it straight away, and
  /// prints what <paramref name="answer"/> reads afterwards. A change refused because another app
  /// holds the edit lock fails at once with <see cref="ErrorKinds.Locked"/>; one that breaks a rule
  /// saves nothing.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> Change(CommandCall call, Action<IOpenSystem> change, Func<IOpenSystem, object> answer)
  {
    return Change(
      call,
      openSystem =>
      {
        change(openSystem);
        return Task.CompletedTask;
      },
      answer);
  }

  /// <summary>
  /// The same as <see cref="Change(CommandCall, Action{IOpenSystem}, Func{IOpenSystem, object})"/>,
  /// for a change that takes time, such as reading code.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> Change(CommandCall call, Func<IOpenSystem, Task> change, Func<IOpenSystem, object> answer)
  {
    return RunOn(call, async () =>
    {
      IOpenSystem openSystem = await Open(call, call.SessionId);
      try
      {
        await change(openSystem);
        await openSystem.Save(null);
        return AnsweredOn(openSystem, call, answer);
      }
      finally
      {
        openSystem.Close();
      }
    });
  }

  /// <summary>
  /// Opens the system in the command's folder and changes only this machine's settings for it,
  /// which are written right away and take no lock, then prints what <paramref name="answer"/>
  /// reads.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> ChangeThisMachine(CommandCall call, Func<IOpenSystem, Task> change, Func<IOpenSystem, object> answer)
  {
    return RunOn(call, async () =>
    {
      IOpenSystem openSystem = await Open(call, null);
      try
      {
        await change(openSystem);
        return AnsweredOn(openSystem, call, answer);
      }
      finally
      {
        openSystem.Close();
      }
    });
  }

  /// <summary>
  /// Opens the system in the command's folder and the plan named, makes one note write, which is
  /// written straight to the plan file, and prints what <paramref name="answer"/> reads. Nothing is
  /// saved, no edit lock is taken, and no session is used: notes never fail as locked.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> ChangeNotes(CommandCall call, Func<IOpenSystem, Task> write, Func<IOpenSystem, object> answer)
  {
    return ChangeThisMachine(call, write, answer);
  }

  /// <summary>
  /// Runs <paramref name="work"/> and prints the result it gives, or the failure it throws.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> Run(CommandCall call, Func<Task<object>> work)
  {
    return RunOn(call, async () =>
    {
      object result = await work();
      return new Answered(result, CalledPlanId(call), CalledPlanFile(call));
    });
  }

  /// <summary>
  /// Prints the text <paramref name="page"/> gives exactly as it is, not as an answer; a failure it
  /// throws is printed as the usual answer, as <see cref="Run"/> prints it.
  /// </summary>
  /// <returns>The command's exit code.</returns>
  public Task<int> RunPage(CommandCall call, Func<string> page)
  {
    return Answer(call, writer =>
    {
      string text = page();
      int exitCode = writer.Page(text);
      return Task.FromResult(exitCode);
    });
  }

  private Task<int> RunOn(CommandCall call, Func<Task<Answered>> work)
  {
    return Answer(call, async writer =>
    {
      Answered answered = await work();
      return writer.Ok(answered.Result, call.IsText, answered.PlanId, answered.PlanFile);
    });
  }

  // The plan open after the command, which a command can start, rename or delete; else the one
  // it was called under.
  private Answered AnsweredOn(IOpenSystem openSystem, CommandCall call, Func<IOpenSystem, object> answer)
  {
    object result = answer(openSystem);
    string? planId = openSystem.OpenPlanId?.Value ?? CalledPlanId(call);
    PlanDto? openPlan = openSystem.Plans.FirstOrDefault(plan => plan.Ref == openSystem.OpenPlanRef);
    string? planFile = openPlan?.FilePath ?? CalledPlanFile(call);
    return new Answered(result, planId, planFile);
  }

  // The plan the command was called under, as an answer names it: an ID as given, or a file by
  // its full path.
  private static string? CalledPlanId(CommandCall call) => call.Plan is { IsFile: false } plan ? plan.Text : null;

  private string? CalledPlanFile(CommandCall call) => call.Plan is { IsFile: true } plan ? plan.FullPath(workingFolder) : null;

  private async Task<int> Answer(CommandCall call, Func<AnswerWriter, Task<int>> printResult)
  {
    AnswerWriter writer = new AnswerWriter(call.Output);

    try
    {
      return await printResult(writer);
    }
    catch (FormatException exception)
    {
      return Fail(writer, call, ErrorKinds.Usage, exception);
    }
    catch (EditLockedException exception)
    {
      LockOutput holder = new LockOutput(exception.Holder, exception.Since, exception.Machine);
      ErrorOutput error = new ErrorOutput(ErrorKinds.Locked, exception.Message, holder);
      return writer.Fail(error, call.IsText, CalledPlanId(call), CalledPlanFile(call));
    }
    catch (DomainRuleException exception)
    {
      return Fail(writer, call, ErrorKinds.Rule, exception);
    }
    catch (SystemFolderException exception)
    {
      return Fail(writer, call, ErrorKinds.Folder, exception);
    }
    catch (IOException exception)
    {
      return Fail(writer, call, ErrorKinds.Disk, exception);
    }
    catch (UnauthorizedAccessException exception)
    {
      return Fail(writer, call, ErrorKinds.Disk, exception);
    }
  }

  // Every command closes the system it opened, which lets go of a one-off command's lock even
  // when the change failed; a session's lock stays until unlock. So does one whose plan can't be
  // opened.
  private async Task<IOpenSystem> Open(CommandCall call, string? sessionId)
  {
    string systemFilePath = await SystemFilePathFor(call);
    IOpenSystem openSystem = await sessions.Open(systemFilePath, sessionId);
    if (call.Plan is null)
    {
      return openSystem;
    }

    try
    {
      await OpenPlanIn(openSystem, call.Plan);
      return openSystem;
    }
    catch
    {
      openSystem.Close();
      throw;
    }
  }

  // A plan file given with no --system opens the system file it names.
  private async Task<string> SystemFilePathFor(CommandCall call)
  {
    if (call.SystemFilePath is not null || call.Plan is not { IsFile: true } plan)
    {
      return SystemFilePathOf(call);
    }

    PlanFileDto planFile = await sessions.PlanFileOf(plan.FullPath(workingFolder));
    if (!planFile.IsSystemFileFound)
    {
      throw new SystemFolderException(string.Format(CliText.PlanSystemFileMissingFormat, planFile.SystemFilePath));
    }

    return planFile.SystemFilePath;
  }

  // A plan file opens wherever it is; an ID opens the plan in the plans folder with that ID.
  private async Task OpenPlanIn(IOpenSystem openSystem, PlanArgument plan)
  {
    if (plan.IsFile)
    {
      await openSystem.OpenPlanFile(plan.FullPath(workingFolder));
      return;
    }

    PlanDto inPlansFolder = PlanLookup.InPlansFolder(openSystem, plan.Id);
    openSystem.OpenPlan(inPlansFolder.Ref);
  }

  private int Fail(AnswerWriter writer, CommandCall call, string kind, Exception exception)
  {
    ErrorOutput error = new ErrorOutput(kind, exception.Message, null);
    return writer.Fail(error, call.IsText, CalledPlanId(call), CalledPlanFile(call));
  }

  private sealed record Answered(object Result, string? PlanId, string? PlanFile);
}
