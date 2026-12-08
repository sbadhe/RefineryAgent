using RefineryAgent.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RefineryAgent.Core;

public static class DependencyInjection
{
    /// <summary>Registers the business services and their settings.</summary>
    public static IServiceCollection AddRefineryAgentCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ClarityCheckOptions>()
            .Bind(configuration.GetSection(ClarityCheckOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddSingleton<ClarityIssueValidator>(); // stateless -> one instance is enough
        services.AddTransient<ClarityCheckService>();
        services.AddTransient<ClarityCheckService>();
        services.AddTransient<RefinementOrchestrator>();
        services.AddSingleton<SolutionDesignValidator>();
        return services;
    }
}
