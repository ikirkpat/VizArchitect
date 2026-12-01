namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Who holds a system's edit lock, and since when.
/// </summary>
/// <param name="Holder">Which app holds it: <c>desktop</c>, <c>cli-session</c> or <c>cli-command</c>.</param>
/// <param name="Since">When it was taken.</param>
/// <param name="Machine">The machine it was taken on.</param>
public sealed record LockOutput(string Holder, DateTimeOffset Since, string Machine);
