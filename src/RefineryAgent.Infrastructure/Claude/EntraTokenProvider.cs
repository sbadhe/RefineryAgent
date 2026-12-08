using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>
/// Gets Entra ID tokens and caches them until 5 minutes before expiry (tokens last about 1 hour).
/// DefaultAzureCredential uses 'az login' on your Mac and a managed identity when running in Azure:
/// same code, no secrets.
/// </summary>
internal sealed class EntraTokenProvider(IOptions<ClaudeOptions> options) : IDisposable
{
    private readonly TokenCredential _credential = new DefaultAzureCredential();
    private readonly SemaphoreSlim _lock = new(1, 1);
    private AccessToken _token;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (IsFresh(_token))
        {
            return _token.Token;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (!IsFresh(_token))
            {
                _token = await _credential.GetTokenAsync(
                    new TokenRequestContext([options.Value.TokenScope]), cancellationToken);
            }

            return _token.Token;
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose() => _lock.Dispose();

    private static bool IsFresh(AccessToken token) => token.ExpiresOn > DateTimeOffset.UtcNow.AddMinutes(5);
}