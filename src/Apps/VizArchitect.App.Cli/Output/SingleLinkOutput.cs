namespace VizArchitect.App.Cli.Output;

/// <summary>
/// What <c>link add</c> prints.
/// </summary>
/// <param name="Link">The link as it was saved.</param>
public sealed record SingleLinkOutput(LinkOutput Link);
