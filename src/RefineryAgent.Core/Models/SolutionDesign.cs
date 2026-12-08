namespace RefineryAgent.Core.Models;

/// <summary>One design decision and WHERE it comes from.</summary>
/// <param name="Title">Short name, e.g. "Token storage".</param>
/// <param name="Decision">What we will do.</param>
/// <param name="Rationale">Why.</param>
/// <param name="Sources">
/// What it is based on: requirement ids ("REQ-2"), question labels ("[Q1 - REQ-2]") or architecture docs ("DOC:auth-standard").
/// A decision without a source cannot be checked, so it is not accepted.
/// </param>
public sealed record DesignDecision(string Title, string Decision, string Rationale, IReadOnlyList<string> Sources);

/// <summary>The solution design for one epic (step 6), ready for human review (step 7).</summary>
public sealed record SolutionDesign(
    string EpicKey,
    string Summary,
    IReadOnlyList<string> Components,
    IReadOnlyList<DesignDecision> Decisions,
    string MermaidDiagram,
    IReadOnlyList<string> Risks);