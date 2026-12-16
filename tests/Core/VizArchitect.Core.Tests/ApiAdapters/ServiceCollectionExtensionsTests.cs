using Microsoft.Extensions.DependencyInjection;
using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Planning;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Tests.Fakes;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class ServiceCollectionExtensionsTests
{
  [Fact]
  public void AddVizArchitectCore_ProvidesSystemSessions()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsPath;
      options.NoteAuthorFinder = FakeNoteAuthorFinder.Person();
    });
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    ISystemSessions first = provider.GetRequiredService<ISystemSessions>();
    ISystemSessions second = provider.GetRequiredService<ISystemSessions>();
    IOpenSystem openSystem = first.CreateNew("shop", "Shop", null);

    // Then
    Assert.Same(first, second);
    Assert.Equal("Shop", openSystem.Current.Name);
    Assert.True(openSystem.HasUnsavedChanges);
  }

  [Fact]
  public void AddVizArchitectCore_RegistersMachineSettings()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsPath;
      options.NoteAuthorFinder = FakeNoteAuthorFinder.Person();
    });
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    IMachineSettings first = provider.GetRequiredService<IMachineSettings>();
    IMachineSettings second = provider.GetRequiredService<IMachineSettings>();

    // Then
    Assert.IsType<MachineSettingsApi>(first);
    Assert.Same(first, second);
  }

  [Fact]
  public void AddVizArchitectCore_RegistersTheDiskProbe()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsPath;
      options.NoteAuthorFinder = FakeNoteAuthorFinder.Person();
    });
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    IDiskProbe disk = provider.GetRequiredService<IDiskProbe>();

    // Then
    Assert.IsType<FileSystemDiskProbe>(disk);
  }

  [Fact]
  public void AddVizArchitectCore_PutsThePlanningHelpFinderInTheOpenSystemPorts()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsPath;
      options.NoteAuthorFinder = FakeNoteAuthorFinder.Person();
    });
    using ServiceProvider provider = services.BuildServiceProvider();

    // When
    OpenSystemPorts ports = provider.GetRequiredService<OpenSystemPorts>();

    // Then
    Assert.Same(provider.GetRequiredService<PlanningHelpFinder>(), ports.PlanningHelp);
  }

  [Fact]
  public void AddVizArchitectCore_WithACodeAdapterRegistered_OpenSystemListsIt()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");
    services.AddSingleton<ICodeAdapter, FakeCodeAdapter>();
    services.AddVizArchitectCore(options =>
    {
      options.CodeLocationSettingsFilePath = settingsPath;
      options.NoteAuthorFinder = FakeNoteAuthorFinder.Person();
    });
    using ServiceProvider provider = services.BuildServiceProvider();
    ISystemSessions sessions = provider.GetRequiredService<ISystemSessions>();

    // When
    IOpenSystem openSystem = sessions.CreateNew("shop", "Shop", null);

    // Then
    LanguageAdapterDto adapter = Assert.Single(openSystem.LanguageAdapters);
    Assert.Equal("C#", adapter.Name);
  }

  [Fact]
  public void AddVizArchitectCore_WithoutNoteAuthorFinder_ThrowsArgumentException()
  {
    // Given
    ServiceCollection services = new ServiceCollection();
    string settingsPath = Path.Combine(Path.GetTempPath(), "never-written", "code-locations.json");

    // When
    void Add() => services.AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = settingsPath);

    // Then
    Assert.Throws<ArgumentException>(Add);
  }
}
