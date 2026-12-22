namespace VizArchitect.App.Desktop.Dialogs;

/// <summary>
/// The places a save is moving the system's code artifacts between, named for the user: a folder
/// on this machine, or the system's files.
/// </summary>
/// <param name="FromPlace">Where they are saved now.</param>
/// <param name="ToPlace">Where they will be saved.</param>
public sealed record CodeArtifactsCarryOverQuestion(string FromPlace, string ToPlace);
