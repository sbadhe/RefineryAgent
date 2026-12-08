using System.ComponentModel.DataAnnotations;

namespace RefineryAgent.Infrastructure.Claude;

public enum ClaudeProvider
{
    /// <summary>api.anthropic.com</summary>
    Anthropic,

    /// <summary>Claude hosted in Microsoft Foundry: https://{FoundryResource}.services.ai.azure.com/anthropic/</summary>
    Foundry
}

public enum ClaudeAuthMode
{
    /// <summary>x-api-key header.</summary>
    ApiKey,

    /// <summary>Microsoft Entra ID bearer token (az login locally, managed identity in Azure).</summary>
    EntraId
}

/// <summary>
/// Settings from the "Claude" section. Same shape as the team's other projects:
/// state WHAT you use (provider, resource, auth); the code works out HOW (URL, headers).
/// </summary>
public sealed class ClaudeOptions : IValidatableObject
{
    public const string SectionName = "Claude";

    public ClaudeProvider Provider { get; set; } = ClaudeProvider.Anthropic;

    /// <summary>Foundry resource name, e.g. "imperial-foundry". Required when Provider = Foundry.</summary>
    public string? FoundryResource { get; set; }

    public ClaudeAuthMode Auth { get; set; } = ClaudeAuthMode.ApiKey;

    /// <summary>Only for Auth = ApiKey. From user-secrets or an environment variable, never appsettings.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Only for Auth = EntraId.</summary>
    public string TokenScope { get; set; } = "https://ai.azure.com/.default";

    /// <summary>Optional override. Leave empty to derive it from Provider + FoundryResource.</summary>
    public string? BaseUrl { get; set; }

    [Required]
    public string ApiVersion { get; set; } = "2023-06-01";

    /// <summary>Anthropic: the model id. Foundry: the DEPLOYMENT name.</summary>
    [Required]
    public string Model { get; set; } = string.Empty;

    [Range(256, 64000)]
    public int MaxTokens { get; set; } = 2000;

    [Range(5, 600)]
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>The URL actually used. Always ends with '/', so "v1/messages" is appended correctly.</summary>
    public string EffectiveBaseUrl =>
        !string.IsNullOrWhiteSpace(BaseUrl) ? BaseUrl.TrimEnd('/') + "/"
        : Provider == ClaudeProvider.Foundry ? $"https://{FoundryResource}.services.ai.azure.com/anthropic/"
        : "https://api.anthropic.com/";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Provider == ClaudeProvider.Foundry && string.IsNullOrWhiteSpace(FoundryResource) && string.IsNullOrWhiteSpace(BaseUrl))
        {
            yield return new ValidationResult("Claude:FoundryResource is required when Provider = Foundry.", [nameof(FoundryResource)]);
        }

        if (Auth == ClaudeAuthMode.ApiKey && string.IsNullOrWhiteSpace(ApiKey))
        {
            yield return new ValidationResult(
                "Claude:ApiKey is missing (Auth = ApiKey). Use user-secrets, or set Auth to EntraId.", [nameof(ApiKey)]);
        }

        if (!Uri.TryCreate(EffectiveBaseUrl, UriKind.Absolute, out _))
        {
            yield return new ValidationResult($"Claude base URL '{EffectiveBaseUrl}' is not a valid URL.", [nameof(BaseUrl)]);
        }
    }
}