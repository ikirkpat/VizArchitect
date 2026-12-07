using System.IO.Pipes;

namespace VizArchitect.App.Desktop.Launching;

/// <summary>
/// Finds the running app through a named pipe only this user can open. A launch sends one line,
/// the plan file's path, and the running app answers "ok". The pipe goes when the app does, so
/// there's nothing to clean up after a crash.
/// </summary>
public sealed class PipeRunningApp : IRunningApp, IDisposable
{
  private const string PipeNamePrefix = "VizArchitect-";
  private const string TakenAnswer = "ok";
  private static readonly TimeSpan HandOverTimeout = TimeSpan.FromSeconds(1);

  private readonly string pipeName;
  private readonly SynchronizationContext? context;
  private readonly CancellationTokenSource stopping = new CancellationTokenSource();

  /// <summary>
  /// Creates the running app's pipe end.
  /// </summary>
  /// <param name="pipeName">The pipe's name; <see cref="ForThisUser"/> names it after the user.</param>
  /// <param name="context">Where <see cref="FileHandedOver"/> is raised, such as the UI thread; null raises it on the listening thread.</param>
  public PipeRunningApp(string pipeName, SynchronizationContext? context)
  {
    this.pipeName = pipeName;
    this.context = context;
  }

  /// <inheritdoc />
  public event EventHandler<string>? FileHandedOver;

  /// <summary>
  /// The pipe end for this user's running app.
  /// </summary>
  /// <param name="context">Where <see cref="FileHandedOver"/> is raised.</param>
  public static PipeRunningApp ForThisUser(SynchronizationContext? context)
  {
    return new PipeRunningApp(PipeNamePrefix + Environment.UserName, context);
  }

  /// <inheritdoc />
  public async Task<bool> HandOver(string filePath)
  {
    using CancellationTokenSource timeout = new CancellationTokenSource(HandOverTimeout);
    try
    {
      await using NamedPipeClientStream pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
      await pipe.ConnectAsync(timeout.Token);
      using StreamReader reader = new StreamReader(pipe, leaveOpen: true);
      await using StreamWriter writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
      await writer.WriteLineAsync(filePath.AsMemory(), timeout.Token);
      string? answer = await reader.ReadLineAsync(timeout.Token);
      return answer == TakenAnswer;
    }
    catch (Exception exception) when (exception is OperationCanceledException or TimeoutException or IOException or UnauthorizedAccessException)
    {
      return false;
    }
  }

  /// <inheritdoc />
  public void Listen()
  {
    _ = Task.Run(ListenUntilStopped);
  }

  /// <summary>
  /// Stops listening.
  /// </summary>
  public void Dispose()
  {
    stopping.Cancel();
    stopping.Dispose();
  }

  // Takes one launch at a time. A pipe another app already owns can't be made, so this app doesn't
  // listen. A launch that hangs up mid-line is skipped.
  private async Task ListenUntilStopped()
  {
    CancellationToken token = stopping.Token;
    while (!token.IsCancellationRequested)
    {
      NamedPipeServerStream pipe;
      try
      {
        pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
      }
      catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
      {
        return;
      }

      await using (pipe)
      {
        try
        {
          await pipe.WaitForConnectionAsync(token);
          await TakeOne(pipe, token);
        }
        catch (OperationCanceledException)
        {
          return;
        }
        catch (IOException)
        {
          // The launch hung up; wait for the next one.
        }
      }
    }
  }

  private async Task TakeOne(NamedPipeServerStream pipe, CancellationToken token)
  {
    using StreamReader reader = new StreamReader(pipe, leaveOpen: true);
    await using StreamWriter writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
    string? filePath = await reader.ReadLineAsync(token);
    if (string.IsNullOrWhiteSpace(filePath))
    {
      return;
    }

    await writer.WriteLineAsync(TakenAnswer.AsMemory(), token);
    Raise(filePath);
  }

  private void Raise(string filePath)
  {
    if (context is null)
    {
      FileHandedOver?.Invoke(this, filePath);
      return;
    }

    context.Post(_ => FileHandedOver?.Invoke(this, filePath), null);
  }
}
