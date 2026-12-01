using Microsoft.Extensions.DependencyInjection;
using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Settings;
using VizArchitect.Core.Storage;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// Registers Core behind <c>VizArchitect.Core.Api</c>. This is the one place a front end uses Core
/// directly.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers <see cref="ISystemSessions"/> and everything it needs, as single shared instances.
  /// Every <c>ICodeAdapter</c> registered in the container is offered to build units.
  /// </summary>
  /// <param name="services">The container to register into.</param>
  /// <param name="configure">Sets the options; <see cref="VizArchitectCoreOptions.CodeLocationSettingsFilePath"/> is required.</param>
  /// <exception cref="ArgumentException">The settings file path isn't set.</exception>
  public static IServiceCollection AddVizArchitectCore(
    this IServiceCollection services,
    Action<VizArchitectCoreOptions> configure)
  {
    VizArchitectCoreOptions options = new VizArchitectCoreOptions();
    configure(options);
    if (string.IsNullOrWhiteSpace(options.CodeLocationSettingsFilePath))
    {
      throw new ArgumentException("The code location settings file path must be set.", nameof(configure));
    }

    JsonCodeLocationSettings codeLocationSettings = new JsonCodeLocationSettings(options.CodeLocationSettingsFilePath);
    FrontEnd frontEnd = options.FrontEnd;
    services.AddSingleton<ISystemFolderStore, JsonSystemFolderStore>();
    services.AddSingleton<ICodeLocationSettings>(codeLocationSettings);
    services.AddSingleton<IEditLockStore, JsonEditLockStore>();
    services.AddSingleton<IClock, SystemClock>();
    services.AddSingleton<OpenSystemPorts>();
    services.AddSingleton(provider => new SystemSessions(provider.GetRequiredService<OpenSystemPorts>(), frontEnd));
    services.AddSingleton<ISystemSessions, SystemSessionsApi>();
    return services;
  }
}
