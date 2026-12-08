namespace RefineryAgent.Core.Models;

/// <summary>An epic with all its requirements as text (e.g. "REQ-1: ...").</summary>
/// <param name="Key">The epic's key, e.g. PROJ-42.</param>
/// <param name="Content">Title and requirements, as plain text.</param>
public sealed record Epic(string Key, string Content);
