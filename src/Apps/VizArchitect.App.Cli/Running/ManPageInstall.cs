namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Where <see cref="ManPage.Install"/> put the man page.
/// </summary>
/// <param name="InstalledTo">The installed page's full path.</param>
/// <param name="ManPath">The man folder it's in: the one to add to <c>MANPATH</c> if <c>man</c> doesn't look there.</param>
public sealed record ManPageInstall(string InstalledTo, string ManPath);
