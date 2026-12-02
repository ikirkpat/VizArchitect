using Microsoft.Extensions.DependencyInjection;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Registers the C# adapter. This is the one place a front end uses this module directly.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers <see cref="CSharpCodeAdapter"/> as an <see cref="ICodeAdapter"/>, and
  /// <see cref="CSharpPlanningHelp"/> as its <see cref="ICodePlanningHelp"/>, each as a single
  /// shared instance.
  /// </summary>
  public static IServiceCollection AddCSharpCodeAdapter(this IServiceCollection services)
  {
    services.AddSingleton<ICodeAdapter, CSharpCodeAdapter>();
    services.AddSingleton<ICodePlanningHelp, CSharpPlanningHelp>();
    return services;
  }
}
