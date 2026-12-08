using RefineryAgent.Core.Abstractions;
using RefineryAgent.Core.Models;
using RefineryAgent.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace RefineryAgent.Core.Tests;

/// <summary>
/// Tests the business flow WITHOUT calling Claude: the analyzer is a fake.
/// This is the payoff of depending on interfaces.
/// </summary>
public class ClarityCheckServiceTests
{
    private static readonly Epic Epic = new("PROJ-42", "REQ-1: Users can reset.\nREQ-2: Email is sent quickly.");

    private static ClarityCheckService CreateService(FakeAnalyzer analyzer, int maxRetries = 1) => new(
        new FakeEpicSource(Epic),
        analyzer,
        new ClarityIssueValidator(),
        Options.Create(new ClarityCheckOptions { MaxRetries = maxRetries }),
        NullLogger<ClarityCheckService>.Instance);

    [Fact]
    public async Task No_issues_means_epic_is_clear()
    {
        var analyzer = new FakeAnalyzer(Array.Empty<ClarityIssue>());

        var result = await CreateService(analyzer).CheckAsync("PROJ-42");

        Assert.True(result.IsClear);
        Assert.Equal(1, analyzer.Calls);
    }

    [Fact]
    public async Task Invalid_answer_is_retried_once_with_feedback()
    {
        var bad = new[] { new ClarityIssue("REQ-99", "C1", "x", "What?") };
        var good = new[] { new ClarityIssue("REQ-2", "C1", "'quickly' has no number", "Within how many seconds?") };
        var analyzer = new FakeAnalyzer(bad, good);

        var result = await CreateService(analyzer).CheckAsync("PROJ-42");

        Assert.False(result.IsClear);
        Assert.Equal(2, analyzer.Calls);
        Assert.Contains("REQ-99", analyzer.LastFeedback);
    }

    [Fact]
    public async Task Still_invalid_after_retries_throws_for_human_review()
    {
        var bad = new[] { new ClarityIssue("REQ-99", "C1", "x", "What?") };
        var analyzer = new FakeAnalyzer(bad, bad);

        await Assert.ThrowsAsync<ClarityCheckException>(() => CreateService(analyzer).CheckAsync("PROJ-42"));
        Assert.Equal(2, analyzer.Calls); // first try + 1 retry, never more
    }

    private sealed class FakeEpicSource(Epic epic) : IEpicSource
    {
        public Task<Epic> GetEpicAsync(string epicKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(epic);
    }

    /// <summary>Returns the given answers in order, one per call.</summary>
    private sealed class FakeAnalyzer(params IReadOnlyList<ClarityIssue>[] answers) : IClarityAnalyzer
    {
        public int Calls { get; private set; }

        public string? LastFeedback { get; private set; }

        public Task<IReadOnlyList<ClarityIssue>> AnalyzeAsync(
            Epic epic, string? correctionFeedback = null, CancellationToken cancellationToken = default)
        {
            LastFeedback = correctionFeedback;
            var answer = answers[Math.Min(Calls, answers.Length - 1)];
            Calls++;
            return Task.FromResult(answer);
        }
    }
}
