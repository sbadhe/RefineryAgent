using RefineryAgent.Core.Abstractions;
using RefineryAgent.Infrastructure.Claude;
using RefineryAgent.Infrastructure.Epics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RefineryAgent.Infrastructure.Local;

namespace RefineryAgent.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers everything that talks to the outside world.</summary>
    public static IServiceCollection AddRefineryAgentInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Options pattern: bind appsettings sections to classes and validate them.
        services.AddOptions<ClaudeOptions>()
            .Bind(configuration.GetSection(ClaudeOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddOptions<PromptOptions>()
            .Bind(configuration.GetSection(PromptOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddOptions<FileEpicSourceOptions>()
            .Bind(configuration.GetSection(FileEpicSourceOptions.SectionName))
            .ValidateDataAnnotations();
        
        // Typed HttpClient via IHttpClientFactory. Authentication is added by ClaudeAuthHandler.
        services.AddHttpClient<IClaudeMessagesClient, ClaudeMessagesClient>((serviceProvider, http) =>
            {
                var claude = serviceProvider.GetRequiredService<IOptions<ClaudeOptions>>().Value;
                http.BaseAddress = new Uri(claude.EffectiveBaseUrl);
                http.Timeout = TimeSpan.FromSeconds(claude.TimeoutSeconds);
                http.DefaultRequestHeaders.Add("anthropic-version", claude.ApiVersion);
            })
            .AddHttpMessageHandler<ClaudeAuthHandler>();

        services.AddSingleton<PromptLibrary>();
        services.AddTransient<IClarityAnalyzer, ClaudeClarityAnalyzer>();
        services.AddTransient<IEpicSource, FileEpicSource>();
        services.AddSingleton<ClaudeUsageTracker>();
        
        // Steps 3-5: questions in a local JSON file (Step 6 adds Confluence as an alternative)
        services.AddOptions<LocalQuestionStoreOptions>()
            .Bind(configuration.GetSection(LocalQuestionStoreOptions.SectionName))
            .ValidateDataAnnotations();
       
        // ---- Lesson 4: architecture knowledge for the design agent ----
        // "ArchitectureKnowledge:Provider" = Local (default) or Confluence (Step 2b, later)
        services.AddOptions<LocalArchitectureOptions>()
            .Bind(configuration.GetSection(LocalArchitectureOptions.SectionName))
            .ValidateDataAnnotations();
        
        services.AddOptions<DesignAgentOptions>()
            .Bind(configuration.GetSection(DesignAgentOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddSingleton<LocalQuestionStore>();
        services.AddSingleton<IQuestionPublisher>(sp => sp.GetRequiredService<LocalQuestionStore>());
        services.AddSingleton<IQuestionTracker>(sp => sp.GetRequiredService<LocalQuestionStore>());
        services.AddSingleton<EntraTokenProvider>();
        services.AddTransient<ClaudeAuthHandler>();
        services.AddTransient<IArchitectureKnowledge, LocalArchitectureKnowledge>();
        services.AddTransient<ArchitectureToolExecutor>();
        services.AddTransient<DesignAgent>();
        services.AddTransient<ISolutionDesigner, ClaudeSolutionDesigner>();
        
        return services;
    }
}
