namespace VizArchitect.App.Cli.Output;

/// <summary>
/// Where the app's reference docs are, as <c>describe</c> says.
/// </summary>
/// <param name="ManPage">How to open the man page once <c>vizarchitect man --install</c> has run.</param>
/// <param name="Folder">The full path of the docs folder beside the app.</param>
public sealed record DocsOutput(string ManPage, string Folder);
