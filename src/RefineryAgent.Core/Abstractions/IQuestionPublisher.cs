using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>Step 3: publish the clarity questions where the team answers them (Confluence, or a local file).</summary>
public interface IQuestionPublisher
{
    /// <summary>
    /// Publishes the questions. Must be idempotent: publishing the same epic twice must not create duplicates.
    /// </summary>
    /// <returns>Where the questions can be found (a URL or a file path).</returns>
    Task<string> PublishAsync(ClarityResult result, CancellationToken cancellationToken = default);
}