namespace VizArchitect.App.Desktop.Tests.Fakes;

/// <summary>
/// A message the app showed the user that wasn't an error.
/// </summary>
/// <param name="Title">The message window's title.</param>
/// <param name="Message">The message.</param>
public sealed record ShownInfo(string Title, string Message);
