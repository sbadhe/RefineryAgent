using RefineryAgent.Core.Models;

namespace RefineryAgent.Core.Services;

/// <summary>
/// Checks the MEANING of the model's answer. The JSON schema already guarantees the shape;
/// it cannot guarantee that a requirement ID exists or that a question is a question.
/// </summary>
public sealed class ClarityIssueValidator
{
    private static readonly HashSet<string> KnownCriteria = ["C1", "C2", "C3", "C4", "C5"];

    public IReadOnlyList<string> Validate(IReadOnlyList<ClarityIssue> issues, Epic epic)
    {
        var errors = new List<string>();

        for (var i = 0; i < issues.Count; i++)
        {
            var issue = issues[i];

            if (string.IsNullOrWhiteSpace(issue.RequirementId) ||
                !epic.Content.Contains(issue.RequirementId, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Issue {i}: requirement '{issue.RequirementId}' does not exist in epic {epic.Key}.");
            }

            if (!KnownCriteria.Contains(issue.Criterion))
            {
                errors.Add($"Issue {i}: criterion '{issue.Criterion}' is not one of C1-C5.");
            }

            if (!issue.Question.Trim().EndsWith('?'))
            {
                errors.Add($"Issue {i}: the question for {issue.RequirementId} is not phrased as a question.");
            }
        }

        return errors;
    }
}
