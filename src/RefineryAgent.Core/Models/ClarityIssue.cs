namespace RefineryAgent.Core.Models;

/// <summary>One unclear point in a requirement = one question for Confluence.</summary>
/// <param name="RequirementId">e.g. REQ-2</param>
/// <param name="Criterion">Which clarity rule failed: C1..C5 (see the system prompt).</param>
/// <param name="Problem">What is unclear, in one sentence.</param>
/// <param name="Question">The question for the product owner.</param>
public sealed record ClarityIssue(string RequirementId, string Criterion, string Problem, string Question);
