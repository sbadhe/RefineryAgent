using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Abstractions;

/// <summary>
/// The team's existing architecture knowledge. Today: a local folder of markdown files. Later: Confluence.
/// These two operations become Claude's tools in the design step.
/// </summary>
public interface IArchitectureKnowledge
{
    /// <summary>Search by keywords. Returns an EMPTY list when nothing matches - that is not an error.</summary>
    Task<IReadOnlyList<ArchitectureSearchHit>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken = default);

    /// <summary>Read one document. Returns null when the id does not exist.</summary>
    Task<ArchitectureDocument?> GetAsync(string id, CancellationToken cancellationToken = default);
}