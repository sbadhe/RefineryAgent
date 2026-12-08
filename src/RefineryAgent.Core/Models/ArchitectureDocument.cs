namespace RefineryAgent.Core.Models;

/// <summary>A search hit: enough for Claude to decide whether to read the full document.</summary>
public sealed record ArchitectureSearchHit(string Id, string Title, string Snippet);

/// <summary>A full architecture document.</summary>
public sealed record ArchitectureDocument(string Id, string Title, string Content);