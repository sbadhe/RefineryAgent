namespace RefineryAgent.Core.Services;

/// <summary>The check could not produce a valid result; a human must look at this epic.</summary>
public sealed class ClarityCheckException(string message, IReadOnlyList<string> validationErrors)
    : Exception(message)
{
    public IReadOnlyList<string> ValidationErrors { get; } = validationErrors;
}
