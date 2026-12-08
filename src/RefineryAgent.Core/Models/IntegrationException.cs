namespace RefineryAgent.Core.Models;

/// <summary>What kind of failure happened. The caller decides what to do from the category, not from the message.</summary>
public enum IntegrationErrorCategory
{
    /// <summary>Timeout, 429, 5xx: try again later.</summary>
    Transient,

    /// <summary>The request was wrong (400): fix the input or configuration.</summary>
    Validation,

    /// <summary>401/403: the token is wrong or lacks rights. A human must fix it.</summary>
    Permission,

    /// <summary>404: the epic, space or page does not exist.</summary>
    NotFound,

    /// <summary>The call worked, but the data breaks a rule (e.g. an epic without a description).</summary>
    Business
}

/// <summary>
/// Structured error from an external system (Jira, Confluence).
/// Same idea as a structured tool error on the exam: category + retryable flag + details.
/// </summary>
public sealed class IntegrationException(
    string message,
    string sourceSystem,
    IntegrationErrorCategory category,
    int? statusCode = null) : Exception(message)
{
    public string SourceSystem { get; } = sourceSystem;

    public IntegrationErrorCategory Category { get; } = category;

    public int? StatusCode { get; } = statusCode;

    public bool IsRetryable => Category == IntegrationErrorCategory.Transient;
}