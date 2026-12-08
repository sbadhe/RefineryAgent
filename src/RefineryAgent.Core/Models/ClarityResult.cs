namespace RefineryAgent.Core.Models;

/// <summary>The outcome of checking one epic.</summary>
public sealed record ClarityResult(string EpicKey, IReadOnlyList<ClarityIssue> Issues)
{
    /// <summary>
    /// "Is the epic clear?" is decided by CODE from the data - never by asking the model.
    /// </summary>
    public bool IsClear => Issues.Count == 0;
}
