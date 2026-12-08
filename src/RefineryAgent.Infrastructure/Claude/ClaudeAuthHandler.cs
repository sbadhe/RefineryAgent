using System.Net.Http.Headers;
using Azure.Identity;
using Microsoft.Extensions.Options;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>
/// Adds authentication to every Claude request. ClaudeMessagesClient doesn't know or care which mode is used.
/// </summary>
internal sealed class ClaudeAuthHandler(IOptions<ClaudeOptions> options, EntraTokenProvider tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (settings.Auth == ClaudeAuthMode.EntraId)
        {
            try
            {
                var token = await tokens.GetTokenAsync(cancellationToken);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            catch (AuthenticationFailedException ex)
            {
                // Structured error: a person must act (az login / role assignment). Not retryable.
                throw new IntegrationException(
                    $"Could not get an Entra ID token: {ex.Message} Run 'az login' and check you have the Azure AI User role.",
                    "Azure Entra ID", IntegrationErrorCategory.Permission);
            }
        }
        else
        {
            request.Headers.TryAddWithoutValidation("x-api-key", settings.ApiKey);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}