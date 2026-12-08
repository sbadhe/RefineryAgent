using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>
/// Finds unclear requirements in an epic. The implementation (Claude) lives in Infrastructure;
/// tests use a fake.
/// </summary>
public interface IClarityAnalyzer
{
    /// <param name="epic">The epic to check.</param>
    /// <param name="correctionFeedback">On a retry: the exact problems with the previous answer. Null on the first try.</param>
    Task<IReadOnlyList<ClarityIssue>> AnalyzeAsync(
        Epic epic,
        string? correctionFeedback = null,
        CancellationToken cancellationToken = default);
}
