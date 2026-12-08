using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Core.Services;

/// <summary>
/// Step 2 of the pipeline: get the epic -> ask the analyzer -> validate in code -> bounded retry.
/// This class is the business flow; it does not know that the analyzer is Claude.
/// </summary>
public sealed class ClarityCheckService(
    IEpicSource epicSource,
    IClarityAnalyzer analyzer,
    ClarityIssueValidator validator,
    IOptions<ClarityCheckOptions> options,
    ILogger<ClarityCheckService> logger)
{
    public async Task<ClarityResult> CheckAsync(string epicKey, CancellationToken cancellationToken = default)
    {
        var epic = await epicSource.GetEpicAsync(epicKey, cancellationToken);

        var issues = await analyzer.AnalyzeAsync(epic, correctionFeedback: null, cancellationToken);
        var errors = validator.Validate(issues, epic);

        // Bounded retry: tell the model exactly what was wrong, never loop forever.
        for (var attempt = 1; errors.Count > 0 && attempt <= options.Value.MaxRetries; attempt++)
        {
            logger.LogWarning(
                "Answer for {EpicKey} failed validation ({ErrorCount} error(s)); retry {Attempt}/{MaxRetries}",
                epic.Key, errors.Count, attempt, options.Value.MaxRetries);

            issues = await analyzer.AnalyzeAsync(epic, string.Join('\n', errors), cancellationToken);
            errors = validator.Validate(issues, epic);
        }

        if (errors.Count > 0)
        {
            throw new ClarityCheckException(
                $"Epic {epic.Key}: answer still invalid after {options.Value.MaxRetries} retry(ies). Send to a human.",
                errors);
        }

        logger.LogInformation("Epic {EpicKey} checked: {IssueCount} issue(s) found", epic.Key, issues.Count);
        return new ClarityResult(epic.Key, issues);
    }
}
