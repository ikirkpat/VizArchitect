namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>man --install</c> prints.
/// </summary>
/// <param name="InstalledTo">The installed page's full path.</param>
/// <param name="ManPath">The man folder it's in: add it to <c>MANPATH</c> if <c>man vizarchitect</c> doesn't find the page.</param>
public sealed record ManPageInstallOutput(string InstalledTo, string ManPath);
