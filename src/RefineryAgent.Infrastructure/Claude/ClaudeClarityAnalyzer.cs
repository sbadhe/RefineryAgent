using System.Text;
using System.Text.Json;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Claude;

/// <summary>
/// IClarityAnalyzer implemented with Claude: builds the user message, calls the API,
/// maps the tool's JSON to domain objects.
/// </summary>
internal sealed class ClaudeClarityAnalyzer(IClaudeMessagesClient claude, PromptLibrary prompts) : IClarityAnalyzer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower // requirement_id <-> RequirementId
    };

    public async Task<IReadOnlyList<ClarityIssue>> AnalyzeAsync(
        Epic epic,
        string? correctionFeedback = null,
        CancellationToken cancellationToken = default)
    {
        var userMessage = new StringBuilder()
            .AppendLine($"Check this epic ({epic.Key}):")
            .AppendLine(epic.Content);

        if (correctionFeedback is not null)
        {
            userMessage.AppendLine()
                .AppendLine("Your previous answer had these problems, fix only these:")
                .AppendLine(correctionFeedback);
        }

        var toolInput = await claude.ForceToolCallAsync(
            prompts.ClaritySystemPrompt, userMessage.ToString(), prompts.ClarityTool, cancellationToken);

        var report = toolInput.Deserialize<ClarityReportDto>(JsonOptions)
                     ?? throw new ClaudeApiException("Tool input could not be read.");

        return report.Issues
            .Select(i => new ClarityIssue(i.RequirementId, i.Criterion, i.Problem, i.Question))
            .ToList();
    }
}

// DTOs = the wire format of the tool. Kept separate from the domain model on purpose.
internal sealed record ClarityReportDto(List<ClarityIssueDto> Issues);

internal sealed record ClarityIssueDto(string RequirementId, string Criterion, string Problem, string Question);
