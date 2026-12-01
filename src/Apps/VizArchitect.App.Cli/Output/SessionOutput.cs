namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>lock</c> prints.
/// </summary>
/// <param name="Session">The session's token: pass it with <c>--session</c>, or set it in <c>VIZARCHITECT_SESSION</c>.</param>
/// <param name="Since">When the session took the edit lock.</param>
public sealed record SessionOutput(string Session, DateTimeOffset Since);
