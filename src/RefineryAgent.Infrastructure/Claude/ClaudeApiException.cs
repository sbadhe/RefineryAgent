namespace RefineryAgent.Infrastructure.Claude;

/// <summary>The Claude API returned an error or an unusable answer.</summary>
public sealed class ClaudeApiException(string message, int? statusCode = null) : Exception(message)
{
    /// <summary>HTTP status, if the API answered. 429 = rate limited, 529 = overloaded (both worth retrying later).</summary>
    public int? StatusCode { get; } = statusCode;
}
