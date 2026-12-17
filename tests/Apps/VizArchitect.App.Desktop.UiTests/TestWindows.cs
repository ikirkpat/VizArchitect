using VizArchitect.App.Desktop.Tests.Fakes;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;

namespace VizArchitect.App.Desktop.UiTests;

/// <summary>
/// Makes the primary window's view model of a new app session, with fakes for the machine settings,
/// the code editor and background work.
/// </summary>
internal static class TestWindows
{
  /// <summary>The primary window of a new session with no systems open yet.</summary>
  public static MainWindowViewModel NewPrimary(ScriptedDialogService dialogs)
  {
    FakeSystemSessions sessions = new FakeSystemSessions();
    return NewPrimary(dialogs, sessions);
  }

  /// <summary>The primary window of a new session over the given sessions.</summary>
  public static MainWindowViewModel NewPrimary(ScriptedDialogService dialogs, FakeSystemSessions sessions)
  {
    return NewPrimary(dialogs, sessions, new FakeMachineSettings());
  }

  /// <summary>
  /// Makes the primary window of a session that opens systems through the given sessions and keeps
  /// this machine's settings in the given fake.
  /// </summary>
  public static MainWindowViewModel NewPrimary(ScriptedDialogService dialogs, FakeSystemSessions sessions, FakeMachineSettings machineSettings)
  {
    AppSessionViewModel session = new AppSessionViewModel(sessions, dialogs, machineSettings, new ScriptedCodeEditorLauncher(), new InlineBackgroundRunner());
    return session.Primary;
  }
}
