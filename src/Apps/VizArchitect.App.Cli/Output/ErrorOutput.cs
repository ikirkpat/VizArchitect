namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Why a command failed.
/// </summary>
/// <param name="Kind">One of <see cref="ErrorKinds"/>.</param>
/// <param name="Message">The reason, written for the reader, as the desktop app would show it.</param>
/// <param name="Lock">Who holds the edit lock, for a <see cref="ErrorKinds.Locked"/> failure.</param>
public sealed record ErrorOutput(string Kind, string Message, LockOutput? Lock);
