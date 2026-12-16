using Microsoft.Extensions.DependencyInjection;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// Registers the TypeScript adapter. This is the one place a front end uses this module directly.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers <see cref="TypeScriptCodeAdapter"/> as an <see cref="ICodeAdapter"/>, and
  /// <see cref="TypeScriptPlanningHelp"/> as its <see cref="ICodePlanningHelp"/>, each as a single
  /// shared instance.
  /// </summary>
  public static IServiceCollection AddTypeScriptCodeAdapter(this IServiceCollection services)
  {
    services.AddSingleton<ICodeAdapter, TypeScriptCodeAdapter>();
    services.AddSingleton<ICodePlanningHelp, TypeScriptPlanningHelp>();
    return services;
  }
}
