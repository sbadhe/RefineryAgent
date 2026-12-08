using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;

namespace RefineryAgent.Infrastructure.Local;

/// <summary>Settings from the "LocalQuestions" section.</summary>
public sealed class LocalQuestionStoreOptions
{
    public const string SectionName = "LocalQuestions";

    [Required]
    public string Folder { get; set; } = "data/questions";
}

/// <summary>
/// Stand-in for Confluence while learning: questions go to data/questions/{EpicKey}.json.
/// Play "product owner" by editing the file: set "isResolved": true and add "answers", then run again.
/// </summary>
internal sealed class LocalQuestionStore(IOptions<LocalQuestionStoreOptions> options) : IQuestionPublisher, IQuestionTracker
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<string> PublishAsync(ClarityResult result, CancellationToken cancellationToken = default)
    {
        var path = PathFor(result.EpicKey);
        if (File.Exists(path))
        {
            return path; // idempotent: never publish twice
        }

        var questions = result.Issues
            .Select((issue, index) => new TrackedQuestion(
                Id: $"Q{index + 1}",
                Label: $"[Q{index + 1} - {issue.RequirementId}]",
                Question: issue.Question,
                IsResolved: false,
                Answers: []))
            .ToList();

        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(questions, Json), cancellationToken);
        return path;
    }

    public async Task<QuestionStatus> GetStatusAsync(string epicKey, CancellationToken cancellationToken = default)
    {
        var path = PathFor(epicKey);
        if (!File.Exists(path))
        {
            return QuestionStatus.None; // nothing published yet: a normal answer, not an error
        }

        var questions = JsonSerializer.Deserialize<List<TrackedQuestion>>(
            await File.ReadAllTextAsync(path, cancellationToken), Json) ?? [];

        return new QuestionStatus(questions);
    }

    private string PathFor(string epicKey)
    {
        var folder = options.Value.Folder;
        var root = Path.IsPathRooted(folder) ? folder : Path.Combine(AppContext.BaseDirectory, folder);
        Directory.CreateDirectory(root);
        return Path.Combine(root, $"{epicKey}.json");
    }
}